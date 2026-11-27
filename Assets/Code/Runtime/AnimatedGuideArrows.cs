using UnityEngine;

namespace VirooForge
{
    public sealed class AnimatedGuideArrows : MonoBehaviour
    {
        public float pulseSpeed = 2f;
        Vector3 initialScale;
        void Awake() { initialScale = transform.localScale; }
        void Update() { var pulse = 0.9f + Mathf.PingPong(Time.time * pulseSpeed, 0.18f); transform.localScale = new Vector3(initialScale.x * pulse, initialScale.y, initialScale.z); }
    }
}
