using UnityEngine;

namespace VirooForge
{
    public sealed class DoorArrivalController : MonoBehaviour
    {
        public float openAngle = 90f;
        public float speed = 65f;
        public bool openOnStart = true;
        Quaternion closedRotation;
        Quaternion openRotation;
        Quaternion target;
        void Awake() { closedRotation = transform.localRotation; openRotation = closedRotation * Quaternion.Euler(0, openAngle, 0); target = openOnStart ? openRotation : closedRotation; }
        void Update() { transform.localRotation = Quaternion.RotateTowards(transform.localRotation, target, speed * Time.deltaTime); }
        public void OpenOnArrival() { target = openRotation; }
        public void CloseAfterEntry() { target = closedRotation; }
    }
}
