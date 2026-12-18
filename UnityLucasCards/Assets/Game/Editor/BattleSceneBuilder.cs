using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Builds the portrait battle scene. Menu item: Lucas Cards / Build Battle Scene.
/// </summary>
public static class BattleSceneBuilder
{
    const string ScenePath = "Assets/Game/Scenes/Battle.unity";

    [MenuItem("Lucas Cards/Build Battle Scene")]
    public static void Build()
    {
        var cinzel = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Cinzel SDF.asset");
        var inter = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Inter SDF.asset");
        var background = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Bg/bg_battle01.jpg");
        var playFace = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/play-face.png");
        var howFace = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/how-face.png");
        var panel = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/modal-panel.png");
        var cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameAssets.CardPrefab);
        if (cinzel == null || inter == null)
        {
            Debug.LogError("Battle scene needs the Cinzel and Inter font assets.");
            return;
        }

        if (EditorSceneManager.GetActiveScene().isDirty)
            EditorSceneManager.SaveOpenScenes();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Additive);
        foreach (var root in scene.GetRootGameObjects())
        {
            var sceneCam = root.GetComponent<Camera>();
            if (sceneCam == null) continue;
            sceneCam.backgroundColor = Hex("0b1226");
            sceneCam.clearFlags = CameraClearFlags.SolidColor;
            sceneCam.orthographic = true;
            DisableTaa(sceneCam);
        }

        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        EditorSceneManager.MoveGameObjectToScene(canvasGo, scene);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0f;
        scaler.referencePixelsPerUnit = 100f;

        var bgHost = Ui("Background", canvasGo.transform);
        Stretch(bgHost);
        var bgImage = Ui("Image", bgHost).gameObject.AddComponent<Image>();
        bgImage.sprite = background;
        bgImage.raycastTarget = false;
        var cover = bgHost.gameObject.AddComponent<MenuBackgroundCover>();
        var coverSo = new SerializedObject(cover);
        coverSo.FindProperty("image").objectReferenceValue = bgImage;
        coverSo.ApplyModifiedPropertiesWithoutUndo();

        var veil = Ui("Veil", canvasGo.transform).gameObject.AddComponent<Image>();
        Stretch(veil.rectTransform);
        veil.color = new Color(0.043f, 0.071f, 0.149f, 0.55f);
        veil.raycastTarget = false;

        var safe = Ui("SafeArea", canvasGo.transform);
        Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();
        var column = safe.gameObject.AddComponent<VerticalLayoutGroup>();
        column.padding = new RectOffset(20, 20, 12, 16);
        column.spacing = 12f;
        column.childAlignment = TextAnchor.UpperCenter;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;

        var plaque = Label(safe, "Plaque", cinzel, "Asalto 1", 52f, Hex("f5c451"), 96f);
        plaque.alignment = TextAlignmentOptions.Center;

        var stage = Ui("Stage", safe);
        var stageLe = stage.gameObject.AddComponent<LayoutElement>();
        stageLe.preferredHeight = 1400f;
        stageLe.flexibleHeight = 1f;
        stageLe.minHeight = 400f;
        var gutter = Ui("Gutter", stage);
        gutter.anchorMin = new Vector2(0.5f, 0f);
        gutter.anchorMax = new Vector2(0.5f, 1f);
        gutter.pivot = new Vector2(0.5f, 0.5f);
        gutter.sizeDelta = new Vector2(140f, 0f);
        gutter.anchoredPosition = Vector2.zero;
        var gutterImage = gutter.gameObject.AddComponent<Image>();
        gutterImage.color = new Color(0.04f, 0.06f, 0.12f, 1f);
        gutterImage.raycastTarget = false;
        var gutterElement = gutter.gameObject.AddComponent<LayoutElement>();
        gutterElement.ignoreLayout = true;
        var playerLane = Lane(stage, "Player", new Color(0.145f, 0.388f, 0.922f, 0.28f), true);
        var rivalLane = Lane(stage, "Rival", new Color(0.863f, 0.149f, 0.149f, 0.22f), false);
        var vs = Label(stage, "VS", cinzel, "VS", 42f, Hex("f5c451"), 0f);
        var vsRect = vs.rectTransform;
        vsRect.anchorMin = vsRect.anchorMax = new Vector2(0.5f, 0.5f);
        vsRect.pivot = new Vector2(0.5f, 0.5f);
        vsRect.sizeDelta = new Vector2(120f, 80f);
        vsRect.anchoredPosition = Vector2.zero;
        var vsElement = vs.gameObject.AddComponent<LayoutElement>();
        vsElement.ignoreLayout = true;

        var bar = Ui("Bar", safe);
        var barLe = bar.gameObject.AddComponent<LayoutElement>();
        barLe.preferredHeight = 140f;
        barLe.minHeight = 140f;
        barLe.flexibleHeight = 0f;
        var barRow = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
        barRow.spacing = 16f;
        barRow.childAlignment = TextAnchor.MiddleCenter;
        barRow.childControlWidth = true;
        barRow.childControlHeight = true;
        barRow.childForceExpandWidth = false;
        barRow.childForceExpandHeight = false;
        var pause = Button(bar, "Pause", howFace, cinzel, "II", 42f, Hex("f7f3e8"), 120f, false);
        var resolve = Button(bar, "Resolve", playFace, cinzel, "Resolver resto", 32f, Hex("3d2608"), 0f, true);
        var menuButton = Button(bar, "Menu", howFace, cinzel, "≡", 48f, Hex("f7f3e8"), 120f, false);

        var menu = Menu(canvasGo.transform, panel, howFace, cinzel, inter, out var menuTitle, out var speedLabel, out var logTitle, out var logBody, out var speed1, out var speed2, out var speed3, out var speed5, out var close, out var backdrop);

        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.MoveGameObjectToScene(events, scene);

        var screen = canvasGo.AddComponent<BattleScreen>();
        var so = new SerializedObject(screen);
        so.FindProperty("plaque").objectReferenceValue = plaque;
        so.FindProperty("stage").objectReferenceValue = stage;
        so.FindProperty("playerLane").objectReferenceValue = playerLane;
        so.FindProperty("rivalLane").objectReferenceValue = rivalLane;
        so.FindProperty("pauseLabel").objectReferenceValue = pause.label;
        so.FindProperty("pauseButton").objectReferenceValue = pause.button;
        so.FindProperty("resolveButton").objectReferenceValue = resolve.button;
        so.FindProperty("menu").objectReferenceValue = menu;
        so.FindProperty("menuTitle").objectReferenceValue = menuTitle;
        so.FindProperty("speedLabel").objectReferenceValue = speedLabel;
        so.FindProperty("logTitle").objectReferenceValue = logTitle;
        so.FindProperty("logBody").objectReferenceValue = logBody;
        so.FindProperty("speed1").objectReferenceValue = speed1;
        so.FindProperty("speed2").objectReferenceValue = speed2;
        so.FindProperty("speed3").objectReferenceValue = speed3;
        so.FindProperty("speed5").objectReferenceValue = speed5;
        so.FindProperty("cardPrefab").objectReferenceValue = cardPrefab;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(pause.button.onClick, screen.OnPause);
        UnityEventTools.AddPersistentListener(resolve.button.onClick, screen.OnResolve);
        UnityEventTools.AddPersistentListener(menuButton.button.onClick, screen.OnMenu);
        UnityEventTools.AddPersistentListener(close.onClick, screen.OnCloseMenu);
        UnityEventTools.AddPersistentListener(backdrop.onClick, screen.OnCloseMenu);
        UnityEventTools.AddIntPersistentListener(speed1.onClick, screen.OnSpeed, 1);
        UnityEventTools.AddIntPersistentListener(speed2.onClick, screen.OnSpeed, 2);
        UnityEventTools.AddIntPersistentListener(speed3.onClick, screen.OnSpeed, 3);
        UnityEventTools.AddIntPersistentListener(speed5.onClick, screen.OnSpeed, 5);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorSceneManager.CloseScene(scene, true);
        AddBuildScene(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Battle scene saved.");
    }

    static RectTransform Lane(RectTransform stage, string name, Color color, bool left)
    {
        var lane = Ui(name, stage);
        lane.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
        lane.anchorMax = new Vector2(left ? 0.5f : 1f, 1f);
        lane.offsetMin = new Vector2(left ? 0f : 50f, 0f);
        lane.offsetMax = new Vector2(left ? -50f : 0f, 0f);
        var image = lane.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        var element = lane.gameObject.AddComponent<LayoutElement>();
        element.ignoreLayout = true;
        return lane;
    }

    static GameObject Menu(Transform parent, Sprite panel, Sprite buttonSprite, TMP_FontAsset cinzel, TMP_FontAsset inter, out TMP_Text title, out TMP_Text speed, out TMP_Text logTitle, out TMP_Text logBody, out Button speed1, out Button speed2, out Button speed3, out Button speed5, out Button close, out Button backdrop)
    {
        var root = Ui("BattleMenu", parent);
        Stretch(root);
        root.gameObject.SetActive(false);
        var dim = Ui("MenuBackdrop", root);
        Stretch(dim);
        var dimImage = dim.gameObject.AddComponent<Image>();
        dimImage.color = new Color(0.02f, 0.04f, 0.09f, 0.72f);
        backdrop = dim.gameObject.AddComponent<Button>();
        backdrop.targetGraphic = dimImage;

        var dialog = Ui("Dialog", root);
        dialog.anchorMin = new Vector2(0.08f, 0.12f);
        dialog.anchorMax = new Vector2(0.92f, 0.88f);
        dialog.offsetMin = Vector2.zero;
        dialog.offsetMax = Vector2.zero;
        var dialogImage = dialog.gameObject.AddComponent<Image>();
        dialogImage.sprite = panel;
        dialogImage.type = panel != null ? Image.Type.Sliced : Image.Type.Simple;
        dialogImage.color = panel != null ? Color.white : Hex("1a2547");
        var layout = dialog.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(28, 28, 24, 24);
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        title = Label(dialog, "Title", cinzel, "Menú de batalla", 40f, Hex("f5c451"), 72f);
        title.alignment = TextAlignmentOptions.Center;
        speed = Label(dialog, "Speed", inter, "Velocidad", 28f, Hex("eaf0ff"), 40f);
        speed.alignment = TextAlignmentOptions.Left;
        var row = Ui("Speeds", dialog);
        var rowLe = row.gameObject.AddComponent<LayoutElement>();
        rowLe.preferredHeight = 96f;
        var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 12f;
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;
        rowLayout.childForceExpandHeight = true;
        speed1 = Button(row, "Speed1", buttonSprite, cinzel, "×1", 32f, Hex("f7f3e8"), 0f, true).button;
        speed2 = Button(row, "Speed2", buttonSprite, cinzel, "×2", 32f, Hex("f7f3e8"), 0f, true).button;
        speed3 = Button(row, "Speed3", buttonSprite, cinzel, "×3", 32f, Hex("f7f3e8"), 0f, true).button;
        speed5 = Button(row, "Speed5", buttonSprite, cinzel, "×5", 32f, Hex("f7f3e8"), 0f, true).button;

        logTitle = Label(dialog, "LogTitle", inter, "Registro", 28f, Hex("eaf0ff"), 40f);
        logTitle.alignment = TextAlignmentOptions.Left;
        var scrollRoot = Ui("LogScroll", dialog);
        var scrollLe = scrollRoot.gameObject.AddComponent<LayoutElement>();
        scrollLe.flexibleHeight = 1f;
        scrollLe.minHeight = 240f;
        var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var viewport = Ui("Viewport", scrollRoot);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        scroll.viewport = viewport;
        var content = Ui("Body", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = new Vector2(0f, 400f);
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        logBody = content.gameObject.AddComponent<TextMeshProUGUI>();
        logBody.font = inter;
        logBody.fontSize = 26f;
        logBody.color = Hex("eaf0ff");
        logBody.alignment = TextAlignmentOptions.TopLeft;
        logBody.textWrappingMode = TextWrappingModes.Normal;
        logBody.raycastTarget = false;
        scroll.content = content;

        close = Button(dialog, "Close", buttonSprite, cinzel, "×", 42f, Hex("f7f3e8"), 88f, true).button;
        return root.gameObject;
    }

    struct Made
    {
        public Button button;
        public TMP_Text label;
    }

    static Made Button(Transform parent, string name, Sprite sprite, TMP_FontAsset font, string text, float size, Color color, float width, bool flexible)
    {
        var rect = Ui(name, parent);
        var element = rect.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = 110f;
        element.minHeight = 110f;
        element.flexibleHeight = 0f;
        if (flexible) element.flexibleWidth = 1f;
        else element.preferredWidth = width;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        if (sprite == null) image.color = new Color(1f, 1f, 1f, 0.15f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.35f);
        button.colors = colors;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        var label = Label(rect, "Label", font, text, size, color, 0f);
        Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return new Made { button = button, label = label };
    }

    static TMP_Text Label(RectTransform parent, string name, TMP_FontAsset font, string text, float size, Color color, float height)
    {
        var rect = Ui(name, parent);
        if (height > 0f)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
        }
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    static RectTransform Ui(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void DisableTaa(Camera camera)
    {
        var behaviours = camera.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] == null) continue;
            if (behaviours[i].GetType().Name != "UniversalAdditionalCameraData") continue;
            var data = new SerializedObject(behaviours[i]);
            var mode = data.FindProperty("m_Antialiasing");
            if (mode != null) mode.intValue = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void AddBuildScene(string path)
    {
        var scenes = EditorBuildSettings.scenes;
        for (int i = 0; i < scenes.Length; i++)
        {
            if (scenes[i].path == path) return;
        }
        var next = new EditorBuildSettingsScene[scenes.Length + 1];
        for (int i = 0; i < scenes.Length; i++) next[i] = scenes[i];
        next[scenes.Length] = new EditorBuildSettingsScene(path, true);
        EditorBuildSettings.scenes = next;
    }

    static Color Hex(string hex)
    {
        Color color;
        ColorUtility.TryParseHtmlString("#" + hex, out color);
        return color;
    }
}
