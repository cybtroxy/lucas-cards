using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine.TextCore.LowLevel;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Builds the portrait title scene. Menu item: Lucas Cards / Build Menu Scene.
/// </summary>
public static class MenuSceneBuilder
{
    const string ArtDir = "Assets/Game/Art/UI";
    const string ScenePath = "Assets/Game/Scenes/Menu.unity";

    [MenuItem("Lucas Cards/Build Menu Scene")]
    public static void Build()
    {
        EnsureTmp();
        var cinzel = FontAsset("Assets/Game/Fonts/Cinzel.ttf", "Assets/Game/Fonts/Cinzel SDF.asset", 90);
        var inter = FontAsset("Assets/Game/Fonts/Inter.ttf", "Assets/Game/Fonts/Inter SDF.asset", 48);
        var background = SpriteAt("Assets/Game/Art/Menu/menu-bg.jpg");
        var logoSprite = SpriteAt("Assets/Game/Art/Menu/menu-logo.png");
        var playFace = Pill("play-face.png", 400, 188, Hex("ffe9a0"), Hex("f6c453"), Hex("e2a12c"), false, default);
        var playLip = Pill("play-lip.png", 400, 188, Hex("a56b12"), Hex("a56b12"), Hex("8a5a10"), false, default);
        var howFace = Pill("how-face.png", 400, 144, new Color(0.02f, 0.04f, 0.09f, 0.82f), new Color(0.02f, 0.04f, 0.09f, 0.82f), new Color(0.02f, 0.04f, 0.09f, 0.82f), true, Hex("e8c67a"));
        var langTrack = Pill("lang-track.png", 280, 112, new Color(0.02f, 0.04f, 0.09f, 0.88f), new Color(0.02f, 0.04f, 0.09f, 0.88f), new Color(0.02f, 0.04f, 0.09f, 0.88f), true, Hex("e8c67a"));
        var langOn = Pill("lang-on.png", 160, 96, Hex("ffe9a0"), Hex("f0c14b"), Hex("e2a12c"), false, default);
        var langOff = Pill("lang-off.png", 160, 96, new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f), false, default);
        var panel = RoundRect("modal-panel.png", 128, 128, 28, Hex("1a2547"), Hex("131c38"), Hex("3a4a78"));
        var gotIt = RoundRect("modal-button.png", 128, 96, 24, Hex("ffd76a"), Hex("e8a72b"), Hex("b6791a"));

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Camera.main;
        if (cam != null)
        {
            cam.backgroundColor = Hex("0b1226");
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.orthographic = true;
        }

        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0f;
        scaler.referencePixelsPerUnit = 100f;

        var bgHost = NewUi("Background", canvasGo.transform);
        Stretch(bgHost);
        var cover = bgHost.gameObject.AddComponent<MenuBackgroundCover>();
        var bgImageGo = NewUi("Image", bgHost);
        var bgImage = bgImageGo.gameObject.AddComponent<Image>();
        bgImage.sprite = background;
        bgImage.raycastTarget = false;
        bgImage.preserveAspect = false;
        var coverSo = new SerializedObject(cover);
        coverSo.FindProperty("image").objectReferenceValue = bgImage;
        coverSo.ApplyModifiedPropertiesWithoutUndo();

        var safe = NewUi("SafeArea", canvasGo.transform);
        Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        var stage = NewUi("Stage", safe);
        Stretch(stage);
        var stageLayout = stage.gameObject.AddComponent<VerticalLayoutGroup>();
        stageLayout.padding = new RectOffset(72, 72, 72, 72);
        stageLayout.spacing = 18;
        stageLayout.childAlignment = TextAnchor.UpperCenter;
        stageLayout.childControlWidth = true;
        stageLayout.childControlHeight = true;
        stageLayout.childForceExpandWidth = false;
        stageLayout.childForceExpandHeight = false;

        Logo(stage, logoSprite);
        var tagline = Label(stage, "Tagline", inter, "Elige tu mazo. Enfrenta al rival.", 46, Hex("f4f7ff"), FontStyles.Normal);
        tagline.alignment = TextAlignmentOptions.Center;
        tagline.textWrappingMode = TextWrappingModes.Normal;
        var tagLe = tagline.gameObject.AddComponent<LayoutElement>();
        tagLe.preferredHeight = 90;
        tagLe.flexibleWidth = 1;
        var shadow = tagline.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
        shadow.effectDistance = new Vector2(0f, -4f);

        var spacer = NewUi("Spacer", stage);
        var spacerLe = spacer.gameObject.AddComponent<LayoutElement>();
        spacerLe.flexibleHeight = 1;
        spacerLe.flexibleWidth = 1;
        spacerLe.minHeight = 24;

        var dock = NewUi("Dock", stage);
        var dockLe = dock.gameObject.AddComponent<LayoutElement>();
        dockLe.flexibleWidth = 1;
        dockLe.preferredHeight = 520;
        var dockLayout = dock.gameObject.AddComponent<VerticalLayoutGroup>();
        dockLayout.spacing = 36;
        dockLayout.childAlignment = TextAnchor.UpperCenter;
        dockLayout.childControlWidth = true;
        dockLayout.childControlHeight = true;
        dockLayout.childForceExpandWidth = false;
        dockLayout.childForceExpandHeight = false;
        dockLayout.padding = new RectOffset(0, 0, 24, 0);

        var play = PlayButton(dock, playFace, playLip, cinzel);
        var how = TextButton(dock, "How", howFace, cinzel, "¿Cómo se juega?", 48, Hex("f7f3e8"), 144, 760);
        var howShadow = how.label.gameObject.AddComponent<Shadow>();
        howShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        howShadow.effectDistance = new Vector2(0f, -2f);
        var lang = LangSwitch(dock, langTrack, langOn, langOff, cinzel);

        var modal = Modal(canvasGo.transform, panel, gotIt, cinzel, inter);

        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var menuGo = new GameObject("Menu");
        var menu = menuGo.AddComponent<MenuScreen>();
        var so = new SerializedObject(menu);
        so.FindProperty("tagline").objectReferenceValue = tagline;
        so.FindProperty("playLabel").objectReferenceValue = play.label;
        so.FindProperty("howLabel").objectReferenceValue = how.label;
        so.FindProperty("spanishLabel").objectReferenceValue = lang.spanish;
        so.FindProperty("englishLabel").objectReferenceValue = lang.english;
        so.FindProperty("howTitle").objectReferenceValue = modal.title;
        so.FindProperty("howBody").objectReferenceValue = modal.body;
        so.FindProperty("understoodLabel").objectReferenceValue = modal.understood;
        so.FindProperty("howModal").objectReferenceValue = modal.root;
        so.FindProperty("spanishFace").objectReferenceValue = lang.spanishFace;
        so.FindProperty("englishFace").objectReferenceValue = lang.englishFace;
        so.FindProperty("langActiveSprite").objectReferenceValue = langOn;
        so.FindProperty("langIdleSprite").objectReferenceValue = langOff;
        so.ApplyModifiedPropertiesWithoutUndo();

        play.button.onClick.AddListener(menu.OnPlay);
        how.button.onClick.AddListener(menu.OpenHow);
        lang.spanishButton.onClick.AddListener(menu.SetSpanish);
        lang.englishButton.onClick.AddListener(menu.SetEnglish);
        modal.close.onClick.AddListener(menu.CloseHow);
        modal.backdrop.onClick.AddListener(menu.CloseHow);
        menu.Apply();

        Canvas.ForceUpdateCanvases();
        cover.Fit();

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;

        Directory.CreateDirectory("Assets/Game/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Menu scene saved at " + ScenePath);
    }

    static void EnsureTmp()
    {
        if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            return;
        var package = Directory.GetDirectories("Library/PackageCache", "com.unity.ugui@*")[0];
        var unityPackage = Path.Combine(package, "Package Resources", "TMP Essential Resources.unitypackage");
        AssetDatabase.ImportPackage(unityPackage, false);
    }

    static TMP_FontAsset FontAsset(string fontPath, string assetPath, int sampleSize)
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null)
            return existing;

        var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (font == null)
            throw new FileNotFoundException("Font not imported: " + fontPath);

        var asset = TMP_FontAsset.CreateFontAsset(font, sampleSize, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        asset.name = Path.GetFileNameWithoutExtension(assetPath);
        AssetDatabase.CreateAsset(asset, assetPath);
        if (asset.atlasTextures != null)
        {
            foreach (var tex in asset.atlasTextures)
            {
                if (tex != null)
                    AssetDatabase.AddObjectToAsset(tex, asset);
            }
        }

        if (asset.material != null)
            AssetDatabase.AddObjectToAsset(asset.material, asset);

        asset.TryAddCharacters(
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzÁÉÍÓÚÜÑáéíóúüñ¿¡0123456789.,;:×+%/-— ",
            out _);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static Sprite SpriteAt(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 4096;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite Pill(string file, int width, int height, Color top, Color mid, Color bottom, bool ring, Color ringColor)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var radius = height * 0.5f;
        for (var y = 0; y < height; y++)
        {
            var t = y / (float)(height - 1);
            var color = t < 0.46f ? Color.Lerp(bottom, mid, t / 0.46f) : Color.Lerp(mid, top, (t - 0.46f) / 0.54f);
            for (var x = 0; x < width; x++)
            {
                if (!Inside(x + 0.5f, y + 0.5f, width, height, radius))
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                if (ring && Inside(x + 0.5f, y + 0.5f, width, height, radius - 8f))
                    tex.SetPixel(x, y, color);
                else
                    tex.SetPixel(x, y, ring ? ringColor : color);
            }
        }

        tex.Apply();
        return SaveSprite(tex, file, Mathf.RoundToInt(radius));
    }

    static Sprite RoundRect(string file, int width, int height, int radius, Color top, Color bottom, Color border)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (var y = 0; y < height; y++)
        {
            var color = Color.Lerp(bottom, top, y / (float)(height - 1));
            for (var x = 0; x < width; x++)
            {
                if (!Inside(x + 0.5f, y + 0.5f, width, height, radius))
                    tex.SetPixel(x, y, Color.clear);
                else if (!Inside(x + 0.5f, y + 0.5f, width, height, radius - 2f))
                    tex.SetPixel(x, y, border);
                else
                    tex.SetPixel(x, y, color);
            }
        }

        tex.Apply();
        return SaveSprite(tex, file, radius);
    }

    static Sprite SaveSprite(Texture2D tex, string file, int border)
    {
        Directory.CreateDirectory(ArtDir);
        var path = ArtDir + "/" + file;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteExtrude = 1;
        importer.SetTextureSettings(settings);
        importer.spriteBorder = new Vector4(border, border, border, border);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static bool Inside(float x, float y, float width, float height, float radius)
    {
        var r = Mathf.Max(1f, radius);
        var cx = Mathf.Clamp(x, r, width - r);
        var cy = Mathf.Clamp(y, r, height - r);
        var dx = x - cx;
        var dy = y - cy;
        return dx * dx + dy * dy <= r * r + 0.25f;
    }

    static RectTransform NewUi(string name, Transform parent)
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

    static Image Logo(RectTransform parent, Sprite sprite)
    {
        var rect = NewUi("Logo", parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        var aspect = sprite.rect.width / sprite.rect.height;
        var le = rect.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 860;
        le.preferredHeight = 860f / aspect;
        le.flexibleWidth = 0;
        var shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0f, -18f);
        return image;
    }

    static TMP_Text Label(RectTransform parent, string name, TMP_FontAsset font, string text, float size, Color color, FontStyles style)
    {
        var rect = NewUi(name, parent);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.fontStyle = style;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        return label;
    }

    struct LabeledButton
    {
        public Button button;
        public TMP_Text label;
    }

    static LabeledButton PlayButton(RectTransform parent, Sprite face, Sprite lip, TMP_FontAsset font)
    {
        var root = NewUi("Play", parent);
        var le = root.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 210;
        le.minHeight = 210;
        le.flexibleWidth = 1;

        var lipRect = NewUi("Lip", root);
        lipRect.anchorMin = new Vector2(0f, 0f);
        lipRect.anchorMax = new Vector2(1f, 0f);
        lipRect.pivot = new Vector2(0.5f, 0f);
        lipRect.sizeDelta = new Vector2(0f, 188f);
        lipRect.anchoredPosition = Vector2.zero;
        var lipImage = lipRect.gameObject.AddComponent<Image>();
        lipImage.sprite = lip;
        lipImage.type = Image.Type.Sliced;
        lipImage.raycastTarget = false;

        var made = FaceButton(root, "Face", face, font, "JUGAR", 78, Hex("3d2608"));
        var faceRect = made.button.GetComponent<RectTransform>();
        faceRect.anchorMin = new Vector2(0f, 1f);
        faceRect.anchorMax = new Vector2(1f, 1f);
        faceRect.pivot = new Vector2(0.5f, 1f);
        faceRect.sizeDelta = new Vector2(0f, 188f);
        faceRect.anchoredPosition = Vector2.zero;
        return made;
    }

    static LabeledButton TextButton(RectTransform parent, string name, Sprite sprite, TMP_FontAsset font, string text, float fontSize, Color color, float height, float width)
    {
        var made = FaceButton(parent, name, sprite, font, text, fontSize, color);
        var le = made.button.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
        le.preferredWidth = width;
        le.flexibleWidth = 0;
        return made;
    }

    static LabeledButton FaceButton(Transform parent, string name, Sprite sprite, TMP_FontAsset font, string text, float fontSize, Color color)
    {
        var rect = NewUi(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.98f, 0.92f, 1f);
        colors.pressedColor = new Color(0.82f, 0.72f, 0.5f, 1f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.05f;
        button.colors = colors;

        var label = Label(rect, "Label", font, text, fontSize, color, FontStyles.Bold);
        Stretch(label.rectTransform);
        label.margin = new Vector4(16, 4, 16, 8);
        return new LabeledButton { button = button, label = label };
    }

    struct LangUi
    {
        public Button spanishButton;
        public Button englishButton;
        public TMP_Text spanish;
        public TMP_Text english;
        public Image spanishFace;
        public Image englishFace;
    }

    static LangUi LangSwitch(RectTransform parent, Sprite track, Sprite on, Sprite off, TMP_FontAsset font)
    {
        var root = NewUi("Language", parent);
        var le = root.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 280;
        le.preferredHeight = 112;
        le.minHeight = 112;
        le.flexibleWidth = 0;
        var trackImage = root.gameObject.AddComponent<Image>();
        trackImage.sprite = track;
        trackImage.type = Image.Type.Sliced;
        trackImage.raycastTarget = false;
        var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.spacing = 6;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        var es = FaceButton(root, "ES", on, font, "ES", 36, Hex("3d2608"));
        var en = FaceButton(root, "EN", off, font, "EN", 36, Hex("f7f3e8"));
        return new LangUi
        {
            spanishButton = es.button,
            englishButton = en.button,
            spanish = es.label,
            english = en.label,
            spanishFace = es.button.GetComponent<Image>(),
            englishFace = en.button.GetComponent<Image>(),
        };
    }

    struct ModalUi
    {
        public GameObject root;
        public Button backdrop;
        public Button close;
        public TMP_Text title;
        public TMP_Text body;
        public TMP_Text understood;
    }

    static ModalUi Modal(Transform parent, Sprite panel, Sprite buttonSprite, TMP_FontAsset cinzel, TMP_FontAsset inter)
    {
        var root = NewUi("HowModal", parent);
        Stretch(root);
        root.gameObject.SetActive(false);

        var dim = NewUi("Backdrop", root);
        Stretch(dim);
        var dimImage = dim.gameObject.AddComponent<Image>();
        dimImage.color = new Color(0.02f, 0.03f, 0.08f, 0.72f);
        var backdrop = dim.gameObject.AddComponent<Button>();
        backdrop.targetGraphic = dimImage;

        var card = NewUi("Card", root);
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(920, 1500);
        var cardImage = card.gameObject.AddComponent<Image>();
        cardImage.sprite = panel;
        cardImage.type = Image.Type.Sliced;
        var cardLayout = card.gameObject.AddComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(48, 48, 48, 40);
        cardLayout.spacing = 24;
        cardLayout.childAlignment = TextAnchor.UpperCenter;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        var title = Label(card, "Title", cinzel, "¿Cómo se juega?", 52, Hex("f5c451"), FontStyles.Bold);
        var titleLe = title.gameObject.AddComponent<LayoutElement>();
        titleLe.preferredHeight = 80;

        var scroll = NewUi("Body", card);
        var scrollLe = scroll.gameObject.AddComponent<LayoutElement>();
        scrollLe.flexibleHeight = 1;
        scrollLe.minHeight = 400;
        var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        var viewport = NewUi("Viewport", scroll);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = NewUi("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        contentLayout.childAlignment = TextAnchor.UpperLeft;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var body = Label(content, "Text", inter, "", 34, Hex("aab4d4"), FontStyles.Normal);
        body.alignment = TextAlignmentOptions.TopLeft;
        body.textWrappingMode = TextWrappingModes.Normal;
        body.richText = true;
        var bodyRect = body.rectTransform;
        bodyRect.anchorMin = new Vector2(0f, 1f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.pivot = new Vector2(0.5f, 1f);
        bodyRect.anchoredPosition = Vector2.zero;
        bodyRect.sizeDelta = Vector2.zero;
        var bodyLe = body.gameObject.AddComponent<LayoutElement>();
        bodyLe.flexibleWidth = 1;
        scrollRect.viewport = viewport;
        scrollRect.content = content;

        var close = TextButton(card, "Understood", buttonSprite, cinzel, "¡ENTENDIDO!", 40, Hex("1a1304"), 110, 520);
        root.gameObject.SetActive(false);

        return new ModalUi
        {
            root = root.gameObject,
            backdrop = backdrop,
            close = close.button,
            title = title,
            body = body,
            understood = close.label,
        };
    }

    static Color Hex(string html)
    {
        ColorUtility.TryParseHtmlString("#" + html, out var color);
        return color;
    }
}
