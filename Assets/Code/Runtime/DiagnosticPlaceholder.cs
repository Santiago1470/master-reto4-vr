using UnityEngine;
using UnityEngine.Events;

namespace VirooForge
{
    [CreateAssetMenu(menuName = "VirooForge/Diagnostic Placeholder", fileName = "DiagnosticPlaceholder")]
    public sealed class DiagnosticPlaceholder : ScriptableObject
    {
        [TextArea] public string connectionNote = "Conectar aquí el cuestionario de la Fase 4.";
        public UnityEvent onDiagnosticRequested = new UnityEvent();
    }
}
