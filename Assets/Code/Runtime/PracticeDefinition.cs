using UnityEngine;

namespace VirooForge
{
    [CreateAssetMenu(menuName = "VirooForge/Practice Definition", fileName = "PracticeDefinition")]
    public sealed class PracticeDefinition : ScriptableObject
    {
        public string practiceName = "Práctica de mantenimiento de bicicleta urbana";
        [TextArea] public string objective = "Identificar y desmontar los componentes indicados siguiendo el procedimiento seguro.";
        [Min(1)] public int estimatedMinutes = 20;
    }
}
