using UnityEngine;
using UnityEngine.Events;

namespace VirooForge
{
    public sealed class PracticeRunnerHook : MonoBehaviour
    {
        public UnityEvent<PracticeDefinition> onPracticeStarted = new UnityEvent<PracticeDefinition>();
        public UnityEvent Completed = new UnityEvent();
        public bool isRunning;
        public PracticeDefinition currentPractice;
        public void StartPractice(PracticeDefinition definition) { currentPractice = definition; isRunning = true; onPracticeStarted.Invoke(definition); }
        public void CompletePractice() { if (!isRunning) return; isRunning = false; Completed.Invoke(); }
        public void ResetRunner() { isRunning = false; currentPractice = null; }
    }
}
