using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Builds the portrait result scene. Menu item: Lucas Cards / Build Result Scene.
/// </summary>
public static class ResultSceneBuilder
{
    const string ScenePath = "Assets/Game/Scenes/Result.unity";

    [MenuItem("Lucas Cards/Build Result Scene")]
    public static void Build()
    {
        var cinzel = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Cinzel SDF.asset");
        var inter = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Inter SDF.asset");
        var background = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Bg/bg_battle01.jpg");
        var playFace = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/play-face.png");
        var howFace = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/how-face.png");
        var panel = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/modal-panel.png");
        if (cinzel == null || inter == null)
        {
            Debug.LogError("Result scene needs the Cinzel and Inter font assets.");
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
        veil.color = new Color(0.043f, 0.071f, 0.149f, 0.88f);
        veil.raycastTarget = false;

        var safe = Ui("SafeArea", canvasGo.transform);
        Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();
        var column = safe.gameObject.AddComponent<VerticalLayoutGroup>();
        column.padding = new RectOffset(48, 48, 36, 28);
        column.spacing = 18f;
        column.childAlignment = TextAnchor.UpperCenter;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;

        var scrollRoot = Ui("Scroll", safe);
        var scrollLe = scrollRoot.gameObject.AddComponent<LayoutElement>();
        scrollLe.flexibleHeight = 1f;
        scrollLe.minHeight = 400f;
        var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 36f;
        var viewport = Ui("Viewport", scrollRoot);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        scroll.viewport = viewport;

        var content = Ui("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = new Vector2(0f, 0f);
        var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(12, 12, 12, 12);
        contentLayout.spacing = 18f;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        var contentFit = content.gameObject.AddComponent<ContentSizeFitter>();
        contentFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = content;

        var emoji = Label(content, "Emoji", cinzel, "🏆", 120f, Color.white, 160f);
        var title = Label(content, "Title", cinzel, "¡Ganaste la partida!", 52f, Hex("f5c451"), 150f);
        var seriesFill = SeriesBar(content, cinzel);
        var toggle = TextButton(content, "Details", inter, "Detalle de combate");
        var details = Details(content, inter, howFace, cinzel, out var subtitle, out var seriesNote, out var matchLabel, out var matchValue, out var gloryGain, out var gloryTotal, out var alive, out var dealt, out var taken, out var logButtonLabel, out var logButton);
        details.SetActive(false);

        var actions = Ui("Actions", safe);
        var actionsLe = actions.gameObject.AddComponent<LayoutElement>();
        actionsLe.preferredHeight = 250f;
        actionsLe.minHeight = 250f;
        actionsLe.flexibleHeight = 0f;
        var actionsLayout = actions.gameObject.AddComponent<VerticalLayoutGroup>();
        actionsLayout.spacing = 16f;
        actionsLayout.childAlignment = TextAnchor.MiddleCenter;
        actionsLayout.childControlWidth = true;
        actionsLayout.childControlHeight = true;
        actionsLayout.childForceExpandWidth = true;
        actionsLayout.childForceExpandHeight = false;
        var primary = Button(actions, "Primary", playFace, cinzel, "Siguiente partida", 36f, Hex("3d2608"), true);
        var menu = Button(actions, "Menu", howFace, cinzel, "Volver al menú", 32f, Hex("f7f3e8"), true);

        var logModal = LogDialog(canvasGo.transform, panel, howFace, cinzel, inter, out var logTitle, out var logBody, out var logClose, out var logBackdrop);

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var host = new GameObject("Result");
        EditorSceneManager.MoveGameObjectToScene(host, scene);
        var screen = host.AddComponent<ResultScreen>();
        var so = new SerializedObject(screen);
        so.FindProperty("emoji").objectReferenceValue = emoji;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("subtitle").objectReferenceValue = subtitle;
        so.FindProperty("seriesNote").objectReferenceValue = seriesNote;
        so.FindProperty("seriesFill").objectReferenceValue = seriesFill;
        so.FindProperty("chevron").objectReferenceValue = toggle.chevron;
        so.FindProperty("detailLabel").objectReferenceValue = toggle.label;
        so.FindProperty("details").objectReferenceValue = details;
        so.FindProperty("matchLabel").objectReferenceValue = matchLabel;
        so.FindProperty("matchValue").objectReferenceValue = matchValue;
        so.FindProperty("gloryGain").objectReferenceValue = gloryGain;
        so.FindProperty("gloryTotal").objectReferenceValue = gloryTotal;
        so.FindProperty("alive").objectReferenceValue = alive;
        so.FindProperty("dealt").objectReferenceValue = dealt;
        so.FindProperty("taken").objectReferenceValue = taken;
        so.FindProperty("logButtonLabel").objectReferenceValue = logButtonLabel;
        so.FindProperty("primaryLabel").objectReferenceValue = primary.label;
        so.FindProperty("logModal").objectReferenceValue = logModal;
        so.FindProperty("logTitle").objectReferenceValue = logTitle;
        so.FindProperty("logBody").objectReferenceValue = logBody;
        so.FindProperty("scroll").objectReferenceValue = scroll;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(toggle.button.onClick, screen.OnDetails);
        UnityEventTools.AddPersistentListener(logButton.onClick, screen.OnLog);
        UnityEventTools.AddPersistentListener(logClose.onClick, screen.OnCloseLog);
        UnityEventTools.AddPersistentListener(logBackdrop.onClick, screen.OnCloseLog);
        UnityEventTools.AddPersistentListener(primary.button.onClick, screen.OnPrimary);
        UnityEventTools.AddPersistentListener(menu.button.onClick, screen.OnMenu);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorSceneManager.CloseScene(scene, true);
        AddBuildScene(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Result scene saved.");
    }

    static Image SeriesBar(RectTransform parent, TMP_FontAsset font)
    {
        var series = Ui("Series", parent);
        var seriesLe = series.gameObject.AddComponent<LayoutElement>();
        seriesLe.preferredHeight = 110f;
        seriesLe.minHeight = 110f;
        var seriesBg = series.gameObject.AddComponent<Image>();
        seriesBg.color = new Color(0.059f, 0.09f, 0.165f, 0.94f);
        seriesBg.raycastTarget = false;
        var row = series.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(28, 28, 28, 28);
        row.spacing = 18f;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        Label(series, "Zero", font, "0", 36f, Hex("eaf0ff"), 64f);
        var bar = Ui("Bar", series);
        var barLe = bar.gameObject.AddComponent<LayoutElement>();
        barLe.flexibleWidth = 1f;
        barLe.preferredHeight = 22f;
        barLe.flexibleHeight = 0f;
        var barBg = bar.gameObject.AddComponent<Image>();
        barBg.color = new Color(0.118f, 0.161f, 0.231f, 0.95f);
        barBg.raycastTarget = false;
        var fill = Ui("Fill", bar).gameObject.AddComponent<Image>();
        var fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0.1f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fill.color = Hex("22c55e");
        fill.type = Image.Type.Simple;
        fill.raycastTarget = false;
        Label(series, "Ten", font, "10", 36f, Hex("eaf0ff"), 72f);
        return fill;
    }

    static GameObject Details(RectTransform parent, TMP_FontAsset inter, Sprite buttonSprite, TMP_FontAsset cinzel, out TMP_Text subtitle, out TMP_Text seriesNote, out TMP_Text matchLabel, out TMP_Text matchValue, out TMP_Text gloryGain, out TMP_Text gloryTotal, out TMP_Text alive, out TMP_Text dealt, out TMP_Text taken, out TMP_Text logButtonLabel, out Button logButton)
    {
        var root = Ui("Details", parent);
        var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fit = root.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        subtitle = Body(root, "Subtitle", inter, "Tus cartas dominaron la ronda.", 30f, Hex("eaf0ff"));
        seriesNote = Body(root, "SeriesNote", inter, "Serie: 1/10 victorias.", 28f, Hex("f5c451"));

        var stats = Ui("Stats", root);
        var statsImage = stats.gameObject.AddComponent<Image>();
        statsImage.color = new Color(0.07f, 0.1f, 0.18f, 0.94f);
        statsImage.raycastTarget = false;
        var statsLayout = stats.gameObject.AddComponent<VerticalLayoutGroup>();
        statsLayout.padding = new RectOffset(24, 24, 16, 16);
        statsLayout.spacing = 8f;
        statsLayout.childControlWidth = true;
        statsLayout.childControlHeight = true;
        statsLayout.childForceExpandWidth = true;
        statsLayout.childForceExpandHeight = false;
        var statsFit = stats.gameObject.AddComponent<ContentSizeFitter>();
        statsFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        matchLabel = Stat(stats, "Match", inter, "Partida (esta)", "Ganada", out matchValue);
        Stat(stats, "GloryGain", inter, "Gloria + (tú)", "+6", out gloryGain);
        Stat(stats, "GloryTotal", inter, "Gloria total", "6", out gloryTotal);
        Stat(stats, "Alive", inter, "Cartas vivas", "1 / 1", out alive);
        Stat(stats, "Dealt", inter, "Daño hecho", "0", out dealt);
        Stat(stats, "Taken", inter, "Daño recibido", "0", out taken);

        var made = Button(root, "Log", buttonSprite, cinzel, "Ver registro del combate", 28f, Hex("f7f3e8"), true);
        logButton = made.button;
        logButtonLabel = made.label;
        return root.gameObject;
    }

    static TMP_Text Stat(RectTransform parent, string name, TMP_FontAsset font, string label, string value, out TMP_Text valueText)
    {
        var row = Ui(name, parent);
        var le = row.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 48f;
        le.minHeight = 48f;
        le.flexibleHeight = 0f;
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var left = Label(row, "Label", font, label, 26f, Hex("eaf0ff"), 48f);
        left.alignment = TextAlignmentOptions.MidlineLeft;
        var leftLe = left.GetComponent<LayoutElement>();
        leftLe.flexibleWidth = 1f;
        leftLe.flexibleHeight = 0f;
        valueText = Label(row, "Value", font, value, 26f, Hex("f5c451"), 48f);
        valueText.alignment = TextAlignmentOptions.MidlineRight;
        var valueLe = valueText.GetComponent<LayoutElement>();
        valueLe.preferredWidth = 280f;
        valueLe.flexibleHeight = 0f;
        return left;
    }

    static GameObject LogDialog(Transform parent, Sprite panel, Sprite buttonSprite, TMP_FontAsset cinzel, TMP_FontAsset inter, out TMP_Text title, out TMP_Text body, out Button close, out Button backdrop)
    {
        var root = Ui("LogModal", parent);
        Stretch(root);
        root.gameObject.SetActive(false);
        var dim = Ui("LogBackdrop", root);
        Stretch(dim);
        var dimImage = dim.gameObject.AddComponent<Image>();
        dimImage.color = new Color(0.02f, 0.04f, 0.09f, 0.72f);
        backdrop = dim.gameObject.AddComponent<Button>();
        backdrop.targetGraphic = dimImage;

        var dialog = Ui("Dialog", root);
        dialog.anchorMin = new Vector2(0.06f, 0.12f);
        dialog.anchorMax = new Vector2(0.94f, 0.88f);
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

        var header = Ui("Header", dialog);
        var headerLe = header.gameObject.AddComponent<LayoutElement>();
        headerLe.preferredHeight = 80f;
        headerLe.flexibleHeight = 0f;
        var headerRow = header.gameObject.AddComponent<HorizontalLayoutGroup>();
        headerRow.spacing = 12f;
        headerRow.childAlignment = TextAnchor.MiddleCenter;
        headerRow.childControlWidth = true;
        headerRow.childControlHeight = true;
        headerRow.childForceExpandWidth = false;
        headerRow.childForceExpandHeight = false;
        title = Label(header, "Title", cinzel, "Registro del combate", 36f, Hex("f5c451"), 72f);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        var titleLe = title.GetComponent<LayoutElement>();
        titleLe.flexibleWidth = 1f;
        titleLe.flexibleHeight = 0f;
        close = Button(header, "Close", buttonSprite, cinzel, "×", 40f, Hex("f7f3e8"), false).button;

        var scrollRoot = Ui("LogScroll", dialog);
        var scrollLe = scrollRoot.gameObject.AddComponent<LayoutElement>();
        scrollLe.flexibleHeight = 1f;
        scrollLe.minHeight = 400f;
        var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var viewport = Ui("Viewport", scrollRoot);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        scroll.viewport = viewport;
        var logContent = Ui("Body", viewport);
        logContent.anchorMin = new Vector2(0f, 1f);
        logContent.anchorMax = new Vector2(1f, 1f);
        logContent.pivot = new Vector2(0.5f, 1f);
        logContent.sizeDelta = new Vector2(0f, 400f);
        var fitter = logContent.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        body = logContent.gameObject.AddComponent<TextMeshProUGUI>();
        body.font = inter;
        body.fontSize = 28f;
        body.color = Hex("eaf0ff");
        body.alignment = TextAlignmentOptions.TopLeft;
        body.textWrappingMode = TextWrappingModes.Normal;
        body.raycastTarget = false;
        scroll.content = logContent;
        return root.gameObject;
    }

    struct TextToggle
    {
        public Button button;
        public TMP_Text chevron;
        public TMP_Text label;
    }

    static TextToggle TextButton(RectTransform parent, string name, TMP_FontAsset font, string text)
    {
        var rect = Ui(name, parent);
        var element = rect.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = 72f;
        element.minHeight = 72f;
        element.flexibleHeight = 0f;
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 12f;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        var chevron = Label(rect, "Chevron", font, "▶", 28f, Hex("f5c451"), 72f);
        var chevronLe = chevron.GetComponent<LayoutElement>();
        chevronLe.preferredWidth = 36f;
        var label = Label(rect, "Label", font, text, 30f, Hex("f5c451"), 72f);
        label.fontStyle = FontStyles.Underline;
        var labelLe = label.GetComponent<LayoutElement>();
        labelLe.preferredWidth = 460f;
        return new TextToggle { button = button, chevron = chevron, label = label };
    }

    struct Made
    {
        public Button button;
        public TMP_Text label;
    }

    static Made Button(Transform parent, string name, Sprite sprite, TMP_FontAsset font, string text, float size, Color color, bool flexible)
    {
        var rect = Ui(name, parent);
        var element = rect.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = 110f;
        element.minHeight = 110f;
        element.flexibleHeight = 0f;
        if (flexible) element.flexibleWidth = 1f;
        else element.preferredWidth = 110f;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        if (sprite == null) image.color = new Color(1f, 1f, 1f, 0.15f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        var label = Label(rect, "Label", font, text, size, color, 0f);
        Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return new Made { button = button, label = label };
    }

    static TMP_Text Body(RectTransform parent, string name, TMP_FontAsset font, string text, float size, Color color)
    {
        var label = Label(parent, name, font, text, size, color, 0f);
        label.alignment = TextAlignmentOptions.Center;
        var fit = label.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var element = label.gameObject.AddComponent<LayoutElement>();
        element.minHeight = 48f;
        element.flexibleHeight = 0f;
        return label;
    }

    static TMP_Text Label(RectTransform parent, string name, TMP_FontAsset font, string text, float size, Color color, float height)
    {
        var rect = Ui(name, parent);
        if (height > 0f)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            element.flexibleHeight = 0f;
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
