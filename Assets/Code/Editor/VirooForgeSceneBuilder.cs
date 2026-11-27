using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VirooForge;

public static class VirooForgeSceneBuilder
{
    const string AulaPath = "Assets/3DModels/Aula_Deusto_Unity.fbx";
    const string BikePath = "Assets/3DModels/Bicicleta_Urbana_Piezas_v2.fbx";
    const string ScenePath = "Assets/Scenes/VirooForge_Demo_Bicicleta.unity";
    const string DataPath = "Assets/Data/VirooForge";
    static readonly string[] WheelPartNames = { "Rueda_Trasera_Llanta", "Rueda_Trasera_Rin", "Rueda_Trasera_Rayos", "Rueda_Trasera_Maza", "Pinon", "Eje_Trasero" };
    static readonly string[] InteractiveNames = { "Freno_Trasero", "Cadena", "Tuerca", "Arandela", "Llave_15mm" };

    [MenuItem("VirooForge/Build Demo Bicicleta")]
    public static void Build()
    {
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(AulaPath) || !AssetDatabase.LoadAssetAtPath<GameObject>(BikePath))
        {
            EditorUtility.DisplayDialog("VirooForge", "No se encuentran ambos FBX en Assets/3DModels.", "OK");
            return;
        }
        EnsureFolder("Assets/Data");
        EnsureFolder(DataPath);
        var diagnostic = GetOrCreateDiagnostic();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var aula = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AulaPath));
        aula.name = "Aula_Deusto_Unity";
        aula.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        ConfigureStaticFlags(aula.transform);

        var aulaBounds = GetBounds(aula.transform);
        var tv = FindNamed(aula.transform, "Pantalla_TV");
        var door3 = FindNamed(aula.transform, "Puerta_3");
        var screenPosition = tv ? GetBounds(tv).center : new Vector3(aulaBounds.center.x, aulaBounds.min.y + 1.8f, aulaBounds.min.z + 0.3f);
        if (!tv)
        {
            Debug.LogWarning("VirooForge: no se encontró Pantalla_TV; se creó una pantalla de sustitución para conectar el modelo después.");
            var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube); fallback.name = "Pantalla_TV_PENDIENTE"; fallback.transform.position = screenPosition;
            fallback.transform.localScale = new Vector3(1.6f, 0.9f, 0.08f);
            tv = fallback.transform;
        }
        var towardRoom = (aulaBounds.center - screenPosition); towardRoom.y = 0;
        var roomForward = towardRoom.sqrMagnitude > 0.01f ? towardRoom.normalized : Vector3.forward;
        var startPosition = screenPosition + roomForward * 2.5f;
        startPosition.y = aulaBounds.min.y + 0.02f;
        var doorInward = door3 ? aulaBounds.center - GetBounds(door3).center : roomForward;
        doorInward.y = 0;
        if (doorInward.sqrMagnitude > 0.01f) doorInward.Normalize(); else doorInward = roomForward;
        var spawnPosition = door3 ? GetBounds(door3).center + doorInward * 0.65f : new Vector3(aulaBounds.min.x + 1f, aulaBounds.min.y, aulaBounds.center.z);
        spawnPosition.y = aulaBounds.min.y + 0.08f;

        var practice = LoadPracticeDefinitions();
        var bike = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BikePath));
        bike.name = "Bicicleta_Urbana_Piezas_v2";
        bike.transform.position = Vector3.zero;
        var bikeBounds = GetBounds(bike.transform);
        var bikeSpot = FindBikeSpot(aulaBounds, bikeBounds, aula.transform);
        var move = bikeSpot - bikeBounds.center; move.y = aulaBounds.min.y - bikeBounds.min.y;
        bike.transform.position += move;
        bikeBounds = GetBounds(bike.transform);

        var stationPosition = bikeBounds.center; stationPosition.y = aulaBounds.min.y;
        RelocateFurniture(aula.transform, startPosition, stationPosition, aulaBounds);
        var fromStationToStudent = startPosition - stationPosition; fromStationToStudent.y = 0;
        var chain = FindNamed(bike.transform, "Cadena");
        if (chain && fromStationToStudent.sqrMagnitude > 0.01f)
        {
            var chainDir = GetBounds(chain).center - bikeBounds.center; chainDir.y = 0;
            if (chainDir.sqrMagnitude > 0.001f)
            {
                var yaw = Quaternion.FromToRotation(chainDir.normalized, fromStationToStudent.normalized);
                bike.transform.rotation = yaw * bike.transform.rotation;
            }
        }
        bikeBounds = GetBounds(bike.transform);
        var postRotationCorrection = new Vector3(bikeSpot.x - bikeBounds.center.x, aulaBounds.min.y - bikeBounds.min.y, bikeSpot.z - bikeBounds.center.z);
        bike.transform.position += postRotationCorrection;
        bikeBounds = GetBounds(bike.transform);
        stationPosition = bikeBounds.center; stationPosition.y = aulaBounds.min.y;
        var bikeGroup = new GameObject("Soporte_y_Bicicleta");
        bikeGroup.transform.position = bike.transform.position;
        bike.transform.SetParent(bikeGroup.transform, true);

        var rearAxle = FindNamed(bike.transform, "Eje_Trasero");
        if (rearAxle)
        {
            var wheelPivot = new GameObject("Rueda_Trasera");
            wheelPivot.transform.SetParent(bike.transform, true);
            wheelPivot.transform.position = rearAxle.transform.position;
            foreach (var partName in WheelPartNames)
            {
                var part = FindNamed(bike.transform, partName);
                if (part && part != wheelPivot.transform) part.SetParent(wheelPivot.transform, true);
            }
            AddBoundsCollider(wheelPivot);
            wheelPivot.AddComponent<Rigidbody>().isKinematic = true;
        }
        else Debug.LogWarning("VirooForge: no se encontró Eje_Trasero en el FBX; la rueda queda sin agrupar.");
        foreach (var name in InteractiveNames)
            foreach (var part in FindAllNamed(bike.transform, name)) AddBoundsCollider(part.gameObject);
        MakeGlassTransparent(aula.transform);

        var startMarker = CreateCircleMarker("Zona_Inicio_Marcador", startPosition + Vector3.up * 0.025f, 1.0f, GetEmissiveMaterial("M_Zona_Inicio", new Color(0.2f, 0.85f, 1f)));
        var stationMarker = CreateCircleMarker("Zona_Estacion_Bici_Marcador", stationPosition + Vector3.up * 0.025f, 1.0f, GetEmissiveMaterial("M_Zona_Estacion_Bici", new Color(1f, 0.65f, 0.16f)));
        stationMarker.SetActive(false);
        var startZone = CreateTrigger("Zona_Inicio", startPosition + Vector3.up * 1f, new Vector3(2f, 2f, 2f));
        var stationZone = CreateTrigger("Zona_Estacion_Bici", stationPosition + Vector3.up * 1f, new Vector3(2.5f, 2f, 2.5f));

        var spawn = new GameObject("Spawn_Alumno"); spawn.transform.SetPositionAndRotation(spawnPosition, Quaternion.LookRotation((startPosition - spawnPosition).normalized, Vector3.up));
        var player = CreatePlayer(spawnPosition, (startPosition - spawnPosition).normalized);
        var playerCamera = player.GetComponentInChildren<Camera>();
        if (tv) CreateWorldCanvas(tv, GetBounds(tv), playerCamera);
        var canvas = GameObject.Find("Canvas_Pantalla_TV");
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var ui = CreateScreenUI(canvas.transform);
        var flowObject = new GameObject("ExperienceFlowManager");
        var manager = flowObject.AddComponent<ExperienceFlowManager>();
        foreach (ExperienceState state in System.Enum.GetValues(typeof(ExperienceState))) manager.stateToggles.Add(new ExperienceStateToggle { state = state, enabled = true });
        manager.activePractice = null;
        manager.availablePractices = practice.ToList();
        manager.diagnosticPlaceholder = diagnostic;
        var teacherPanel = CreateTeacherPanel(canvas.transform, ui.TemplateButton, practice, manager);
        var arrowMaterial = GetEmissiveMaterial("M_VirooForge_Flechas_Emisivo", new Color(0.2f, 0.85f, 1f));
        var arrows = CreateArrowPath(startPosition, stationPosition, arrowMaterial);
        var returnArrows = CreateArrowPath(stationPosition, startPosition, arrowMaterial);
        manager.screenTitle = ui.Title;
        manager.screenBody = ui.Body;
        manager.continueButton = ui.Continue;
        manager.teacherPracticeButtonTemplate = ui.TemplateButton;
        manager.teacherPracticeButtonParent = teacherPanel.transform.Find("Lista_Practicas");
        manager.worldCanvas = canvas;
        manager.teacherPanel = teacherPanel;
        manager.student = player.transform;
        manager.guideArrows = arrows;
        manager.returnGuideArrows = returnArrows;
        manager.startMarker = startMarker;
        manager.stationMarker = stationMarker;
        manager.practiceRunner = new GameObject("PracticeRunner").AddComponent<PracticeRunnerHook>();
        if (door3)
        {
            var doorTarget = door3.GetComponent<DoorArrivalController>() ?? door3.gameObject.AddComponent<DoorArrivalController>();
            doorTarget.openOnStart = true;
            manager.arrivalDoor = doorTarget;
        }
        else Debug.LogWarning("VirooForge: Puerta_3 no aparece en el FBX; se omitió la animación de llegada.");
        startZone.AddComponent<ExperienceZone>().manager = manager;
        startZone.GetComponent<ExperienceZone>().expectedState = ExperienceState.Llegada;
        stationZone.AddComponent<ExperienceZone>().manager = manager;
        stationZone.GetComponent<ExperienceZone>().expectedState = ExperienceState.CaminoAEstacion;
        ConfigureLights(aulaBounds, aula.transform);
        CreateProbes(aulaBounds);
        CreateTutorialTableAndObject(startPosition + roomForward * 1.1f, manager);
        CreateDoorEntrySensor(door3, doorInward, manager);
        AddSettingsAndReferences(manager, ui.TemplateButton, teacherPanel.transform, practice);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = flowObject;
        EditorUtility.DisplayDialog("VirooForge", "Escena creada: " + ScenePath + "\n\nRevisa el encuadre y la orientación del modelo en la Scene View antes de publicar.", "OK");
    }

    struct ScreenUI { public TMP_Text Title, Body; public Button Continue, TemplateButton; }

    static ScreenUI CreateScreenUI(Transform canvas)
    {
        var panel = UiRect("Panel_Secuencia", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1050, 560));
        var panelImage = panel.gameObject.AddComponent<Image>(); panelImage.color = new Color(0.035f, 0.07f, 0.1f, 0.94f);
        var title = CreateText("Titulo", panel, new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), new Vector2(950, 80), 38, FontStyles.Bold);
        var body = CreateText("Contenido", panel, new Vector2(0.5f, 0.49f), new Vector2(0.5f, 0.49f), new Vector2(920, 280), 25, FontStyles.Normal);
        body.alignment = TextAlignmentOptions.Center;
        var button = CreateButton("Continuar", panel, new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.12f), new Vector2(240, 64), "Continuar");
        var template = CreateButton("PracticeButtonTemplate", panel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(220, 50), "PracticeDefinition");
        template.gameObject.SetActive(false);
        return new ScreenUI { Title = title, Body = body, Continue = button, TemplateButton = template };
    }

    static GameObject CreateTeacherPanel(Transform canvas, Button template, PracticeDefinition[] definitions, ExperienceFlowManager manager)
    {
        var panel = UiRect("Panel_Docente_F1", canvas, new Vector2(0.79f, 0.5f), new Vector2(0.79f, 0.5f), Vector2.zero, new Vector2(420, 530)).gameObject;
        panel.AddComponent<Image>().color = new Color(0.08f, 0.1f, 0.15f, 0.97f);
        var title = CreateText("Titulo_Docente", panel.transform, new Vector2(0.5f, 0.91f), new Vector2(0.5f, 0.91f), new Vector2(380, 56), 26, FontStyles.Bold);
        title.text = "MODO DOCENTE (F1)";
        var list = UiRect("Lista_Practicas", panel.transform, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(370, 280));
        var layout = list.gameObject.AddComponent<VerticalLayoutGroup>(); layout.spacing = 8; layout.childControlHeight = false; layout.childForceExpandHeight = false;
        foreach (var definition in definitions)
        {
            var button = Object.Instantiate(template, list);
            button.gameObject.SetActive(true);
            button.GetComponent<RectTransform>().sizeDelta = new Vector2(350, 48);
            var label = button.GetComponentInChildren<TMP_Text>(); if (label) label.text = definition.practiceName;
            button.onClick.AddListener(() => manager.activePractice = definition);
        }
        var note = CreateText("PracticeDefinition_Pendiente", panel.transform, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(360, 65), 16, FontStyles.Italic);
        note.text = definitions.Length == 0 ? "No hay PracticeDefinition todavía.\nConéctala en el Inspector al crearla." : "Selecciona la práctica que se cargará.";
        var restart = CreateButton("ReiniciarExperiencia", panel.transform, new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f), new Vector2(250, 55), "Reiniciar experiencia");
        restart.onClick.AddListener(manager.RestartExperience);
        panel.SetActive(false);
        return panel;
    }

    static void AddSettingsAndReferences(ExperienceFlowManager manager, Button template, Transform panel, PracticeDefinition[] practices)
    {
        var hook = manager.practiceRunner;
        var test = GameObject.Find("Objeto_Prueba_Tutorial");
        if (test) { manager.testObject = test.transform; var gesture = test.AddComponent<TutorialGestureTarget>(); gesture.manager = manager; }
        var start = GameObject.Find("Zona_Inicio");
        var backZone = CreateTrigger("Zona_Retorno_Inicio", start.transform.position, new Vector3(2f, 2f, 2f));
        var returnTrigger = backZone.AddComponent<ExperienceZone>(); returnTrigger.manager = manager; returnTrigger.expectedState = ExperienceState.CaminoAInicio;
        // Bind a concrete Inspector event for integrations that complete the existing Viroo PracticeRunner.
        hook.Completed = new UnityEvent();
        EditorUtility.SetDirty(manager);
    }

    static GameObject CreatePlayer(Vector3 position, Vector3 direction)
    {
        var player = new GameObject("Desktop_Player"); player.tag = "Player"; player.transform.position = position;
        if (direction.sqrMagnitude > 0.001f) player.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        var controller = player.AddComponent<CharacterController>(); controller.height = 1.8f; controller.radius = 0.28f; controller.center = new Vector3(0, 0.9f, 0);
        player.AddComponent<DesktopFirstPersonController>();
        var camera = new GameObject("Camera_Primera_Persona"); camera.transform.SetParent(player.transform, false); camera.transform.localPosition = new Vector3(0, 1.65f, 0); camera.tag = "MainCamera"; camera.AddComponent<Camera>();
        return player;
    }

    static void CreateWorldCanvas(Transform screen, Bounds bounds, Camera camera)
    {
        var go = new GameObject("Canvas_Pantalla_TV", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var rect = go.GetComponent<RectTransform>(); var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = camera;
        rect.sizeDelta = new Vector2(Mathf.Max(0.9f, bounds.size.x) * 1000, Mathf.Max(0.5f, bounds.size.y) * 1000);
        go.transform.SetPositionAndRotation(bounds.center + screen.forward * 0.025f, screen.rotation);
        go.transform.localScale = Vector3.one * 0.001f;
    }

    static GameObject CreateTutorialTableAndObject(Vector3 position, ExperienceFlowManager manager)
    {
        var table = GameObject.CreatePrimitive(PrimitiveType.Cube); table.name = "Mesa_Tutorial"; table.transform.position = position + Vector3.up * 0.42f; table.transform.localScale = new Vector3(1.1f, 0.12f, 0.65f);
        var test = GameObject.CreatePrimitive(PrimitiveType.Cube); test.name = "Objeto_Prueba_Tutorial"; test.transform.position = table.transform.position + Vector3.up * 0.22f; test.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
        test.GetComponent<Renderer>().sharedMaterial = GetEmissiveMaterial("M_Objeto_Prueba", new Color(0.2f, 0.75f, 1f));
        return test;
    }

    static GameObject CreateTrigger(string name, Vector3 position, Vector3 size)
    {
        var go = new GameObject(name); go.transform.position = position;
        var collider = go.AddComponent<BoxCollider>(); collider.size = size; collider.isTrigger = true;
        go.AddComponent<Rigidbody>().isKinematic = true;
        return go;
    }

    static GameObject CreateCircleMarker(string name, Vector3 position, float radius, Material material)
    {
        var marker = new GameObject(name); marker.transform.position = position;
        var line = marker.AddComponent<LineRenderer>(); line.useWorldSpace = false; line.loop = true; line.positionCount = 64; line.widthMultiplier = 0.035f; line.sharedMaterial = material; line.numCapVertices = 4;
        for (int i = 0; i < line.positionCount; i++) { var angle = i * Mathf.PI * 2 / line.positionCount; line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius)); }
        var color = material.GetColor("_BaseColor");
        var light = marker.AddComponent<Light>(); light.color = color; light.type = LightType.Point; light.range = 2.3f; light.intensity = 0.55f;
        return marker;
    }

    static GameObject CreateArrowPath(Vector3 start, Vector3 end, Material material)
    {
        var root = new GameObject("Camino_Guiado_Flechas");
        var delta = end - start; delta.y = 0;
        var distance = delta.magnitude;
        if (distance < 0.1f) return root;
        var direction = delta.normalized;
        var count = Mathf.Clamp(Mathf.FloorToInt(distance / 0.7f), 3, 36);
        for (var i = 1; i < count; i++)
        {
            var point = Vector3.Lerp(start, end, i / (float)count) + Vector3.up * 0.035f;
            CreateArrowBar(root.transform, "Flecha_Guia_" + i.ToString("00") + "_Vara", point, direction, material, 0f, 0.34f);
            CreateArrowBar(root.transform, "Flecha_Guia_" + i.ToString("00") + "_AlaIzq", point + direction * 0.09f, direction, material, -35f, 0.18f);
            CreateArrowBar(root.transform, "Flecha_Guia_" + i.ToString("00") + "_AlaDer", point + direction * 0.09f, direction, material, 35f, 0.18f);
        }
        root.AddComponent<AnimatedGuideArrows>(); root.SetActive(false);
        return root;
    }

    static void CreateArrowBar(Transform parent, string name, Vector3 position, Vector3 direction, Material material, float yaw, float length)
    {
        var bar = GameObject.CreatePrimitive(PrimitiveType.Cube); bar.name = name; bar.transform.SetParent(parent);
        var heading = Quaternion.AngleAxis(yaw, Vector3.up) * direction;
        bar.transform.SetPositionAndRotation(position, Quaternion.LookRotation(heading, Vector3.up));
        bar.transform.localScale = new Vector3(0.055f, 0.025f, length);
        bar.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(bar.GetComponent<Collider>());
    }

    static void RelocateFurniture(Transform aula, Vector3 start, Vector3 station, Bounds room)
    {
        bool IsFurniture(Transform t) { var lower = t.name.ToLowerInvariant(); return lower.Contains("mesa") || lower.Contains("silla"); }
        var candidates = aula.GetComponentsInChildren<Transform>(true).Where(t => IsFurniture(t) && (!t.parent || !t.parent.IsChildOf(aula) || !IsFurniture(t.parent))).ToList();
        foreach (var item in candidates)
        {
            var bounds = GetBounds(item);
            var nearStart = HorizontalDistance(bounds.center, start) < 1.55f;
            var nearBike = HorizontalDistance(bounds.center, station) < 1.8f;
            if (!nearStart && !nearBike) continue;
            var away = bounds.center - room.center; away.y = 0;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            away.Normalize();
            var desired = new Vector3(bounds.center.x + away.x * 2.5f, bounds.center.y, bounds.center.z + away.z * 2.5f);
            desired.x = Mathf.Clamp(desired.x, room.min.x + bounds.extents.x + 0.4f, room.max.x - bounds.extents.x - 0.4f);
            desired.z = Mathf.Clamp(desired.z, room.min.z + bounds.extents.z + 0.4f, room.max.z - bounds.extents.z - 0.4f);
            item.position += new Vector3(desired.x - bounds.center.x, 0, desired.z - bounds.center.z);
        }
    }
    static float HorizontalDistance(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

    static void ConfigureLights(Bounds bounds, Transform aula)
    {
        var luminaires = FindAllNamed(aula, "Techo_Luminarias");
        var points = new List<Vector3>();
        foreach (var luminaire in luminaires)
        {
            var position = GetBounds(luminaire).center; position.y -= 0.15f; points.Add(position);
        }
        if (points.Count == 0)
            for (int x = 1; x <= 3; x++) for (int z = 1; z <= 2; z++) points.Add(new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, x / 4f), bounds.max.y - 0.6f, Mathf.Lerp(bounds.min.z, bounds.max.z, z / 3f)));
        var group = new GameObject("Iluminacion_Aula");
        for (int i = 0; i < points.Count; i++)
        {
            var lightObject = new GameObject("Puntual_Luminaria_" + (i + 1)); lightObject.transform.SetParent(group.transform); lightObject.transform.position = points[i];
            var light = lightObject.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.91f, 0.77f); light.intensity = 420f; light.range = 7f; light.shadows = LightShadows.Soft;
        }
        var sunObject = new GameObject("Directional_Luz_Ventanas"); var sun = sunObject.AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(0.78f, 0.87f, 1f); sun.intensity = 0.65f; sun.shadows = LightShadows.Soft; sunObject.transform.rotation = Quaternion.Euler(35f, -35f, 0);
    }

    static void CreateProbes(Bounds bounds)
    {
        var reflection = new GameObject("ReflectionProbe_Aula").AddComponent<ReflectionProbe>(); reflection.transform.position = bounds.center; reflection.size = bounds.size * 0.95f; reflection.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked; reflection.resolution = 128;
        var groupObject = new GameObject("LightProbeGroup_Aula"); var group = groupObject.AddComponent<LightProbeGroup>();
        var xs = new[] { bounds.min.x + bounds.size.x * 0.2f, bounds.center.x, bounds.max.x - bounds.size.x * 0.2f };
        var zs = new[] { bounds.min.z + bounds.size.z * 0.2f, bounds.center.z, bounds.max.z - bounds.size.z * 0.2f };
        var ys = new[] { bounds.min.y + bounds.size.y * 0.2f, bounds.min.y + bounds.size.y * 0.55f, bounds.max.y - bounds.size.y * 0.2f };
        var probes = new List<Vector3>(); foreach (var x in xs) foreach (var z in zs) foreach (var y in ys) probes.Add(new Vector3(x, y, z) - bounds.center);
        group.probePositions = probes.ToArray(); groupObject.transform.position = bounds.center;
    }

    static void CreateDoorEntrySensor(Transform door, Vector3 inward, ExperienceFlowManager manager)
    {
        if (!door) return;
        var bounds = GetBounds(door); var sensor = CreateTrigger("Zona_Llegada_Puerta", bounds.center + inward * 1.25f, new Vector3(1.4f, 2f, 0.45f));
        sensor.AddComponent<ArrivalDoorSensor>().door = manager.arrivalDoor;
    }

    static void ConfigureStaticFlags(Transform root)
    {
        foreach (var item in root.GetComponentsInChildren<Transform>(true))
        {
            var movable = false;
            for (var ancestor = item; ancestor; ancestor = ancestor.parent)
            {
                var lower = ancestor.name.ToLowerInvariant();
                if (lower.Contains("puerta") || lower.Contains("mesa") || lower.Contains("silla")) { movable = true; break; }
                if (ancestor == root) break;
            }
            GameObjectUtility.SetStaticEditorFlags(item.gameObject, movable ? (StaticEditorFlags)0 : StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.ContributeGI);
        }
    }

    static void MakeGlassTransparent(Transform root)
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Materials/VirooForge");
        var copies = new Dictionary<Material, Material>();
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (var i = 0; i < materials.Length; i++)
            {
                var source = materials[i];
                if (!source || !(source.name.Contains("Vidrio") || source.name.Contains("vidrio"))) continue;
                if (!copies.TryGetValue(source, out var material))
                {
                    var baseName = string.Concat(source.name.Select(c => char.IsLetterOrDigit(c) ? c : '_')) + "_Transparent";
                    var path = "Assets/Materials/VirooForge/" + baseName + ".mat";
                    material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!material)
                    {
                        material = new Material(source) { name = baseName };
                        AssetDatabase.CreateAsset(material, path);
                    }
                    copies[source] = material;
                }
                if (material.shader.name.Contains("Universal Render Pipeline"))
                {
                    material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 0); material.SetFloat("_AlphaClip", 0);
                    material.SetOverrideTag("RenderType", "Transparent"); material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetInt("_ZWrite", 0); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.DisableKeyword("_ALPHATEST_ON");
                }
                else Debug.LogWarning("VirooForge: revisa transparencia del material " + material.name + " (shader " + material.shader.name + ").");
                EditorUtility.SetDirty(material);
                materials[i] = material;
            }
            renderer.sharedMaterials = materials;
        }
    }

    static void AddBoundsCollider(GameObject target)
    {
        if (target.GetComponent<Collider>()) return;
        var renderer = target.GetComponentInChildren<Renderer>(); if (!renderer) return;
        var scale = target.transform.lossyScale;
        var collider = target.AddComponent<BoxCollider>(); collider.center = target.transform.InverseTransformPoint(renderer.bounds.center);
        collider.size = new Vector3(renderer.bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)), renderer.bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)), renderer.bounds.size.z / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));
    }

    static Vector3 FindBikeSpot(Bounds room, Bounds bike, Transform aula)
    {
        var blockers = new List<Bounds>();
        foreach (var renderer in aula.GetComponentsInChildren<Renderer>(true))
        {
            var name = renderer.transform.name.ToLowerInvariant();
            if (name.Contains("mesa") || name.Contains("silla")) blockers.Add(renderer.bounds);
        }
        var xMin = room.min.x + bike.extents.x + 0.5f; var xMax = room.max.x - bike.extents.x - 0.5f;
        var zMin = room.min.z + bike.extents.z + 0.5f; var zMax = room.max.z - bike.extents.z - 0.5f;
        var center = room.center; var candidates = new List<Vector3> { center };
        for (float radius = 1.5f; radius < Mathf.Max(room.size.x, room.size.z) * 0.45f; radius += 1.5f)
            for (int i = 0; i < 16; i++) { var a = i * Mathf.PI * 2 / 16; candidates.Add(new Vector3(center.x + Mathf.Cos(a) * radius, center.y, center.z + Mathf.Sin(a) * radius)); }
        var chosen = candidates.Where(p => p.x >= xMin && p.x <= xMax && p.z >= zMin && p.z <= zMax)
            .OrderBy(p => blockers.Sum(b => OverlapArea(b, p, bike.extents)))
            .Select(p => new Vector3(p.x, room.min.y - bike.min.y + bike.center.y, p.z)).DefaultIfEmpty(room.center).First();
        return chosen;
    }

    static float OverlapArea(Bounds obstacle, Vector3 center, Vector3 half)
    {
        var dx = Mathf.Max(0, Mathf.Min(obstacle.max.x, center.x + half.x) - Mathf.Max(obstacle.min.x, center.x - half.x));
        var dz = Mathf.Max(0, Mathf.Min(obstacle.max.z, center.z + half.z) - Mathf.Max(obstacle.min.z, center.z - half.z));
        return dx * dz;
    }

    static PracticeDefinition[] LoadPracticeDefinitions() => AssetDatabase.FindAssets("t:PracticeDefinition").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<PracticeDefinition>).Where(x => x).ToArray();
    static DiagnosticPlaceholder GetOrCreateDiagnostic()
    {
        var asset = AssetDatabase.LoadAssetAtPath<DiagnosticPlaceholder>(DataPath + "/Diagnostic_Fase4_PENDIENTE.asset");
        if (!asset) { asset = ScriptableObject.CreateInstance<DiagnosticPlaceholder>(); AssetDatabase.CreateAsset(asset, DataPath + "/Diagnostic_Fase4_PENDIENTE.asset"); }
        return asset;
    }
    static void EnsureFolder(string path) { if (!AssetDatabase.IsValidFolder(path)) { var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/'); var name = System.IO.Path.GetFileName(path); EnsureFolder(parent); AssetDatabase.CreateFolder(parent, name); } }
    static Transform FindNamed(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.Equals(name, System.StringComparison.OrdinalIgnoreCase));
    static List<Transform> FindAllNamed(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Where(t => t.name.Equals(name, System.StringComparison.OrdinalIgnoreCase) || t.name.StartsWith(name + "_", System.StringComparison.OrdinalIgnoreCase)).ToList();
    static Bounds GetBounds(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(root.position, Vector3.one);
        var bounds = renderers[0].bounds; foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds); return bounds;
    }
    static RectTransform UiRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)); var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false); rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
    }
    static TMP_Text CreateText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, float fontSize, FontStyles style)
    {
        var rect = UiRect(name, parent, anchorMin, anchorMax, Vector2.zero, size); var text = rect.gameObject.AddComponent<TextMeshProUGUI>(); text.fontSize = fontSize; text.fontStyle = style; text.color = Color.white; text.alignment = TextAlignmentOptions.Center; text.text = name; text.textWrappingMode = TextWrappingModes.Normal; return text;
    }
    static Button CreateButton(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, string label)
    {
        var rect = UiRect(name, parent, anchorMin, anchorMax, Vector2.zero, size); var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(0.12f, 0.48f, 0.72f); var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var text = CreateText("Label", rect, Vector2.zero, Vector2.one, Vector2.zero, 23, FontStyles.Bold); text.text = label; text.margin = new Vector4(8, 4, 8, 4); return button;
    }
    static Material CreateEmissiveMaterial(string name, Color color)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.name = name; material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * 1.8f); material.color = color; return material;
    }
    static Material GetEmissiveMaterial(string name, Color color)
    {
        EnsureFolder("Assets/Materials"); EnsureFolder("Assets/Materials/VirooForge");
        var path = "Assets/Materials/VirooForge/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material) { material = CreateEmissiveMaterial(name, color); AssetDatabase.CreateAsset(material, path); }
        return material;
    }
}
