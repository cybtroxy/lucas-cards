using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Builds the portrait select scene. Menu item: Lucas Cards / Build Select Scene.
/// </summary>
public static class SelectSceneBuilder
{
    const string ScenePath = "Assets/Game/Scenes/Select.unity";

    [MenuItem("Lucas Cards/Build Select Scene")]
    public static void Build()
    {
        var cinzel = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Cinzel SDF.asset");
        var inter = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Inter SDF.asset");
        if (cinzel == null || inter == null)
        {
            Debug.LogError("Select scene needs the Cinzel and Inter font assets.");
            return;
        }

        var background = ImportSprite("Assets/Game/Art/Bg/bg_battle01.jpg", false);
        var hands = ImportSprite("Assets/Game/Art/Shop/icon-hands.png", true);
        var tent = ImportSprite("Assets/Game/Art/Shop/icon-tent.png", true);
        var coin = CoinSprite();
        var playFace = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/play-face.png");
        var howFace = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/how-face.png");
        var panel = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/modal-panel.png");
        var gotIt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/modal-button.png");
        var cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameAssets.CardPrefab);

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
        veil.color = new Color(0.043f, 0.071f, 0.149f, 0.92f);
        veil.raycastTarget = false;

        var safe = Ui("SafeArea", canvasGo.transform);
        Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();
        var safeLayout = safe.gameObject.AddComponent<VerticalLayoutGroup>();
        safeLayout.childAlignment = TextAnchor.UpperCenter;
        safeLayout.childControlWidth = true;
        safeLayout.childControlHeight = true;
        safeLayout.childForceExpandWidth = true;
        safeLayout.childForceExpandHeight = false;
        safeLayout.spacing = 0;

        var series = Ui("Series", safe);
        var seriesLe = series.gameObject.AddComponent<LayoutElement>();
        seriesLe.preferredHeight = 128f;
        seriesLe.minHeight = 128f;
        var seriesBg = series.gameObject.AddComponent<Image>();
        seriesBg.color = new Color(0.059f, 0.09f, 0.165f, 0.94f);
        seriesBg.raycastTarget = false;
        var seriesRow = series.gameObject.AddComponent<HorizontalLayoutGroup>();
        seriesRow.padding = new RectOffset(36, 36, 36, 18);
        seriesRow.spacing = 18f;
        seriesRow.childAlignment = TextAnchor.MiddleCenter;
        seriesRow.childControlWidth = true;
        seriesRow.childControlHeight = true;
        seriesRow.childForceExpandWidth = false;
        seriesRow.childForceExpandHeight = false;
        Label(series, "Zero", cinzel, "0", 42f, Hex("eaf0ff"), 72f, false);
        var bar = Ui("Bar", series);
        var barLe = bar.gameObject.AddComponent<LayoutElement>();
        barLe.flexibleWidth = 1f;
        barLe.preferredHeight = 22f;
        var barBg = bar.gameObject.AddComponent<Image>();
        barBg.color = new Color(0.118f, 0.161f, 0.231f, 0.95f);
        barBg.raycastTarget = false;
        var fill = Ui("Fill", bar).gameObject.AddComponent<Image>();
        Stretch(fill.rectTransform);
        fill.color = Hex("22c55e");
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;
        fill.raycastTarget = false;
        Label(series, "Ten", cinzel, "10", 42f, Hex("eaf0ff"), 84f, false);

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
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 0f);
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(36, 36, 24, 56);
        contentLayout.spacing = 28f;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        scroll.content = content;

        var header = Ui("Header", content);
        var headerLe = header.gameObject.AddComponent<LayoutElement>();
        headerLe.preferredHeight = 150f;
        headerLe.minHeight = 150f;
        var headerRow = header.gameObject.AddComponent<HorizontalLayoutGroup>();
        headerRow.spacing = 16f;
        headerRow.childAlignment = TextAnchor.MiddleCenter;
        headerRow.childControlWidth = true;
        headerRow.childControlHeight = true;
        headerRow.childForceExpandWidth = false;
        headerRow.childForceExpandHeight = false;
        var roundPill = Pill(header, "Round", howFace, cinzel, "Ronda 1", 34f, 250f);
        var round = roundPill.Find("Text").GetComponent<TMP_Text>();
        var title = Label(header, "Title", cinzel, "Las Cartas de Lucas", 34f, Hex("f5c451"), 130f, true);
        title.alignment = TextAlignmentOptions.Center;
        var coinPill = Pill(header, "Coins", howFace, cinzel, "30", 36f, 210f);
        var coinIcon = Ui("Coin", coinPill);
        var coinLe = coinIcon.gameObject.AddComponent<LayoutElement>();
        coinLe.preferredWidth = 36f;
        coinLe.preferredHeight = 36f;
        var coinImage = coinIcon.gameObject.AddComponent<Image>();
        coinImage.sprite = coin;
        coinImage.color = Hex("f5c451");
        coinImage.raycastTarget = false;
        coinIcon.SetAsFirstSibling();

        var deck = Section(content, "Deck", hands, cinzel, inter, "Mis cartas", "Toca tu carta para eliminar", "0/3", out var deckTitle, out var deckHint, out var deckCount, out var deckGrid);
        var deckGroup = deck.gameObject.AddComponent<CanvasGroup>();
        var shop = Section(content, "Shop", tent, cinzel, inter, "Tienda", "Toca para comprar", "", out var shopTitle, out var shopHint, out var shopCount, out var shopGrid);
        if (shopCount != null) shopCount.gameObject.SetActive(false);
        var refresh = MakeButton(shop.GetChild(0), "Refresh", howFace, cinzel, "Refrescar  −5", 28f, Hex("f7f3e8"), 96f, 340f, false);
        refresh.label.margin = new Vector4(8f, 0f, 44f, 0f);
        var refreshCoin = Ui("Coin", refresh.button.transform);
        refreshCoin.anchorMin = refreshCoin.anchorMax = new Vector2(1f, 0.5f);
        refreshCoin.pivot = new Vector2(1f, 0.5f);
        refreshCoin.sizeDelta = new Vector2(32f, 32f);
        refreshCoin.anchoredPosition = new Vector2(-18f, 0f);
        var refreshCoinImage = refreshCoin.gameObject.AddComponent<Image>();
        refreshCoinImage.sprite = coin;
        refreshCoinImage.color = Hex("f5c451");
        refreshCoinImage.raycastTarget = false;
        var shopGroup = shop.gameObject.AddComponent<CanvasGroup>();

        var footer = Ui("Footer", content);
        var footerLe = footer.gameObject.AddComponent<LayoutElement>();
        footerLe.preferredHeight = 360f;
        var footerLayout = footer.gameObject.AddComponent<VerticalLayoutGroup>();
        footerLayout.spacing = 18f;
        footerLayout.childAlignment = TextAnchor.UpperCenter;
        footerLayout.childControlWidth = true;
        footerLayout.childControlHeight = true;
        footerLayout.childForceExpandWidth = true;
        footerLayout.childForceExpandHeight = false;
        var actions = Ui("Actions", footer);
        var actionsLe = actions.gameObject.AddComponent<LayoutElement>();
        actionsLe.preferredHeight = 150f;
        var actionsRow = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
        actionsRow.spacing = 18f;
        actionsRow.childAlignment = TextAnchor.MiddleCenter;
        actionsRow.childControlWidth = true;
        actionsRow.childControlHeight = true;
        actionsRow.childForceExpandWidth = true;
        actionsRow.childForceExpandHeight = true;
        var back = MakeButton(actions, "Back", howFace, cinzel, "Volver", 40f, Hex("f7f3e8"), 140f, 0f, true);
        var battle = MakeButton(actions, "Battle", playFace, cinzel, "¡A la batalla!", 40f, Hex("3d2608"), 140f, 0f, true);
        var guideButton = MakeButton(footer, "Guide", null, cinzel, "Guía: tipos", 34f, Hex("f5c451"), 90f, 0f, true);

        var guide = Guide(canvasGo.transform, panel, gotIt, cinzel, inter, out var guideTitle, out var guideIntro, out var guideSection, out var guideBody, out var guideClose, out var guideCloseButton, out var guideBackdrop);

        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.MoveGameObjectToScene(events, scene);

        var screen = canvasGo.AddComponent<SelectScreen>();
        var so = new SerializedObject(screen);
        so.FindProperty("seriesFill").objectReferenceValue = fill;
        so.FindProperty("roundLabel").objectReferenceValue = round;
        so.FindProperty("coinLabel").objectReferenceValue = coinPill.Find("Text").GetComponent<TMP_Text>();
        so.FindProperty("deckTitle").objectReferenceValue = deckTitle;
        so.FindProperty("deckHint").objectReferenceValue = deckHint;
        so.FindProperty("deckCount").objectReferenceValue = deckCount;
        so.FindProperty("shopTitle").objectReferenceValue = shopTitle;
        so.FindProperty("shopHint").objectReferenceValue = shopHint;
        so.FindProperty("refreshLabel").objectReferenceValue = refresh.label;
        so.FindProperty("refreshButton").objectReferenceValue = refresh.button;
        so.FindProperty("battleButton").objectReferenceValue = battle.button;
        so.FindProperty("backLabel").objectReferenceValue = back.label;
        so.FindProperty("battleLabel").objectReferenceValue = battle.label;
        so.FindProperty("guideLabel").objectReferenceValue = guideButton.label;
        so.FindProperty("deckGrid").objectReferenceValue = deckGrid;
        so.FindProperty("shopGrid").objectReferenceValue = shopGrid;
        so.FindProperty("content").objectReferenceValue = content;
        so.FindProperty("deckGroup").objectReferenceValue = deckGroup;
        so.FindProperty("shopGroup").objectReferenceValue = shopGroup;
        so.FindProperty("guide").objectReferenceValue = guide;
        so.FindProperty("guideTitle").objectReferenceValue = guideTitle;
        so.FindProperty("guideIntro").objectReferenceValue = guideIntro;
        so.FindProperty("guideSection").objectReferenceValue = guideSection;
        so.FindProperty("guideBody").objectReferenceValue = guideBody;
        so.FindProperty("guideClose").objectReferenceValue = guideClose;
        so.FindProperty("cardPrefab").objectReferenceValue = cardPrefab;
        so.FindProperty("titleFont").objectReferenceValue = cinzel;
        so.FindProperty("bodyFont").objectReferenceValue = inter;
        so.FindProperty("scroll").objectReferenceValue = scroll;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(refresh.button.onClick, screen.OnRefresh);
        UnityEventTools.AddPersistentListener(back.button.onClick, screen.OnBack);
        UnityEventTools.AddPersistentListener(battle.button.onClick, screen.OnBattle);
        UnityEventTools.AddPersistentListener(guideButton.button.onClick, screen.OnGuide);
        UnityEventTools.AddPersistentListener(guideCloseButton.onClick, screen.OnCloseGuide);
        UnityEventTools.AddPersistentListener(guideBackdrop.onClick, screen.OnCloseGuide);
        UnityEventTools.AddPersistentListener(scroll.onValueChanged, screen.OnScroll);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorSceneManager.CloseScene(scene, true);
        AddBuildScene(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Select scene saved.");
    }

    static RectTransform Section(RectTransform parent, string name, Sprite icon, TMP_FontAsset cinzel, TMP_FontAsset inter, string title, string hint, string count, out TMP_Text titleLabel, out TMP_Text hintLabel, out TMP_Text countLabel, out RectTransform grid)
    {
        var section = Ui(name, parent);
        var sectionBg = section.gameObject.AddComponent<Image>();
        sectionBg.color = new Color(0.05f, 0.08f, 0.15f, 0.92f);
        sectionBg.raycastTarget = false;
        var layout = section.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var head = Ui("Head", section);
        var headLe = head.gameObject.AddComponent<LayoutElement>();
        headLe.preferredHeight = 150f;
        headLe.minHeight = 150f;
        var row = head.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 16f;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        var iconRect = Ui("Icon", head);
        var iconLe = iconRect.gameObject.AddComponent<LayoutElement>();
        iconLe.preferredWidth = 84f;
        iconLe.preferredHeight = 84f;
        var iconImage = iconRect.gameObject.AddComponent<Image>();
        iconImage.sprite = icon;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        var titles = Ui("Titles", head);
        var titlesLe = titles.gameObject.AddComponent<LayoutElement>();
        titlesLe.flexibleWidth = 1f;
        titlesLe.preferredHeight = 140f;
        var titlesLayout = titles.gameObject.AddComponent<VerticalLayoutGroup>();
        titlesLayout.childAlignment = TextAnchor.MiddleLeft;
        titlesLayout.childControlWidth = true;
        titlesLayout.childControlHeight = true;
        titlesLayout.childForceExpandWidth = true;
        titlesLayout.childForceExpandHeight = false;
        titlesLayout.spacing = 4f;
        titleLabel = Label(titles, "Title", cinzel, title, 40f, Hex("eaf0ff"), 56f, true);
        titleLabel.alignment = TextAlignmentOptions.Left;
        hintLabel = Label(titles, "Hint", inter, hint, 28f, new Color(0.78f, 0.84f, 0.95f, 0.9f), 72f, true);
        hintLabel.alignment = TextAlignmentOptions.Left;
        countLabel = Label(head, "Count", cinzel, count, 36f, Hex("f5c451"), 120f, false);
        countLabel.alignment = TextAlignmentOptions.MidlineRight;
        grid = Ui("Grid", section);
        var gridLe = grid.gameObject.AddComponent<LayoutElement>();
        gridLe.preferredHeight = 520f;
        gridLe.minHeight = 200f;
        var cells = grid.gameObject.AddComponent<GridLayoutGroup>();
        cells.cellSize = new Vector2(300f, 225f);
        cells.spacing = new Vector2(16f, 16f);
        cells.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        cells.constraintCount = 3;
        cells.childAlignment = TextAnchor.UpperCenter;
        return section;
    }

    static GameObject Guide(Transform parent, Sprite panel, Sprite buttonSprite, TMP_FontAsset cinzel, TMP_FontAsset inter, out TMP_Text title, out TMP_Text intro, out TMP_Text section, out TMP_Text body, out TMP_Text closeLabel, out Button close, out Button backdrop)
    {
        var root = Ui("Guide", parent);
        Stretch(root);
        root.gameObject.SetActive(false);
        var dim = Ui("GuideBackdrop", root);
        Stretch(dim);
        var dimImage = dim.gameObject.AddComponent<Image>();
        dimImage.color = new Color(0.02f, 0.04f, 0.09f, 0.72f);
        backdrop = dim.gameObject.AddComponent<Button>();
        backdrop.targetGraphic = dimImage;

        var dialog = Ui("Dialog", root);
        dialog.anchorMin = new Vector2(0.05f, 0.06f);
        dialog.anchorMax = new Vector2(0.95f, 0.94f);
        dialog.offsetMin = Vector2.zero;
        dialog.offsetMax = Vector2.zero;
        var dialogImage = dialog.gameObject.AddComponent<Image>();
        dialogImage.sprite = panel;
        dialogImage.type = panel != null ? Image.Type.Sliced : Image.Type.Simple;
        dialogImage.color = panel != null ? Color.white : Hex("1a2547");
        var dialogLayout = dialog.gameObject.AddComponent<VerticalLayoutGroup>();
        dialogLayout.padding = new RectOffset(36, 36, 28, 28);
        dialogLayout.spacing = 12f;
        dialogLayout.childAlignment = TextAnchor.UpperCenter;
        dialogLayout.childControlWidth = true;
        dialogLayout.childControlHeight = true;
        dialogLayout.childForceExpandWidth = true;
        dialogLayout.childForceExpandHeight = false;
        title = Label(dialog, "Title", cinzel, "Guía de cartas", 48f, Hex("f5c451"), 80f, true);
        title.alignment = TextAlignmentOptions.Center;
        intro = Label(dialog, "Intro", inter, "Consulta cómo actúan los tipos elementales en combate.", 30f, Hex("eaf0ff"), 110f, true);
        intro.alignment = TextAlignmentOptions.Center;
        section = Label(dialog, "Section", cinzel, "Tipos elementales (combate)", 32f, Hex("f5c451"), 64f, true);
        section.alignment = TextAlignmentOptions.Left;

        var scrollRoot = Ui("GuideScroll", dialog);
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
        var content = Ui("Body", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = new Vector2(0f, 800f);
        var bodyFitter = content.gameObject.AddComponent<ContentSizeFitter>();
        bodyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        body = content.gameObject.AddComponent<TextMeshProUGUI>();
        body.font = inter;
        body.fontSize = 30f;
        body.color = Hex("eaf0ff");
        body.alignment = TextAlignmentOptions.TopLeft;
        body.textWrappingMode = TextWrappingModes.Normal;
        body.raycastTarget = false;
        scroll.content = content;

        var made = MakeButton(dialog, "Close", buttonSprite, cinzel, "Cerrar", 40f, Hex("3d2608"), 120f, 0f, true);
        close = made.button;
        closeLabel = made.label;
        return root.gameObject;
    }

    static RectTransform Pill(RectTransform parent, string name, Sprite sprite, TMP_FontAsset font, string text, float size, float width)
    {
        var rect = Ui(name, parent);
        var element = rect.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = width;
        element.preferredHeight = 96f;
        element.minHeight = 96f;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = Color.white;
        var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(18, 18, 8, 8);
        row.spacing = 10f;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        var label = Label(rect, "Text", font, text, size, Hex("eaf0ff"), 72f, true);
        label.alignment = TextAlignmentOptions.Center;
        return rect;
    }

    struct MadeButton
    {
        public Button button;
        public TMP_Text label;
    }

    static MadeButton MakeButton(Transform parent, string name, Sprite sprite, TMP_FontAsset font, string text, float size, Color color, float height, float width, bool flexible)
    {
        var rect = Ui(name, parent);
        var element = rect.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;
        if (flexible) element.flexibleWidth = 1f;
        else element.preferredWidth = width;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        if (sprite == null) image.color = new Color(1f, 1f, 1f, 0f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.35f);
        button.colors = colors;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        var label = Label(rect, "Label", font, text, size, color, height, true);
        Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return new MadeButton { button = button, label = label };
    }

    static TMP_Text Label(RectTransform parent, string name, TMP_FontAsset font, string text, float size, Color color, float height, bool flexibleWidth)
    {
        var rect = Ui(name, parent);
        if (height > 0f || flexibleWidth)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            if (height > 0f) element.preferredHeight = height;
            if (flexibleWidth) element.flexibleWidth = 1f;
        }
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        label.overflowMode = TextOverflowModes.Overflow;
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

    static Sprite ImportSprite(string path, bool alpha)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        bool dirty = importer.textureType != TextureImporterType.Sprite
            || importer.spriteImportMode != SpriteImportMode.Single
            || importer.mipmapEnabled
            || importer.alphaIsTransparency != alpha;
        if (dirty)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = alpha;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite CoinSprite()
    {
        const string path = "Assets/Game/Art/UI/coin-dot.png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        var pixels = new Color32[64 * 64];
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dx = x - 31.5f;
                float dy = y - 31.5f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                byte a = distance <= 28f ? (byte)255 : distance <= 31f ? (byte)((31f - distance) * 85f) : (byte)0;
                pixels[y * 64 + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        return ImportSprite(path, true);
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
