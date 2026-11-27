using UnityEngine;

namespace VirooForge
{
    public sealed class ArrivalDoorSensor : MonoBehaviour
    {
        public DoorArrivalController door;
        void OnTriggerEnter(Collider other) { if (other.CompareTag("Player") && door) door.CloseAfterEntry(); }
    }
}
