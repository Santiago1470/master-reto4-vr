using UnityEngine;

namespace VirooForge
{
    public sealed class ExperienceZone : MonoBehaviour
    {
        public ExperienceFlowManager manager;
        public ExperienceState expectedState;
        void OnTriggerEnter(Collider other)
        {
            if (!manager || !other.CompareTag("Player")) return;
            if (expectedState == ExperienceState.Llegada)
            {
                if (manager.currentState == ExperienceState.CaminoAInicio) manager.OnReturnedToStart();
                else manager.BeginWelcome();
            }
            else if (expectedState == ExperienceState.CaminoAEstacion) manager.OnEnteredStation();
            else if (expectedState == ExperienceState.CaminoAInicio) manager.OnReturnedToStart();
        }
    }
}
