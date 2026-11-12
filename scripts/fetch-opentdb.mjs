// Downloads the verified Open Trivia Database question set into its own pack file inside the
// Unity project (StreamingAssets/Questions/opentdb.json). Questions are stored exactly as served
// (only the transport encoding is removed), so the file stays an unmodified CC BY-SA 4.0
// collection. Never hand-edit it: edited questions would have to be released under CC BY-SA.
//
//   npm run fetch-questions
//
// The API allows one request per 5 seconds, so a full pull takes roughly 10 minutes.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';

const ROOT = path.join(path.dirname(fileURLToPath(import.meta.url)), '..');
const OUT = path.join(ROOT, 'TriviaSlop', 'Assets', 'StreamingAssets', 'Questions', 'opentdb.json');
const API = 'https://opentdb.com';
const GAP = 5300;

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const dec = (s) => decodeURIComponent(s);
let last = 0;

async function api(pathname, paced = false) {
  for (let attempt = 0; attempt < 10; attempt++) {
    if (paced) {
      const wait = last + GAP - Date.now();
      if (wait > 0) await sleep(wait);
    }
    try {
      const res = await fetch(API + pathname);
      last = Date.now();
      if (res.status === 429) { await sleep(GAP); continue; }
      const json = await res.json();
      if (json.response_code === 5) { await sleep(GAP); continue; }
      return json;
    } catch {
      last = Date.now();
      await sleep(3000);
    }
  }
  throw new Error(`Giving up on ${pathname}`);
}

const byId = new Map();

function save() {
  const pack = {
    pack: {
      id: 'opentdb',
      name: 'Open Trivia Database',
      source: 'https://opentdb.com',
      license: 'CC BY-SA 4.0',
      licenseUrl: 'https://creativecommons.org/licenses/by-sa/4.0/',
      modified: false,
      fetchedAt: new Date().toISOString(),
    },
    questions: [...byId.values()],
  };
  fs.mkdirSync(path.dirname(OUT), { recursive: true });
  fs.writeFileSync(OUT, JSON.stringify(pack, null, 1));
}

const { token } = await api('/api_token.php?command=request');
if (!token) throw new Error('Could not get a session token');
const { trivia_categories: categories } = await api('/api_category.php');

for (const cat of categories) {
  const info = await api(`/api_count.php?category=${cat.id}`);
  let remaining = info.category_question_count?.total_question_count ?? 0;
  let got = 0;
  while (remaining > 0) {
    const amount = Math.min(50, remaining);
    const r = await api(`/api.php?amount=${amount}&category=${cat.id}&token=${token}&encode=url3986`, true);
    if (r.response_code === 0 && r.results.length) {
      for (const q of r.results) {
        const category = dec(q.category);
        const prompt = dec(q.question);
        const id = 'otdb-' + crypto.createHash('sha1').update(category + '|' + prompt).digest('hex').slice(0, 12);
        byId.set(id, {
          id,
          category,
          difficulty: dec(q.difficulty),
          type: dec(q.type),
          prompt,
          correct: dec(q.correct_answer),
          distractors: q.incorrect_answers.map(dec),
        });
      }
      got += r.results.length;
      remaining -= r.results.length;
    } else if (r.response_code === 1 && amount > 1) {
      remaining = Math.floor(amount / 2); // fewer left than the count endpoint reported
    } else if (r.response_code === 3) {
      throw new Error('Session token was rejected');
    } else {
      break; // token exhausted for this category
    }
  }
  save();
  console.log(`${cat.name}: ${got}  (total ${byId.size})`);
}

console.log(`Done. ${byId.size} questions written to ${OUT}`);
