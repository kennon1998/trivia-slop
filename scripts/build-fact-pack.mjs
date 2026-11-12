// Builds the "Trivia Slop Fact Pack": original multiple-choice questions generated from Wikidata
// facts (CC0 public domain, so no attribution or share-alike obligations). Every question uses a
// fixed template written for this game, wrong answers are drawn from the same kind of fact (other
// directors, other capitals, nearby years…), and difficulty comes from how famous the subject is
// (Wikipedia sitelink count). No AI involved.
//
//   npm run build-facts            (uses cached query results when present)
//   npm run build-facts -- --fresh (re-queries Wikidata)
//
// Output: TriviaSlop/Assets/StreamingAssets/Questions/factpack.json
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';

const ROOT = path.join(path.dirname(fileURLToPath(import.meta.url)), '..');
const OUT = path.join(ROOT, 'TriviaSlop', 'Assets', 'StreamingAssets', 'Questions', 'factpack.json');
const CACHE = path.join(ROOT, 'scripts', '.cache');
const FRESH = process.argv.includes('--fresh');
// QLever (University of Freiburg) answers these big joins in seconds; the official endpoint times out.
const ENDPOINT = 'https://qlever.dev/api/wikidata';
const PREFIXES = `PREFIX wd: <http://www.wikidata.org/entity/>
PREFIX wdt: <http://www.wikidata.org/prop/direct/>
PREFIX p: <http://www.wikidata.org/prop/>
PREFIX ps: <http://www.wikidata.org/prop/statement/>
PREFIX pq: <http://www.wikidata.org/prop/qualifier/>
PREFIX wikibase: <http://wikiba.se/ontology#>
PREFIX rdfs: <http://www.w3.org/2000/01/rdf-schema#>
`;

/** The main query never asks for labels (an OPTIONAL label on an unbound variable matches every
 *  label in Wikidata); English labels are fetched afterwards in batches. */
function stripLabels(query) {
  const w = query.indexOf('WHERE');
  const select = query.slice(0, w).replace(/\?\w+Label\b/g, '');
  return PREFIXES + select + query.slice(w).replace(LABEL, '');
}

async function post(query) {
  const res = await fetch(ENDPOINT, {
    method: 'POST',
    headers: { 'User-Agent': UA, Accept: 'application/sparql-results+json', 'Content-Type': 'application/x-www-form-urlencoded' },
    body: new URLSearchParams({ query }),
  });
  if (res.status === 429) throw Object.assign(new Error('rate limited'), { retryAfter: 15000 });
  if (!res.ok) throw new Error(`HTTP ${res.status}: ${(await res.text()).slice(0, 200)}`);
  return (await res.json()).results.bindings.map((b) => {
    const o = {};
    for (const k in b) o[k] = b[k].value;
    return o;
  });
}

/** Fills row[var + 'Label'] with English labels for every entity value in the rows. */
async function addLabels(rows, labelVars) {
  const ids = new Set();
  for (const r of rows) for (const v of labelVars) if (r[v]?.startsWith('http://www.wikidata.org/entity/Q')) ids.add(r[v]);
  const label = new Map();
  const all = [...ids];
  for (let i = 0; i < all.length; i += 4000) {
    const chunk = all.slice(i, i + 4000).map((u) => 'wd:' + u.split('/').pop()).join(' ');
    const got = await post(PREFIXES + `SELECT ?x ?l WHERE { VALUES ?x { ${chunk} } ?x rdfs:label ?l . FILTER(LANG(?l) = "en") }`);
    for (const g of got) label.set(g.x, g.l);
  }
  for (const r of rows) for (const v of labelVars) if (r[v]) r[v + 'Label'] = label.get(r[v]) ?? r[v];
  return rows;
}
const UA = 'TriviaSlopFactBuilder/1.0 (trivia game build script)';
const THIS_YEAR = new Date().getFullYear();

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

// ---------------------------------------------------------------- querying

async function sparql(name, query) {
  fs.mkdirSync(CACHE, { recursive: true });
  const file = path.join(CACHE, name + '.json');
  if (!FRESH && fs.existsSync(file)) return JSON.parse(fs.readFileSync(file, 'utf8'));
  const select = query.slice(0, query.indexOf('WHERE'));
  const labelVars = [...new Set([...select.matchAll(/\?(\w+)Label\b/g)].map((m) => m[1]))];
  for (let attempt = 1; attempt <= 4; attempt++) {
    try {
      const rows = await addLabels(await post(stripLabels(query)), labelVars);
      fs.writeFileSync(file, JSON.stringify(rows));
      await sleep(800); // be polite to the public endpoint
      return rows;
    } catch (e) {
      console.warn(`  ${name}: attempt ${attempt} failed (${e.message})`);
      await sleep(e.retryAfter || 5000 * attempt);
    }
  }
  console.warn(`  ${name}: giving up, skipping this template`);
  return [];
}
const LABEL = '#LABELS#';

// ---------------------------------------------------------------- helpers

const qid = (uri) => (uri || '').split('/').pop();
const okLabel = (s) => !!s && !/^Q\d+$/.test(s) && !/^https?:/.test(s) && s.length <= 70;
const yearOf = (d) => {
  if (!d || d.startsWith('-')) return null;
  const y = parseInt(d.slice(0, 4), 10);
  return y > 0 && y <= THIS_YEAR ? y : null;
};
const norm = (s) => s.trim().toLowerCase();

let seed = 1337;
function rand() { // deterministic so rebuilds are stable
  seed = (seed * 1103515245 + 12345) & 0x7fffffff;
  return seed / 0x7fffffff;
}
const pick = (arr) => arr[Math.floor(rand() * arr.length)];
function shuffle(a) {
  a = [...a];
  for (let i = a.length - 1; i > 0; i--) {
    const j = Math.floor(rand() * (i + 1));
    [a[i], a[j]] = [a[j], a[i]];
  }
  return a;
}

/** n distinct distractors from pool, never equal to the answer or anything in `forbid`. */
function distractors(pool, answer, n = 3, forbid = []) {
  const bad = new Set([norm(answer), ...forbid.map(norm)]);
  const out = [];
  for (const c of shuffle(pool)) {
    if (!okLabel(c) || bad.has(norm(c))) continue;
    bad.add(norm(c));
    out.push(c);
    if (out.length === n) break;
  }
  return out.length === n ? out : null;
}

/** Plausible wrong years near the right one (wider spread for older things). */
function yearDistractors(y) {
  const spread = y < 1900 ? 25 : y < 1970 ? 9 : 6;
  const set = new Set();
  let guard = 0;
  while (set.size < 3 && guard++ < 100) {
    const off = Math.round((rand() * 2 - 1) * spread);
    const c = y + off;
    if (off !== 0 && c <= THIS_YEAR && c > 0) set.add(c);
  }
  return set.size === 3 ? [...set].map(String) : null;
}

/** Group query rows by an item key, collecting distinct values per field. */
function groupBy(rows, key, fields) {
  const m = new Map();
  for (const r of rows) {
    const k = r[key];
    if (!k) continue;
    let g = m.get(k);
    if (!g) {
      g = { id: qid(k), label: r[key + 'Label'], links: +r.links || 0, row: r };
      for (const f of fields) g[f] = new Map(); // value uri -> label
      m.set(k, g);
    }
    g.links = Math.max(g.links, +r.links || 0);
    for (const f of fields) if (r[f]) g[f].set(r[f], r[f + 'Label'] ?? r[f]);
  }
  return [...m.values()].filter((g) => okLabel(g.label));
}
const single = (map) => (map.size === 1 ? [...map.values()][0] : null);
const minYear = (map) => {
  const ys = [...map.keys()].map(yearOf).filter((y) => y);
  return ys.length ? Math.min(...ys) : null;
};

/** easy / medium / hard by fame rank within the template. */
function rankDifficulty(items) {
  const sorted = [...items].sort((a, b) => b.links - a.links);
  sorted.forEach((it, i) => {
    const f = i / Math.max(1, sorted.length - 1);
    it.difficulty = f < 0.35 ? 'easy' : f < 0.75 ? 'medium' : 'hard';
  });
  return items;
}

const questions = [];
/** Today's sovereign states; every "which country" answer and wrong answer must be one. */
const CURRENT = new Set();
const isCountry = (c) => okLabel(c) && CURRENT.has(c);
const capFirst = (x) => (x ? x[0].toUpperCase() + x.slice(1) : x);
const seenPrompts = new Set();
const stats = {};

/** Everyday names for countries Wikidata labels formally. */
const COMMON_NAMES = { "Kingdom of the Netherlands": "Netherlands", "Kingdom of Denmark": "Denmark", "People's Republic of China": "China" };
const common = (x) => { let v = String(x); for (const k in COMMON_NAMES) v = v.split(k).join(COMMON_NAMES[k]); return v; };

function add(template, group, category, item, prompt, correct, wrong, difficulty) {
  if (wrong) { prompt = common(prompt); correct = common(correct); wrong = wrong.map(common); }
  if (!wrong || wrong.length !== 3 || !okLabel(correct)) return false;
  if (seenPrompts.has(norm(prompt))) return false;
  seenPrompts.add(norm(prompt));
  questions.push({
    id: 'wd-' + crypto.createHash('sha1').update(template + '|' + item + '|' + prompt).digest('hex').slice(0, 12),
    group,
    category,
    difficulty: difficulty || 'medium',
    type: 'multiple',
    prompt,
    correct: String(correct),
    distractors: wrong.map(String),
    source: 'https://www.wikidata.org/wiki/' + item,
  });
  stats[template] = (stats[template] || 0) + 1;
  return true;
}

function capped(list, n) {
  return [...list].sort((a, b) => b.links - a.links).slice(0, n);
}

// ---------------------------------------------------------------- templates

async function countries() {
  const rows = await sparql('countries', `
    SELECT ?c ?cLabel ?cap ?capLabel ?cont ?contLabel ?cur ?curLabel ?lang ?langLabel ?pop ?links WHERE {
      ?c wdt:P31 wd:Q3624078; wikibase:sitelinks ?links.
      MINUS { ?c wdt:P31 wd:Q3024240 }
      OPTIONAL { ?c p:P36 ?cs. ?cs ps:P36 ?cap. MINUS { ?cs pq:P582 ?capEnd } }
      OPTIONAL { ?c wdt:P30 ?cont }
      OPTIONAL { ?c wdt:P38 ?cur }
      OPTIONAL { ?c wdt:P37 ?lang }
      OPTIONAL { ?c wdt:P1082 ?pop }
      ${LABEL}
    }`);
  const list = rankDifficulty(groupBy(rows, 'c', ['cap', 'cont', 'cur', 'lang', 'pop']));
  for (const c of list) CURRENT.add(c.label);
  const fixCont = (s) => (/oceania|australia/i.test(s) ? 'Oceania' : s);
  const capitals = list.map((c) => single(c.cap)).filter(okLabel);
  const continents = ['Africa', 'Asia', 'Europe', 'North America', 'South America', 'Oceania'];
  const currencies = list.map((c) => capFirst(single(c.cur))).filter(okLabel);
  const langs = [...new Set(list.map((c) => capFirst(single(c.lang))).filter(okLabel))];
  for (const c of list) {
    const cap = single(c.cap);
    if (okLabel(cap) && norm(cap) !== norm(c.label)) {
      add('capital', 'Geography', 'Geography: World Capitals', c.id, `What is the capital of ${c.label}?`, cap, distractors(capitals, cap), c.difficulty);
      add('capitalOf', 'Geography', 'Geography: World Capitals', c.id, `${cap} is the capital of which country?`, c.label, distractors(list.map((x) => x.label), c.label), c.difficulty);
    }
    const cont = single(c.cont);
    if (okLabel(cont)) {
      const ans = fixCont(cont);
      if (continents.includes(ans))
        add('continent', 'Geography', 'Geography: Countries', c.id, `On which continent is ${c.label}?`, ans, distractors(continents, ans), c.difficulty === 'hard' ? 'medium' : 'easy');
    }
    const cur = capFirst(single(c.cur));
    if (okLabel(cur))
      add('currency', 'Geography', 'Geography: Currencies', c.id, `What is the official currency of ${c.label}?`, cur, distractors(currencies, cur), c.difficulty === 'easy' ? 'medium' : 'hard');
    const lang = capFirst(single(c.lang));
    if (okLabel(lang) && langs.length > 10)
      add('language', 'Geography', 'Geography: Languages', c.id, `What is the official language of ${c.label}?`, lang, distractors(langs, lang), c.difficulty);
  }
  // population showdowns
  const withPop = list
    .map((c) => ({ ...c, popN: Math.max(...[...c.pop.keys()].map(Number).filter((n) => n > 0), 0) }))
    .filter((c) => c.popN > 100000 && c.links > 150);
  for (let i = 0; i < 260; i++) {
    const set = shuffle(withPop).slice(0, 4).sort((a, b) => b.popN - a.popN);
    if (set.length < 4 || set[0].popN < set[1].popN * 1.25) continue; // avoid near-ties and stale data
    add('population', 'Geography', 'Geography: Countries', set[0].id + '-' + set.map((s) => s.id).join(''),
      `Which of these countries has the largest population: ${shuffle(set.map((s) => s.label)).join(', ')}?`,
      set[0].label, set.slice(1).map((s) => s.label), set[0].popN / set[1].popN > 3 ? 'easy' : 'medium');
  }
}

async function usStates() {
  const rows = await sparql('usstates', `
    SELECT ?s ?sLabel ?cap ?capLabel ?links WHERE {
      ?s wdt:P31 wd:Q35657; wdt:P36 ?cap; wikibase:sitelinks ?links. ${LABEL}
    }`);
  const list = rankDifficulty(groupBy(rows, 's', ['cap']));
  const caps = list.map((s) => single(s.cap)).filter(okLabel);
  for (const s of list) {
    const cap = single(s.cap);
    if (okLabel(cap)) add('stateCapital', 'Geography', 'Geography: U.S. States', s.id, `What is the capital of the U.S. state of ${s.label}?`, cap, distractors(caps, cap), s.difficulty);
  }
}

async function placesIn(name, types, minLinks, template, category, phrase, cap) {
  const rows = await sparql(name, `
    SELECT ?x ?xLabel ?country ?countryLabel ?links WHERE {
      VALUES ?t { ${types} }
      ?x wdt:P31 ?t; wdt:P17 ?country; wikibase:sitelinks ?links.
      FILTER(?links >= ${minLinks})
      ?country wdt:P31 wd:Q3624078.
      ${LABEL}
    }`);
  const list = rankDifficulty(capped(groupBy(rows, 'x', ['country']), cap));
  const pool = [...new Set(list.map((x) => single(x.country)).filter(isCountry))];
  for (const x of list) {
    const c = single(x.country);
    if (!isCountry(c) || norm(x.label).includes(norm(c))) continue; // skip giveaways like "Great Wall of China"
    add(template, 'Geography', category, x.id, phrase.replace('{x}', x.label), c, distractors(pool, c), x.difficulty);
  }
}

async function mountains() {
  const rows = await sparql('mountains', `
    SELECT ?m ?mLabel ?country ?countryLabel ?elev ?links WHERE {
      ?m wdt:P31 wd:Q8502; wdt:P2044 ?elev; wdt:P17 ?country; wikibase:sitelinks ?links.
      FILTER(?links >= 35)
      ${LABEL}
    }`);
  const list = rankDifficulty(groupBy(rows, 'm', ['country', 'elev']));
  const pool = [...new Set(list.map((m) => single(m.country)).filter(isCountry))];
  for (const m of list) {
    const c = single(m.country);
    if (isCountry(c)) add('mountain', 'Geography', 'Geography: Mountains', m.id, `In which country is the mountain ${m.label}?`, c, distractors(pool, c), m.difficulty);
  }
  const withElev = list.map((m) => ({ ...m, e: Math.max(...[...m.elev.keys()].map(Number)) })).filter((m) => m.e > 500 && m.links >= 50);
  for (let i = 0; i < 120; i++) {
    const set = shuffle(withElev).slice(0, 4).sort((a, b) => b.e - a.e);
    if (set.length < 4 || set[0].e - set[1].e < 150) continue;
    add('tallest', 'Geography', 'Geography: Mountains', set.map((s) => s.id).join(''), `Which of these mountains is the tallest?`,
      set[0].label, set.slice(1).map((s) => s.label), 'hard');
  }
}

async function elements() {
  const rows = await sparql('elements', `
    SELECT ?e ?eLabel ?sym ?num ?disc ?discLabel ?links WHERE {
      ?e wdt:P31 wd:Q11344; wdt:P246 ?sym; wdt:P1086 ?num; wikibase:sitelinks ?links.
      OPTIONAL { ?e wdt:P61 ?disc }
      ${LABEL}
    }`);
  const list = groupBy(rows, 'e', ['sym', 'num', 'disc']).map((e) => ({ ...e, s: single(e.sym), n: +single(e.num) })).filter((e) => e.s && e.n);
  const names = list.map((e) => e.label[0].toUpperCase() + e.label.slice(1));
  const cap = (s) => s[0].toUpperCase() + s.slice(1);
  const discoverers = [...new Set(list.map((e) => single(e.disc)).filter(okLabel))];
  for (const e of list) {
    const d = e.n <= 30 ? 'easy' : e.n <= 60 ? 'medium' : 'hard';
    const near = list.filter((o) => o !== e && Math.abs(o.n - e.n) < 15);
    add('elementName', 'Science & Tech', 'Science: Chemical Elements', e.id, `Which chemical element has the symbol "${e.s}"?`, cap(e.label), distractors(near.map((o) => cap(o.label)), cap(e.label)), d);
    add('elementSymbol', 'Science & Tech', 'Science: Chemical Elements', e.id, `What is the chemical symbol for ${e.label}?`, e.s, distractors(near.map((o) => o.s), e.s), d);
    add('elementNumber', 'Science & Tech', 'Science: Chemical Elements', e.id, `Which element has atomic number ${e.n}?`, cap(e.label), distractors(near.map((o) => cap(o.label)), cap(e.label)), e.n <= 20 ? 'medium' : 'hard');
    const disc = single(e.disc);
    if (okLabel(disc)) add('elementDisc', 'Science & Tech', 'Science: Chemical Elements', e.id, `Who discovered the element ${e.label}?`, disc, distractors(discoverers, disc), 'hard');
  }
  void names;
}

async function moons() {
  const rows = await sparql('moons', `
    SELECT ?m ?mLabel ?p ?pLabel ?links WHERE {
      ?m wdt:P31 wd:Q2537; wdt:P397 ?p; wikibase:sitelinks ?links. ?p wdt:P31 wd:Q634.
      FILTER(?links >= 20) ${LABEL}
    }`);
  const planets = ['Mercury', 'Venus', 'Earth', 'Mars', 'Jupiter', 'Saturn', 'Uranus', 'Neptune'];
  const list = rankDifficulty(groupBy(rows, 'm', ['p']));
  for (const m of list) {
    const p = single(m.p);
    if (planets.includes(p) && m.label !== 'Moon')
      add('moon', 'Science & Tech', 'Science: Space', m.id, `${m.label} is a moon of which planet?`, p, distractors(planets.filter((x) => x !== 'Mercury' && x !== 'Venus'), p), m.difficulty);
  }
}

async function animals() {
  const classes = {
    Q7377: 'Mammal', Q5113: 'Bird', Q10811: 'Reptile', Q10908: 'Amphibian',
    Q127282: 'Fish', Q25371: 'Fish', Q1390: 'Insect', Q1358: 'Arachnid',
  };
  const rows = await sparql('animals', `
    SELECT ?s ?sLabel ?class ?links WHERE {
      ?s wdt:P105 wd:Q7432; wikibase:sitelinks ?links. FILTER(?links >= 60)
      ?s wdt:P171+ ?class.
      VALUES ?class { ${Object.keys(classes).map((k) => 'wd:' + k).join(' ')} }
      ${LABEL}
    }`);
  const priority = ['Bird', 'Mammal', 'Amphibian', 'Fish', 'Insect', 'Arachnid', 'Reptile'];
  const list = rankDifficulty(groupBy(rows, 's', ['class']));
  const kinds = [...new Set(Object.values(classes))];
  for (const s of list) {
    if (/^[A-Z][a-z]+ [a-z]+$/.test(s.label)) continue; // scientific binomial, no common name
    const found = [...s.class.keys()].map((u) => classes[qid(u)]);
    const kind = priority.find((k) => found.includes(k));
    if (!kind) continue;
    add('animalClass', 'Animals & Nature', 'Animals: Classification', s.id, `What kind of animal is the ${s.label.toLowerCase()}?`, kind, distractors(kinds, kind), s.difficulty);
  }
}

async function originOf(name, type, minLinks, group, category, phrase, cap) {
  const rows = await sparql(name, `
    SELECT ?x ?xLabel ?c ?cLabel ?links WHERE {
      ?x wdt:P31 wd:${type}; wdt:P495 ?c; wikibase:sitelinks ?links.
      FILTER(?links >= ${minLinks}) ?c wdt:P31 wd:Q3624078. ${LABEL}
    }`);
  const list = rankDifficulty(capped(groupBy(rows, 'x', ['c']), cap));
  const pool = [...new Set(list.map((x) => single(x.c)).filter(isCountry))];
  for (const x of list) {
    const c = single(x.c);
    if (!isCountry(c) || norm(x.label).includes(norm(c).slice(0, 5))) continue; // skip "French toast"-style giveaways
    add(name, group, category, x.id, phrase.replace('{x}', x.label), c, distractors(pool, c), x.difficulty);
  }
}

/** Works with exactly one creator + optional year: "Who directed…", "In what year…". */
async function works(o) {
  const rows = await sparql(o.name, `
    SELECT ?x ?xLabel ?who ?whoLabel ?date ?links WHERE {
      VALUES ?t { ${o.types} }
      ?x wdt:P31 ?t; wdt:${o.prop} ?who; wikibase:sitelinks ?links.
      FILTER(?links >= ${o.minLinks})
      OPTIONAL { ?x wdt:${o.dateProp || 'P577'} ?date }
      ${LABEL}
    }`);
  const list = rankDifficulty(capped(groupBy(rows, 'x', ['who', 'date']), o.cap));
  const pool = list.map((x) => ({ who: single(x.who), y: minYear(x.date) })).filter((p) => okLabel(p.who));
  let years = 0;
  for (const x of list) {
    const who = single(x.who);
    const y = minYear(x.date);
    if (o.needYear && !y) continue;
    const title = y && o.withYear ? `"${x.label}" (${y})` : `"${x.label}"`;
    if (okLabel(who) && norm(who) !== norm(x.label)) {
      // prefer wrong answers from the same era so the question isn't a giveaway
      const era = y ? pool.filter((p) => p.y && Math.abs(p.y - y) <= 25).map((p) => p.who) : [];
      const wrong = distractors(era.length > 20 ? era : pool.map((p) => p.who), who);
      add(o.name, o.group, o.category, x.id, o.ask.replace('{t}', title), who, wrong, x.difficulty);
    }
    if (o.askYear && y && years < (o.yearCap ?? Infinity)) {
      if (add(o.name + 'Year', o.group, o.category, x.id, o.askYear.replace('{t}', `"${x.label}"`), String(y), yearDistractors(y), x.difficulty === 'easy' ? 'medium' : 'hard')) years++;
    }
  }
}

async function cast() {
  const rows = await sparql('cast', `
    SELECT ?f ?fLabel ?a ?aLabel ?date ?links ?alinks WHERE {
      ?f wdt:P31 wd:Q11424; wdt:P161 ?a; wikibase:sitelinks ?links.
      FILTER(?links >= 60)
      ?a wikibase:sitelinks ?alinks. FILTER(?alinks >= 70)
      OPTIONAL { ?f wdt:P577 ?date }
      ${LABEL}
    }`);
  const films = rankDifficulty(capped(groupBy(rows, 'f', ['a', 'date']), 2000));
  const actors = [...new Set(rows.map((r) => r.aLabel).filter(okLabel))];
  for (const f of films) {
    const castNames = [...f.a.values()].filter(okLabel);
    if (!castNames.length) continue;
    const y = minYear(f.date);
    const star = pick(castNames);
    add('cast', 'Movies & TV', 'Movies: Cast', f.id, `Which of these actors appeared in the film "${f.label}"${y ? ` (${y})` : ''}?`,
      star, distractors(actors, star, 3, castNames), f.difficulty);
  }
}

async function athletes() {
  const rows = await sparql('athletes', `
    SELECT ?p ?pLabel ?s ?sLabel ?links WHERE {
      ?p wdt:P641 ?s; wdt:P31 wd:Q5; wikibase:sitelinks ?links.
      FILTER(?links >= 45)
      ?p wdt:P106 ?occ. ?occ wdt:P279* wd:Q2066131.
      ${LABEL}
    }`);
  const pretty = (s) => (s === 'association football' ? 'Soccer (football)' : s[0].toUpperCase() + s.slice(1));
  const list = rankDifficulty(capped(groupBy(rows, 'p', ['s']), 2200));
  const counts = {};
  for (const p of list) { const s = single(p.s); if (s) counts[s] = (counts[s] || 0) + 1; }
  const sports = Object.keys(counts).filter((s) => counts[s] >= 25 && okLabel(s));
  for (const p of list) {
    const s = single(p.s);
    if (!sports.includes(s)) continue;
    add('athlete', 'Sports', 'Sports: Athletes', p.id, `Which sport is ${p.label} known for?`, pretty(s), distractors(sports.map(pretty), pretty(s)), p.difficulty);
  }
}

async function olympics() {
  const rows = await sparql('olympics', `
    SELECT ?g ?gLabel ?city ?cityLabel ?links WHERE {
      VALUES ?t { wd:Q159821 wd:Q82414 }
      ?g wdt:P31 ?t; wdt:P276 ?city; wikibase:sitelinks ?links. ${LABEL}
    }`);
  const list = rankDifficulty(groupBy(rows, 'g', ['city']));
  const cities = [...new Set(list.map((g) => single(g.city)).filter(okLabel))];
  for (const g of list) {
    const c = single(g.city);
    const y = parseInt(g.label, 10);
    if (okLabel(c) && y && y <= THIS_YEAR) add('olympics', 'Sports', 'Sports: Olympics', g.id, `Which city hosted the ${g.label}?`, c, distractors(cities, c), g.difficulty);
  }
}

async function presidents() {
  const rows = await sparql('presidents', `
    SELECT ?p ?pLabel ?ord WHERE {
      ?p p:P39 ?st. ?st ps:P39 wd:Q11696; pq:P1545 ?ord. ${LABEL}
    }`);
  const byOrd = new Map();
  for (const r of rows) if (okLabel(r.pLabel) && /^\d+$/.test(r.ord)) byOrd.set(+r.ord, r.pLabel);
  const ord = (n) => n + (n % 100 >= 11 && n % 100 <= 13 ? 'th' : { 1: 'st', 2: 'nd', 3: 'rd' }[n % 10] || 'th');
  for (const [n, name] of byOrd) {
    const near = [...byOrd].filter(([m, nm]) => m !== n && nm !== name && Math.abs(m - n) <= 8).map(([, nm]) => nm);
    add('president', 'History', 'History: U.S. Presidents', 'pres' + n, `Who was the ${ord(n)} President of the United States?`, name, distractors(near, name), n <= 3 || n >= 40 ? 'easy' : n >= 30 ? 'medium' : 'hard');
  }
}

async function wars() {
  const rows = await sparql('wars', `
    SELECT ?w ?wLabel ?start ?links WHERE {
      ?w wdt:P31 wd:Q198; wdt:P580 ?start; wikibase:sitelinks ?links. FILTER(?links >= 45) ${LABEL}
    }`);
  const list = rankDifficulty(groupBy(rows, 'w', ['start']));
  for (const w of list) {
    const y = minYear(w.start);
    if (!y || /\d{3,4}/.test(w.label)) continue; // label already contains a year: giveaway
    add('war', 'History', 'History: Wars', w.id, `In what year did the ${w.label} begin?`, String(y), yearDistractors(y), w.difficulty === 'easy' ? 'medium' : 'hard');
  }
}

async function companies() {
  const rows = await sparql('companies', `
    SELECT ?x ?xLabel ?f ?fLabel ?c ?cLabel ?links WHERE {
      VALUES ?t { wd:Q4830453 wd:Q891723 wd:Q6881511 }
      ?x wdt:P31 ?t; wikibase:sitelinks ?links. FILTER(?links >= 50)
      OPTIONAL { ?x wdt:P112 ?f }
      OPTIONAL { ?x wdt:P17 ?c. ?c wdt:P31 wd:Q3624078 }
      ${LABEL}
    }`);
  const list = rankDifficulty(groupBy(rows, 'x', ['f', 'c']));
  const founders = [...new Set(list.map((x) => single(x.f)).filter(okLabel))];
  const countries = [...new Set(list.map((x) => single(x.c)).filter(isCountry))];
  for (const x of list) {
    const f = single(x.f);
    if (okLabel(f) && norm(f) !== norm(x.label) && !norm(x.label).includes(norm(f).split(' ').pop()))
      add('founder', 'General', 'General: Business', x.id, `Who founded ${x.label}?`, f, distractors(founders, f), x.difficulty);
    const c = single(x.c);
    if (isCountry(c)) add('companyCountry', 'General', 'General: Business', x.id, `In which country is the company ${x.label} headquartered?`, c, distractors(countries, c), x.difficulty);
  }
}

async function bands() {
  const rows = await sparql('bands', `
    SELECT ?b ?bLabel ?c ?cLabel ?inc ?links WHERE {
      ?b wdt:P31 wd:Q215380; wikibase:sitelinks ?links. FILTER(?links >= 40)
      OPTIONAL { ?b wdt:P495 ?c. ?c wdt:P31 wd:Q3624078 }
      OPTIONAL { ?b wdt:P571 ?inc }
      ${LABEL}
    }`);
  const list = rankDifficulty(groupBy(rows, 'b', ['c', 'inc']));
  const countries = [...new Set(list.map((b) => single(b.c)).filter(isCountry))];
  for (const b of list) {
    const c = single(b.c);
    if (isCountry(c)) add('bandCountry', 'Music', 'Music: Bands', b.id, `Which country is the band ${b.label} from?`, c, distractors(countries, c), b.difficulty);
    const y = minYear(b.inc);
    if (y && y >= 1940) add('bandYear', 'Music', 'Music: Bands', b.id, `In what year was the band ${b.label} formed?`, String(y), yearDistractors(y), 'hard');
  }
}

// ---------------------------------------------------------------- run

const before = () => questions.length;
const steps = [
  ['countries', countries],
  ['U.S. states', usStates],
  ['cities', () => placesIn('cities', 'wd:Q515 wd:Q1637706 wd:Q1549591 wd:Q200250', 60, 'city', 'Geography: Cities', 'In which country is the city of {x}?', 900)],
  ['landmarks', () => placesIn('landmarks', 'wd:Q570116 wd:Q12518 wd:Q33506 wd:Q4989906 wd:Q839954 wd:Q44539 wd:Q16560 wd:Q23413', 45, 'landmark', 'Geography: Landmarks', 'In which country would you find {x}?', 700)],
  ['rivers', () => placesIn('rivers', 'wd:Q4022', 45, 'river', 'Geography: Rivers', 'Which country does the {x} flow through?', 300)],
  ['mountains', mountains],
  ['elements', elements],
  ['moons', moons],
  ['animals', animals],
  ['dog breeds', () => originOf('dogBreed', 'Q39367', 15, 'Animals & Nature', 'Animals: Dog Breeds', 'Which country does the {x} dog breed come from?', 400)],
  ['dishes', () => originOf('dish', 'Q746549', 9, 'Food & Drink', 'Food: World Dishes', 'Which country is the dish {x} from?', 700)],
  ['cheeses', () => originOf('cheese', 'Q10943', 7, 'Food & Drink', 'Food: Cheese', 'Which country does {x} cheese come from?', 250)],
  ['drinks', () => originOf('drink', 'Q40050', 7, 'Food & Drink', 'Food: Drinks', 'Which country does the drink {x} come from?', 250)],
  ['films', () => works({ name: 'film', types: 'wd:Q11424', prop: 'P57', minLinks: 40, cap: 3200, group: 'Movies & TV', category: 'Movies: Directors', withYear: true, ask: 'Who directed the film {t}?', askYear: 'In what year was the film {t} released?', yearCap: 1600 })],
  ['cast', cast],
  ['tv', () => works({ name: 'tv', types: 'wd:Q5398426', prop: 'P449', dateProp: 'P580', minLinks: 30, cap: 900, group: 'Movies & TV', category: 'TV: Networks', ask: 'Which network originally aired {t}?', askYear: 'In what year did {t} first air?', yearCap: 600 })],
  ['books', () => works({ name: 'book', types: 'wd:Q7725634 wd:Q8261 wd:Q47461344 wd:Q571', prop: 'P50', minLinks: 22, cap: 2200, group: 'Books', category: 'Books: Authors', ask: 'Who wrote {t}?', askYear: 'In what year was {t} first published?', yearCap: 900 })],
  ['manga', () => works({ name: 'manga', types: 'wd:Q21198342', prop: 'P50', minLinks: 18, cap: 500, group: 'Anime & Cartoons', category: 'Anime & Manga: Creators', ask: 'Who created the manga {t}?', askYear: 'In what year did the manga {t} begin?', yearCap: 250 })],
  ['anime', () => works({ name: 'anime', types: 'wd:Q63952888', prop: 'P272', dateProp: 'P580', minLinks: 18, cap: 500, group: 'Anime & Cartoons', category: 'Anime & Manga: Studios', ask: 'Which studio produced the anime {t}?' })],
  ['albums', () => works({ name: 'album', types: 'wd:Q482994', prop: 'P175', minLinks: 25, cap: 2000, group: 'Music', category: 'Music: Albums', withYear: true, ask: 'Which artist released the album {t}?', askYear: 'In what year was the album {t} released?', yearCap: 700 })],
  ['songs', () => works({ name: 'song', types: 'wd:Q7366 wd:Q134556', prop: 'P175', minLinks: 25, cap: 1500, group: 'Music', category: 'Music: Songs', withYear: true, ask: 'Who performed the song {t}?', askYear: 'In what year was the song {t} released?', yearCap: 500 })],
  ['bands', bands],
  ['compositions', () => works({ name: 'composition', types: 'wd:Q2188189 wd:Q105543609 wd:Q1344', prop: 'P86', minLinks: 25, cap: 600, group: 'Music', category: 'Music: Classical & Composers', ask: 'Who composed {t}?' })],
  ['games', () => works({ name: 'game', types: 'wd:Q7889', prop: 'P178', minLinks: 25, cap: 2000, group: 'Games', category: 'Video Games: Developers', withYear: true, ask: 'Which company developed the video game {t}?', askYear: 'In what year was the video game {t} first released?', yearCap: 1200 })],
  ['paintings', () => works({ name: 'painting', types: 'wd:Q3305213', prop: 'P170', minLinks: 18, cap: 900, group: 'Art & Culture', category: 'Art: Paintings', ask: 'Who painted {t}?', askYear: 'In what year was {t} painted?', dateProp: 'P571', yearCap: 300 })],
  ['languages', () => works({ name: 'proglang', types: 'wd:Q9143', prop: 'P287', minLinks: 30, cap: 200, group: 'Science & Tech', category: 'Science: Computers', dateProp: 'P571', ask: 'Who designed the programming language {t}?', askYear: 'In what year did the programming language {t} first appear?' })],
  ['athletes', athletes],
  ['olympics', olympics],
  ['football clubs', () => placesIn('clubs', 'wd:Q476028', 70, 'club', 'Sports: Football Clubs', 'Which country is the football club {x} from?', 600)],
  ['presidents', presidents],
  ['wars', wars],
  ['companies', companies],
];

for (const [label, fn] of steps) {
  const n = before();
  process.stdout.write(`${label}… `);
  await fn();
  console.log(`+${questions.length - n}  (total ${questions.length})`);
}

// sanity: every question has 4 distinct answers
const clean = questions.filter((q) => new Set([q.correct, ...q.distractors].map(norm)).size === 4);

const pack = {
  pack: {
    id: 'factpack',
    name: 'Trivia Slop Fact Pack (facts from Wikidata)',
    source: 'https://www.wikidata.org',
    license: 'Original questions; facts CC0',
    licenseUrl: 'https://creativecommons.org/publicdomain/zero/1.0/',
    builtAt: new Date().toISOString(),
  },
  questions: clean,
};
fs.mkdirSync(path.dirname(OUT), { recursive: true });
fs.writeFileSync(OUT, JSON.stringify(pack, null, 1));

const byGroup = {};
for (const q of clean) byGroup[q.group] = (byGroup[q.group] || 0) + 1;
console.log('\nBy template:', stats);
console.log('By group:', byGroup);
console.log(`\nWrote ${clean.length} questions to ${OUT}`);
