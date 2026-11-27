using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace VirooForge
{
    public enum ExperienceState
    {
        Llegada, Bienvenida, Privacidad, Diagnostico, Tutorial, Seguridad,
        CaminoAEstacion, Practica, CaminoAInicio, Resumen
    }

    [Serializable]
    public sealed class ExperienceStateToggle
    {
        public ExperienceState state;
        public bool enabled = true;
    }

    public sealed class ExperienceFlowManager : MonoBehaviour
    {
        [Header("Flujo (desactiva un estado para saltarlo desde el Inspector)")]
        public List<ExperienceStateToggle> stateToggles = new List<ExperienceStateToggle>();
        public ExperienceState currentState = ExperienceState.Llegada;
        [Header("Contenido conectable")]
        public PracticeDefinition activePractice;
        public List<PracticeDefinition> availablePractices = new List<PracticeDefinition>();
        public DiagnosticPlaceholder diagnosticPlaceholder;
        [Header("Referencias de escena")]
        public TMP_Text screenTitle;
        public TMP_Text screenBody;
        public Button continueButton;
        public Button teacherPracticeButtonTemplate;
        public Transform teacherPracticeButtonParent;
        public GameObject worldCanvas;
        public GameObject teacherPanel;
        public Transform student;
        public GameObject guideArrows;
        public GameObject returnGuideArrows;
        public GameObject startMarker;
        public GameObject stationMarker;
        public Transform testObject;
        public PracticeRunnerHook practiceRunner;
        public DoorArrivalController arrivalDoor;
        public UnityEvent<ExperienceState> onStateChanged = new UnityEvent<ExperienceState>();

        string anonymousId;
        bool tutorialSelected;
        bool tutorialRotated;
        bool tutorialReleased;
        bool canvasBeforeTeacher;
        readonly List<Button> teacherPracticeButtons = new List<Button>();

        void Awake()
        {
            if (stateToggles.Count == 0)
                foreach (ExperienceState state in Enum.GetValues(typeof(ExperienceState)))
                    stateToggles.Add(new ExperienceStateToggle { state = state, enabled = true });
            anonymousId = "ALU-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            if (continueButton) continueButton.onClick.AddListener(Continue);
            if (practiceRunner) practiceRunner.Completed.AddListener(OnPracticeCompleted);
            if (teacherPanel) teacherPanel.SetActive(false);
            if (worldCanvas) worldCanvas.SetActive(false);
            if (guideArrows) guideArrows.SetActive(false);
            if (returnGuideArrows) returnGuideArrows.SetActive(false);
            if (stationMarker) stationMarker.SetActive(false);
            if (startMarker) startMarker.SetActive(true);
        }

        void Start()
        {
            if (teacherPracticeButtonTemplate && teacherPracticeButtonParent)
                ConfigureTeacherPanel(teacherPracticeButtonTemplate, teacherPracticeButtonParent);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1) && teacherPanel)
            {
                var show = !teacherPanel.activeSelf;
                if (show) { canvasBeforeTeacher = worldCanvas && worldCanvas.activeSelf; if (worldCanvas) worldCanvas.SetActive(true); }
                teacherPanel.SetActive(show);
                if (!show && worldCanvas && !canvasBeforeTeacher) worldCanvas.SetActive(false);
            }
            if (Input.GetKeyDown(KeyCode.Return) && worldCanvas && worldCanvas.activeInHierarchy) Continue();
            if (teacherPanel && teacherPanel.activeSelf)
                for (var i = 0; i < Mathf.Min(availablePractices.Count, 9); i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) SelectPractice(i);
        }

        public void BeginWelcome()
        {
            if (currentState != ExperienceState.Llegada) return;
            if (arrivalDoor) arrivalDoor.CloseAfterEntry();
            Activate(ExperienceState.Bienvenida);
        }

        public void Continue()
        {
            switch (currentState)
            {
                case ExperienceState.Bienvenida: Activate(ExperienceState.Privacidad); break;
                case ExperienceState.Privacidad: Activate(ExperienceState.Diagnostico); break;
                case ExperienceState.Diagnostico: Activate(ExperienceState.Tutorial); break;
                case ExperienceState.Tutorial:
                    if (tutorialSelected && tutorialRotated && tutorialReleased) Activate(ExperienceState.Seguridad);
                    break;
                case ExperienceState.Seguridad: Activate(ExperienceState.CaminoAEstacion); break;
                case ExperienceState.Resumen: RestartExperience(); break;
            }
        }

        public void NotifyTutorialSelected() { tutorialSelected = true; RefreshTutorialMessage(); }
        public void NotifyTutorialRotated() { tutorialRotated = true; RefreshTutorialMessage(); }
        public void NotifyTutorialReleased()
        {
            tutorialReleased = true;
            RefreshTutorialMessage();
            if (tutorialSelected && tutorialRotated) Activate(ExperienceState.Seguridad);
        }

        public void OnEnteredStation()
        {
            if (currentState != ExperienceState.CaminoAEstacion) return;
            if (guideArrows) guideArrows.SetActive(false);
            if (stationMarker) stationMarker.SetActive(false);
            Activate(ExperienceState.Practica);
        }

        public void OnPracticeCompleted()
        {
            if (currentState != ExperienceState.Practica) return;
            Activate(ExperienceState.CaminoAInicio);
        }

        public void OnReturnedToStart()
        {
            if (currentState != ExperienceState.CaminoAInicio) return;
            if (guideArrows) guideArrows.SetActive(false);
            if (returnGuideArrows) returnGuideArrows.SetActive(false);
            Activate(ExperienceState.Resumen);
        }

        public void SelectPractice(int index)
        {
            if (index >= 0 && index < availablePractices.Count) activePractice = availablePractices[index];
        }

        public void RestartExperience()
        {
            tutorialSelected = tutorialRotated = tutorialReleased = false;
            if (practiceRunner) practiceRunner.ResetRunner();
            if (guideArrows) guideArrows.SetActive(false);
            if (returnGuideArrows) returnGuideArrows.SetActive(false);
            if (stationMarker) stationMarker.SetActive(true);
            if (startMarker) startMarker.SetActive(true);
            if (worldCanvas) worldCanvas.SetActive(false);
            currentState = ExperienceState.Llegada;
            if (arrivalDoor) arrivalDoor.OpenOnArrival();
            if (student)
            {
                var spawn = GameObject.Find("Spawn_Alumno");
                if (spawn) student.SetPositionAndRotation(spawn.transform.position, spawn.transform.rotation);
            }
            onStateChanged.Invoke(currentState);
        }

        public void ConfigureTeacherPanel(Button buttonTemplate, Transform buttonParent)
        {
            if (!buttonTemplate || !buttonParent) return;
            foreach (Transform child in buttonParent) Destroy(child.gameObject);
            teacherPracticeButtons.Clear();
            for (var i = 0; i < availablePractices.Count; i++)
            {
                var index = i;
                var button = Instantiate(buttonTemplate, buttonParent);
                var label = button.GetComponentInChildren<TMP_Text>();
                if (label) label.text = availablePractices[i] ? availablePractices[i].practiceName : "PracticeDefinition pendiente";
                button.onClick.AddListener(() => SelectPractice(index));
                teacherPracticeButtons.Add(button);
            }
        }

        void Activate(ExperienceState requested)
        {
            var next = requested;
            var guard = 0;
            while (!IsEnabled(next) && guard++ < 12) next = Next(next);
            currentState = next;
            if (next == ExperienceState.Practica && practiceRunner) practiceRunner.StartPractice(activePractice);
            var showCanvas = next != ExperienceState.Llegada && next != ExperienceState.CaminoAEstacion &&
                             next != ExperienceState.Practica && next != ExperienceState.CaminoAInicio;
            if (worldCanvas) worldCanvas.SetActive(showCanvas);
            if (continueButton) continueButton.gameObject.SetActive(next != ExperienceState.Diagnostico || diagnosticPlaceholder != null);
            if (guideArrows) guideArrows.SetActive(next == ExperienceState.CaminoAEstacion);
            if (returnGuideArrows) returnGuideArrows.SetActive(next == ExperienceState.CaminoAInicio);
            if (startMarker) startMarker.SetActive(next == ExperienceState.Llegada || next == ExperienceState.CaminoAInicio);
            if (stationMarker) stationMarker.SetActive(next == ExperienceState.CaminoAEstacion);
            RenderState();
            onStateChanged.Invoke(currentState);
        }

        bool IsEnabled(ExperienceState state)
        {
            var toggle = stateToggles.Find(item => item.state == state);
            return toggle == null || toggle.enabled;
        }

        static ExperienceState Next(ExperienceState state)
        {
            switch (state)
            {
                case ExperienceState.Bienvenida: return ExperienceState.Privacidad;
                case ExperienceState.Privacidad: return ExperienceState.Diagnostico;
                case ExperienceState.Diagnostico: return ExperienceState.Tutorial;
                case ExperienceState.Tutorial: return ExperienceState.Seguridad;
                case ExperienceState.Seguridad: return ExperienceState.CaminoAEstacion;
                case ExperienceState.CaminoAEstacion: return ExperienceState.Practica;
                case ExperienceState.Practica: return ExperienceState.CaminoAInicio;
                case ExperienceState.CaminoAInicio: return ExperienceState.Resumen;
                case ExperienceState.Llegada: return ExperienceState.Bienvenida;
                default: return ExperienceState.Resumen;
            }
        }

        void RenderState()
        {
            if (!screenTitle || !screenBody) return;
            screenTitle.text = currentState.ToString().ToUpperInvariant();
            switch (currentState)
            {
                case ExperienceState.Bienvenida:
                    screenTitle.text = activePractice ? activePractice.practiceName : "Bienvenido al taller";
                    screenBody.text = activePractice ? activePractice.objective + "\nDuración estimada: " + activePractice.estimatedMinutes + " minutos." :
                        "PracticeDefinition pendiente: conecta aquí nombre, objetivo y duración.";
                    break;
                case ExperienceState.Privacidad:
                    screenBody.text = "ID anónimo de alumno: " + anonymousId + "\nSe registran tiempos, errores y pistas para mejorar la práctica. No se guardan datos personales.";
                    break;
                case ExperienceState.Diagnostico:
                    screenBody.text = diagnosticPlaceholder ? diagnosticPlaceholder.connectionNote : "Cuestionario de Fase 4 pendiente. Conecta aquí DiagnosticPlaceholder.";
                    if (diagnosticPlaceholder) diagnosticPlaceholder.onDiagnosticRequested.Invoke();
                    break;
                case ExperienceState.Tutorial:
                    screenBody.text = TutorialStatus();
                    break;
                case ExperienceState.Seguridad:
                    screenBody.text = "1. Comprueba que la bicicleta está bien sujeta al soporte.\n2. Usa la herramienta correcta.\n3. Verifica el trabajo antes de terminar.\n\nPulsa Confirmar para continuar.";
                    break;
                case ExperienceState.Resumen:
                    screenBody.text = "Práctica finalizada.\n" + (activePractice ? activePractice.practiceName : "Práctica pendiente") +
                                      "\nID anónimo: " + anonymousId + "\nConecta aquí los resultados POST.";
                    break;
                default:
                    screenBody.text = "Completa la acción para continuar.";
                    break;
            }
            if (continueButton)
            {
                var label = continueButton.GetComponentInChildren<TMP_Text>();
                if (label) label.text = currentState == ExperienceState.Seguridad ? "Confirmar" : currentState == ExperienceState.Resumen ? "Reiniciar" : "Continuar";
                continueButton.interactable = currentState != ExperienceState.Tutorial || (tutorialSelected && tutorialRotated && tutorialReleased);
            }
        }

        string TutorialStatus()
        {
            if (!tutorialSelected) return "Tutorial de controles\n1. Haz clic en el objeto de prueba para seleccionarlo y tomarlo.";
            if (!tutorialRotated) return "Objeto tomado. Gíralo con la rueda del mouse.";
            if (!tutorialReleased) return "Bien. Suelta el objeto con otro clic.";
            return "Tutorial completado. Pulsa Continuar.";
        }

        void RefreshTutorialMessage() { if (currentState == ExperienceState.Tutorial) RenderState(); }
    }

}
