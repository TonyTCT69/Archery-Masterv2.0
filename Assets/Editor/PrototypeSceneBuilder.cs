#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using ArcheryMaster.Core;
using ArcheryMaster.Gameplay;
using ArcheryMaster.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PrototypeSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string ArrowPrefabPath = "Assets/Prefabs/Arrow.prefab";
    private const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";
    private const string PointReferencePath = "Assets/Settings/PrototypePointAction.asset";
    private const string ClickReferencePath = "Assets/Settings/PrototypeClickAction.asset";

    private static readonly List<string> Warnings = new List<string>();

    [MenuItem("Tools/Medieval Archer/Build Prototype Scene")]
    public static void BuildPrototypeScene()
    {
        Warnings.Clear();

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (File.Exists(ScenePath))
        {
            Scene existingScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (existingScene.GetRootGameObjects().Length > 0 &&
                !EditorUtility.DisplayDialog(
                    "Reconstruire la scene de prototype ?",
                    "Assets/Scenes/Game.unity contient deja des objets. Son contenu sera remplace par la scene de test.",
                    "Reconstruire",
                    "Annuler"))
            {
                return;
            }
        }

        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Scenes");

        ArrowProjectile arrowPrefab = CreateArrowPrefab();
        InputActionReference pointAction = GetOrCreateActionReference("UI", "Point", PointReferencePath);
        InputActionReference clickAction = GetOrCreateActionReference("UI", "Click", ClickReferencePath);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject game = CreateObject("Game", null);

        Camera gameplayCamera = CreateCamera(game.transform);
        GameManager gameManager = CreateObject("GameManager", game.transform).AddComponent<GameManager>();

        Transform level = CreateObject("Level", game.transform).transform;
        CreateGround(level);
        Transform archer = CreateArcher(level);
        BowController bowController = CreateBow(archer, out Transform arrowSpawnPoint);
        Target target = CreateTarget(level);
        Hazard protectedCharacter = CreateProtectedCharacter(level);
        WorldBounds worldBounds = CreateWorldBounds(level);

        TrajectoryPreview trajectoryPreview = CreateTrajectoryLine(game.transform);
        GameHud gameHud = CreateCanvas(game.transform, gameManager);

        AssignObject(gameManager, "bowController", bowController);

        AssignObject(bowController, "gameplayCamera", gameplayCamera);
        AssignObject(bowController, "arrowSpawnPoint", arrowSpawnPoint);
        AssignObject(bowController, "arrowPrefab", arrowPrefab);
        AssignObject(bowController, "trajectoryPreview", trajectoryPreview);
        AssignObject(bowController, "gameManager", gameManager);
        AssignObject(bowController, "worldBounds", worldBounds);
        AssignObject(bowController, "pointerPositionAction", pointAction);
        AssignObject(bowController, "pointerPressAction", clickAction);

        AssignObject(target, "attachmentTransform", target.transform);
        AssignObject(protectedCharacter, "attachmentTransform", protectedCharacter.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeGameObject = game;
        EditorGUIUtility.PingObject(game);

        foreach (string warning in Warnings)
        {
            Debug.LogWarning("[PrototypeSceneBuilder] " + warning);
        }

        string summary = Warnings.Count == 0
            ? "Toutes les references indispensables ont ete assignees."
            : Warnings.Count + " avertissement(s) ont ete ecrits dans la Console.";
        Debug.Log("[PrototypeSceneBuilder] Scene creee et sauvegardee dans " + ScenePath + ". " + summary);
        EditorUtility.DisplayDialog("Prototype Medieval Archer", "La scene de test a ete construite.\n\n" + summary, "OK");
    }

    private static Camera CreateCamera(Transform parent)
    {
        GameObject cameraObject = CreateObject("Main Camera", parent);
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.aspect = 16f / 9f;
        camera.backgroundColor = new Color(0.16f, 0.24f, 0.34f, 1f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        cameraObject.AddComponent<AudioListener>();
        return camera;
    }

    private static void CreateGround(Transform parent)
    {
        GameObject ground = CreateSpriteObject("Ground", parent, new Color(0.26f, 0.42f, 0.18f));
        ground.transform.localPosition = new Vector3(0f, -3.5f, 0f);
        ground.transform.localScale = new Vector3(18f, 1f, 1f);
        ground.AddComponent<BoxCollider2D>();
    }

    private static Transform CreateArcher(Transform parent)
    {
        GameObject archer = CreateSpriteObject("Archer", parent, new Color(0.18f, 0.45f, 0.78f));
        archer.transform.localPosition = new Vector3(-6f, -1.75f, 0f);
        archer.transform.localScale = new Vector3(0.8f, 2.5f, 1f);
        return archer.transform;
    }

    private static BowController CreateBow(Transform parent, out Transform arrowSpawnPoint)
    {
        GameObject bow = CreateSpriteObject("Bow", parent, new Color(0.45f, 0.22f, 0.08f));
        bow.transform.localPosition = new Vector3(0.82f, 0.1f, -0.1f);
        // Compensate for the Archer parent's non-unit scale so the bow remains
        // approximately 0.14 x 1.65 world units.
        bow.transform.localScale = new Vector3(0.175f, 0.66f, 1f);
        bow.GetComponent<SpriteRenderer>().sortingOrder = 2;
        BowController controller = bow.AddComponent<BowController>();

        GameObject spawn = CreateObject("ArrowSpawnPoint", bow.transform);
        spawn.transform.localPosition = new Vector3(3.2f, 0f, 0f);
        arrowSpawnPoint = spawn.transform;
        return controller;
    }

    private static Target CreateTarget(Transform parent)
    {
        GameObject targetObject = CreateSpriteObject("Target", parent, new Color(0.86f, 0.18f, 0.14f));
        targetObject.transform.localPosition = new Vector3(6f, -0.3f, 0f);
        targetObject.transform.localScale = new Vector3(1.2f, 2.2f, 1f);
        BoxCollider2D collider = targetObject.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        return targetObject.AddComponent<Target>();
    }

    private static Hazard CreateProtectedCharacter(Transform parent)
    {
        GameObject character = CreateSpriteObject("ProtectedCharacter", parent, new Color(0.9f, 0.72f, 0.22f));
        character.transform.localPosition = new Vector3(3.2f, -2.15f, 0f);
        character.transform.localScale = new Vector3(0.75f, 1.7f, 1f);
        BoxCollider2D collider = character.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        return character.AddComponent<Hazard>();
    }

    private static WorldBounds CreateWorldBounds(Transform parent)
    {
        GameObject boundsObject = CreateObject("WorldBounds", parent);
        WorldBounds bounds = boundsObject.AddComponent<WorldBounds>();
        SetVector2(bounds, "center", Vector2.zero);
        SetVector2(bounds, "size", new Vector2(24f, 14f));
        SetFloat(bounds, "exitDelay", 0.25f);
        return bounds;
    }

    private static TrajectoryPreview CreateTrajectoryLine(Transform parent)
    {
        GameObject lineObject = CreateObject("TrajectoryLine", parent);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.startWidth = 0.045f;
        line.endWidth = 0.02f;
        line.startColor = new Color(1f, 1f, 1f, 0.8f);
        line.endColor = new Color(1f, 1f, 1f, 0.1f);
        line.positionCount = 0;
        line.sortingOrder = 5;
        line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        if (line.sharedMaterial == null) Warn("Le materiau Unity Sprites-Default est introuvable pour TrajectoryLine.");

        TrajectoryPreview preview = lineObject.AddComponent<TrajectoryPreview>();
        SetInt(preview, "pointCount", 24);
        SetFloat(preview, "timeBetweenPoints", 0.08f);
        return preview;
    }

    private static GameHud CreateCanvas(Transform parent, GameManager gameManager)
    {
        GameObject canvasObject = CreateObject("Canvas", parent, typeof(RectTransform));
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        TMP_Text statusText = CreateText("StatusText", canvasObject.transform, "Visez et tirez", 36f,
            new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(700f, 80f));

        GameObject powerBar = CreateUiImage("PowerBar", canvasObject.transform, new Color(0.08f, 0.08f, 0.08f, 0.75f));
        RectTransform powerRect = powerBar.GetComponent<RectTransform>();
        SetRect(powerRect, new Vector2(0.5f, 0f), new Vector2(0f, 55f), new Vector2(420f, 34f));
        GameObject powerFill = CreateUiImage("Fill", powerBar.transform, new Color(0.95f, 0.65f, 0.12f, 1f));
        RectTransform fillRect = powerFill.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0.65f, 1f);
        fillRect.offsetMin = new Vector2(4f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);
        Warn("PowerBar est creee comme indicateur visuel statique : aucun champ PowerBar n'existe dans GameHud ou BowController.");

        GameObject victoryPanel = CreatePanel("VictoryPanel", canvasObject.transform, new Color(0.12f, 0.55f, 0.2f, 0.88f), "VICTOIRE");
        GameObject defeatPanel = CreatePanel("DefeatPanel", canvasObject.transform, new Color(0.65f, 0.12f, 0.12f, 0.88f), "DEFAITE");
        GameObject restartObject = CreateButton("RestartButton", canvasObject.transform, "Rejouer");
        Button restartButton = restartObject.GetComponent<Button>();

        GameObject eventSystemObject = CreateObject("EventSystem", canvasObject.transform);
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();

        GameHud hud = canvasObject.AddComponent<GameHud>();
        AssignObject(hud, "gameManager", gameManager);
        AssignObject(hud, "stateLabel", statusText);
        AssignObject(hud, "victoryPanel", victoryPanel);
        AssignObject(hud, "defeatPanel", defeatPanel);
        AssignObject(hud, "replayButton", restartButton);

        victoryPanel.SetActive(false);
        defeatPanel.SetActive(false);
        return hud;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color, string label)
    {
        GameObject panel = CreateUiImage(name, parent, color);
        SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(520f, 150f));
        CreateText("Label", panel.transform, label, 44f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 100f));
        return panel;
    }

    private static GameObject CreateButton(string name, Transform parent, string label)
    {
        GameObject buttonObject = CreateUiImage(name, parent, new Color(0.18f, 0.27f, 0.42f, 0.95f));
        SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(-150f, 55f), new Vector2(240f, 70f));
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        CreateText("Label", buttonObject.transform, label, 30f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 60f));
        return buttonObject;
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float size,
        Vector2 anchor, Vector2 position, Vector2 dimensions)
    {
        GameObject textObject = CreateObject(name, parent, typeof(RectTransform));
        TextMeshProUGUI label = textObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        SetRect(textObject.GetComponent<RectTransform>(), anchor, position, dimensions);
        return label;
    }

    private static GameObject CreateUiImage(string name, Transform parent, Color color)
    {
        GameObject imageObject = CreateObject(name, parent, typeof(RectTransform));
        Image image = imageObject.AddComponent<Image>();
        image.color = color;
        image.sprite = GetTemporarySprite();
        return imageObject;
    }

    private static ArrowProjectile CreateArrowPrefab()
    {
        GameObject arrow = new GameObject("Arrow");
        try
        {
            SpriteRenderer renderer = arrow.AddComponent<SpriteRenderer>();
            renderer.sprite = GetTemporarySprite();
            renderer.color = new Color(0.95f, 0.8f, 0.2f, 1f);
            renderer.sortingOrder = 6;
            arrow.transform.localScale = new Vector3(1.2f, 0.08f, 1f);

            Rigidbody2D body = arrow.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.mass = 1f;
            body.gravityScale = 1f;
            body.linearDamping = 0f;
            body.angularDamping = 0.05f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            BoxCollider2D collider = arrow.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;

            ArrowProjectile projectile = arrow.AddComponent<ArrowProjectile>();
            GameObject tip = new GameObject("ArrowTip");
            tip.transform.SetParent(arrow.transform, false);
            tip.transform.localPosition = new Vector3(0.5f, 0f, 0f);
            AssignObject(projectile, "arrowTip", tip.transform);
            SetFloat(projectile, "gravityScale", 1f);
            SetFloat(projectile, "minimumSpeedToRotate", 0.05f);
            SetFloat(projectile, "spriteAngleOffset", 0f);
            SetFloat(projectile, "lowSpeedStopDelay", 0.35f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(arrow, ArrowPrefabPath);
            if (prefab == null)
            {
                Warn("Le prefab Arrow n'a pas pu etre enregistre dans " + ArrowPrefabPath + ".");
                return null;
            }
            return prefab.GetComponent<ArrowProjectile>();
        }
        finally
        {
            Object.DestroyImmediate(arrow);
        }
    }

    private static InputActionReference GetOrCreateActionReference(string mapName, string actionName, string assetPath)
    {
        InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if (inputAsset == null)
        {
            Warn("Asset Input System introuvable : " + InputActionsPath);
            return null;
        }

        InputAction action = inputAsset.FindAction(mapName + "/" + actionName, false);
        if (action == null)
        {
            Warn("Action Input System introuvable : " + mapName + "/" + actionName);
            return null;
        }

        InputActionReference reference = AssetDatabase.LoadAssetAtPath<InputActionReference>(assetPath);
        if (reference == null)
        {
            reference = InputActionReference.Create(action);
            AssetDatabase.CreateAsset(reference, assetPath);
        }
        else
        {
            reference.Set(action);
            EditorUtility.SetDirty(reference);
        }
        return reference;
    }

    private static GameObject CreateSpriteObject(string name, Transform parent, Color color)
    {
        GameObject gameObject = CreateObject(name, parent);
        SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = GetTemporarySprite();
        renderer.color = color;
        return gameObject;
    }

    private static Sprite GetTemporarySprite()
    {
        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (sprite == null)
        {
            Warn("Le sprite primitif Unity UI/Skin/UISprite.psd est introuvable.");
        }
        return sprite;
    }

    private static GameObject CreateObject(string name, Transform parent, params System.Type[] components)
    {
        GameObject gameObject = components.Length == 0 ? new GameObject(name) : new GameObject(name, components);
        Undo.RegisterCreatedObjectUndo(gameObject, "Build Medieval Archer Prototype");
        if (parent != null) gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static bool AssignObject(Object target, string fieldName, Object value)
    {
        if (target == null)
        {
            Warn("Impossible d'assigner '" + fieldName + "' : le composant cible est absent.");
            return false;
        }
        if (value == null)
        {
            Warn(target.GetType().Name + "." + fieldName + " n'a pas pu etre assigne : reference source absente.");
            return false;
        }

        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(fieldName);
        if (property == null)
        {
            Warn("Champ serialise introuvable : " + target.GetType().Name + "." + fieldName);
            return false;
        }
        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
        return true;
    }

    private static void SetFloat(Object target, string fieldName, float value)
    {
        SetValue(target, fieldName, property => property.floatValue = value);
    }

    private static void SetInt(Object target, string fieldName, int value)
    {
        SetValue(target, fieldName, property => property.intValue = value);
    }

    private static void SetVector2(Object target, string fieldName, Vector2 value)
    {
        SetValue(target, fieldName, property => property.vector2Value = value);
    }

    private static void SetValue(Object target, string fieldName, System.Action<SerializedProperty> assign)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(fieldName);
        if (property == null)
        {
            Warn("Champ serialise introuvable : " + target.GetType().Name + "." + fieldName);
            return;
        }
        assign(property);
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string folderName = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int index = scenes.FindIndex(item => item.path == scenePath);
        if (index >= 0)
        {
            scenes[index] = new EditorBuildSettingsScene(scenePath, true);
        }
        else
        {
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void Warn(string message)
    {
        if (!Warnings.Contains(message)) Warnings.Add(message);
    }
}
#endif
