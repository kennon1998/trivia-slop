using UnityEngine;

namespace TriviaSlop
{
    /// <summary>Fakes a horizontal propeller spinning (seen from the side) by flipping its x-scale.</summary>
    public class PropellerSpin : MonoBehaviour
    {
        public float speed = 13f;
        float _phase;

        void Awake() => _phase = Random.value * 6f;

        void Update()
        {
            float c = Mathf.Cos(Time.unscaledTime * speed + _phase);
            transform.localScale = new Vector3(c, 1f, 1f);
        }
    }
}
