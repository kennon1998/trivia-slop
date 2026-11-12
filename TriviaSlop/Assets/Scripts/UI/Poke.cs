using UnityEngine;
using UnityEngine.EventSystems;

namespace TriviaSlop
{
    /// <summary>Click an avatar: it hops, squeaks and looks shocked.</summary>
    public class Poke : MonoBehaviour, IPointerClickHandler
    {
        public Avatar avatar;

        public void OnPointerClick(PointerEventData e)
        {
            avatar.Bounce();
            avatar.SetMood(Avatar.Mood.Shocked);
            Sfx.Play(Sfx.Id.Join, 0.7f, Random.Range(0.9f, 1.4f));
            CancelInvoke();
            Invoke(nameof(Calm), 0.8f);
        }

        void Calm() => avatar.SetMood(Avatar.Mood.Idle);
    }
}
