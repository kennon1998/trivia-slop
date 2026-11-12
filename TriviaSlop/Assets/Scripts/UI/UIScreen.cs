using UnityEngine;

namespace TriviaSlop
{
    /// <summary>Base for full-screen states. Screens build themselves in code on first use.</summary>
    public abstract class UIScreen : MonoBehaviour
    {
        public RectTransform Root { get; private set; }
        protected App App { get; private set; }
        protected CanvasGroup Group { get; private set; }

        public void Init(App app)
        {
            App = app;
            Root = (RectTransform)transform;
            Group = Root.Group();
            Build();
            gameObject.SetActive(false);
        }

        protected abstract void Build();
        public virtual void OnShow() { }
        public virtual void OnHide() { }
        /// <summary>Called on every network state update while this screen is current.</summary>
        public virtual void OnState(NetState s, bool phaseChanged) { }
        /// <summary>Escape / back pressed. Return true if handled.</summary>
        public virtual bool OnBack() => false;
    }
}
