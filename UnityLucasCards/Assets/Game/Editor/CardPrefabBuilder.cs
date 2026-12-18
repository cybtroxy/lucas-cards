using System.Collections.Generic;
using System.IO;
using LucasCards;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the landscape card prefab. Menu item: Lucas Cards / Build Card Prefab.
/// </summary>
public static class CardPrefabBuilder
{
    const string PrefabPath = "Assets/Game/Prefabs/Card.prefab";
    const string CatalogPath = "Assets/Game/Data/CardArtCatalog.asset";
    const string MaterialPath = "Assets/Game/Art/UI/CardGrayscale.mat";
    const string UiDir = "Assets/Game/Art/Cards/ui";

    [MenuItem("Lucas Cards/Build Card Prefab")]
    public static void Build()
    {
        ImportSprites();
        EnsureFolder("Assets/Game", "Data");
        EnsureFolder("Assets/Game", "Prefabs");
        var catalog = WriteCatalog();
        var grayscale = WriteMaterial();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/Inter SDF.asset");
        var root = BuildHierarchy(catalog, grayscale, font);
        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath) ?? "Assets/Game/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static CardView LoadPrefab()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        return prefab != null ? prefab.GetComponent<CardView>() : null;
    }

    static void ImportSprites()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Game/Art/Cards" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileName(path);
                bool repeat = file.Contains("bar_bg") || file.Contains("bar_green") || file.Contains("bar_yellow") || file.Contains("bar_red");
                MarkSprite(path, repeat);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
    }

    static void MarkSprite(string path, bool repeat)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        var wantedWrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        if (importer.textureType == TextureImporterType.Sprite
            && importer.spriteImportMode == SpriteImportMode.Single
            && importer.mipmapEnabled == false
            && importer.alphaIsTransparency
            && importer.wrapMode == wantedWrap
            && settings.spriteMeshType == SpriteMeshType.FullRect)
        {
            return;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = wantedWrap;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    static CardArtCatalog WriteCatalog()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<CardArtCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<CardArtCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }
        catalog.borders = new[]
        {
            SpriteAt("Assets/Game/Art/Cards/border/border-1.png"),
            SpriteAt("Assets/Game/Art/Cards/border/border-2.png"),
            SpriteAt("Assets/Game/Art/Cards/border/border-3.png"),
            SpriteAt("Assets/Game/Art/Cards/border/border-4.png"),
            SpriteAt("Assets/Game/Art/Cards/border/border-5.png"),
        };
        catalog.lupa = SpriteAt(UiDir + "/lupa.png");
        catalog.star = SpriteAt(UiDir + "/star.png");
        catalog.hpIcon = SpriteAt(UiDir + "/hp_bar_icon.png");
        catalog.hpBackground = SpriteAt(UiDir + "/hp_bar_bg.png");
        catalog.hpCap = SpriteAt(UiDir + "/hp_bar_cap.png");
        catalog.hpGreen = SpriteAt(UiDir + "/hp_bar_green.png");
        catalog.hpYellow = SpriteAt(UiDir + "/hp_bar_yellow.png");
        catalog.hpRed = SpriteAt(UiDir + "/hp_bar_red.png");
        catalog.atkIcon = SpriteAt(UiDir + "/atk_bar.png");
        catalog.atkBackground = SpriteAt(UiDir + "/atk_bar_bg.png");
        catalog.atkCap = SpriteAt(UiDir + "/atk_bar_cap.png");

        var ids = new List<string>();
        var sprites = new List<Sprite>();
        foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Game/Art/Cards/sm" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = Path.GetFileName(path);
            if (!file.StartsWith("sm_")) continue;
            ids.Add(file.Substring(3));
            sprites.Add(SpriteAt(path));
        }
        catalog.artIds = ids.ToArray();
        catalog.art = sprites.ToArray();
        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    static Material WriteMaterial()
    {
        var shader = Shader.Find("LucasCards/UIGrayscale");
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        else
        {
            material.shader = shader;
        }
        material.color = Color.white;
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject BuildHierarchy(CardArtCatalog catalog, Material grayscale, TMP_FontAsset font)
    {
        var root = New("Card", null);
        root.sizeDelta = new Vector2(480f, 360f);
        var fitter = root.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
        fitter.aspectRatio = 4f / 3f;
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        var button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.None;

        var backing = Stretch(New("Backing", root), 0.039f, 0.054f);
        var backingImage = backing.gameObject.AddComponent<Image>();
        backingImage.color = Hex("0b1124");
        backingImage.raycastTarget = false;

        var art = Img(Stretch(New("Art", root), 0.039f, 0.054f), catalog.ArtFor("c1_01-aria.png"));
        var border = Img(Stretch(New("Border", root), 0f, 0f), catalog.BorderFor(1));

        var roster = Box(New("Roster", root), 0.039f, 0.06f, 0.961f, 0.24f);
        var rosterImage = roster.gameObject.AddComponent<Image>();
        rosterImage.color = new Color(0f, 0f, 0f, 0.78f);
        rosterImage.raycastTarget = false;
        var rosterAtkIcon = Img(Box(New("AtkIcon", roster), 0.02f, 0.12f, 0.16f, 0.88f), catalog.atkIcon);
        rosterAtkIcon.preserveAspect = true;
        var rosterAtk = Label(roster, "Atk", font, "22", 28, Color.white, TextAlignmentOptions.MidlineLeft);
        Box(rosterAtk.rectTransform, 0.18f, 0f, 0.46f, 1f);
        var rosterHpIcon = Img(Box(New("HpIcon", roster), 0.52f, 0.12f, 0.66f, 0.88f), catalog.hpIcon);
        rosterHpIcon.preserveAspect = true;
        var rosterHp = Label(roster, "Hp", font, "40", 28, Color.white, TextAlignmentOptions.MidlineLeft);
        Box(rosterHp.rectTransform, 0.68f, 0f, 0.98f, 1f);

        var duel = New("Duel", root);
        Stretch(duel, 0f, 0f);
        duel.gameObject.SetActive(false);
        var atkBar = Box(New("AtkBar", duel), 0.02f, 0.74f, 0.56f, 0.98f);
        Img(Box(New("Icon", atkBar), 0f, 0f, 0.34f, 1f), catalog.atkIcon);
        var atkMid = Box(New("Mid", atkBar), 0.34f, 0f, 0.84f, 1f);
        var atkBg = Img(Stretch(New("Bg", atkMid), 0f, 0f), catalog.atkBackground);
        atkBg.type = Image.Type.Tiled;
        var atkValue = Label(atkMid, "Value", font, "22", 32, Color.white, TextAlignmentOptions.Center);
        Stretch(atkValue.rectTransform, 0f, 0f);
        Img(Box(New("Cap", atkBar), 0.84f, 0f, 1f, 1f), catalog.atkCap);

        var hpBar = Box(New("HpBar", duel), 0.02f, 0.02f, 0.98f, 0.26f);
        Img(Box(New("Icon", hpBar), 0f, 0f, 0.18f, 1f), catalog.hpIcon);
        var hpMid = Box(New("Mid", hpBar), 0.18f, 0f, 0.96f, 1f);
        var hpBg = Img(Stretch(New("Bg", hpMid), 0f, 0f), catalog.hpBackground);
        hpBg.type = Image.Type.Tiled;
        var hpFillRect = Stretch(New("Fill", hpMid), 0f, 0f);
        var hpFill = Img(hpFillRect, catalog.hpGreen);
        Img(Box(New("Cap", hpBar), 0.96f, 0f, 1f, 1f), catalog.hpCap);
        var hpValue = Label(hpBar, "Value", font, "40 / 40", 28, Color.white, TextAlignmentOptions.Center);
        Box(hpValue.rectTransform, 0.18f, 0f, 1f, 1f);

        var stars = new Image[3];
        var starRow = Box(New("Stars", root), 0.42f, 0.78f, 0.80f, 0.96f);
        for (int i = 0; i < 3; i++)
        {
            float x0 = i / 3f;
            var star = Img(Box(New("Star" + (i + 1), starRow), x0 + 0.04f, 0.08f, x0 + 0.30f, 0.92f), catalog.star);
            star.preserveAspect = true;
            star.enabled = false;
            stars[i] = star;
        }

        var lupaRect = Box(New("Lupa", root), 0.82f, 0.78f, 0.97f, 0.97f);
        var lupaImage = Img(lupaRect, catalog.lupa, true);
        lupaImage.preserveAspect = true;
        var lupaButton = lupaRect.gameObject.AddComponent<Button>();
        lupaButton.targetGraphic = lupaImage;
        lupaButton.transition = Selectable.Transition.None;

        var popup = Label(root, "Popup", font, "-5", 64, Color.white, TextAlignmentOptions.Center);
        Box(popup.rectTransform, 0.15f, 0.38f, 0.85f, 0.72f);
        popup.enableAutoSizing = true;
        popup.fontSizeMin = 18f;
        popup.fontSizeMax = 72f;
        popup.outlineWidth = 0.25f;
        popup.outlineColor = new Color32(0, 0, 0, 255);
        popup.gameObject.SetActive(false);

        var popover = Box(New("Popover", root), 0.04f, -0.42f, 0.96f, -0.04f);
        var popoverImage = popover.gameObject.AddComponent<Image>();
        popoverImage.color = Hex("1a2547");
        popoverImage.raycastTarget = true;
        var popoverBody = Label(popover, "Body", font, "ATQ   22\nPV   40", 24, Hex("e2e8f0"), TextAlignmentOptions.Left);
        Stretch(popoverBody.rectTransform, 0f, 0f);
        popoverBody.margin = new Vector4(16f, 8f, 16f, 8f);
        popoverBody.enableAutoSizing = true;
        popoverBody.fontSizeMin = 12f;
        popoverBody.fontSizeMax = 28f;
        popover.gameObject.SetActive(false);

        var view = root.gameObject.AddComponent<CardView>();
        var so = new SerializedObject(view);
        so.FindProperty("catalog").objectReferenceValue = catalog;
        so.FindProperty("art").objectReferenceValue = art;
        so.FindProperty("border").objectReferenceValue = border;
        so.FindProperty("starRow").objectReferenceValue = starRow;
        var starProp = so.FindProperty("stars");
        starProp.arraySize = 3;
        for (int i = 0; i < 3; i++) starProp.GetArrayElementAtIndex(i).objectReferenceValue = stars[i];
        so.FindProperty("magnifier").objectReferenceValue = lupaRect.gameObject;
        so.FindProperty("rosterBar").objectReferenceValue = roster.gameObject;
        so.FindProperty("rosterAtk").objectReferenceValue = rosterAtk;
        so.FindProperty("rosterHp").objectReferenceValue = rosterHp;
        so.FindProperty("duelBars").objectReferenceValue = duel.gameObject;
        so.FindProperty("atkValue").objectReferenceValue = atkValue;
        so.FindProperty("hpFill").objectReferenceValue = hpFill;
        so.FindProperty("hpValue").objectReferenceValue = hpValue;
        so.FindProperty("popup").objectReferenceValue = popup;
        so.FindProperty("popover").objectReferenceValue = popover.gameObject;
        so.FindProperty("popoverBody").objectReferenceValue = popoverBody;
        so.FindProperty("grayscale").objectReferenceValue = grayscale;
        so.FindProperty("button").objectReferenceValue = button;
        so.FindProperty("lupaButton").objectReferenceValue = lupaButton;
        so.ApplyModifiedPropertiesWithoutUndo();

        var aria = FirstCard("c1_01");
        if (aria != null) view.Bind(aria, 1, CardView.Face.Roster);
        return root.gameObject;
    }

    static CardDefinition FirstCard(string id)
    {
        var text = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Resources/Cards/cards.json");
        if (text == null) return null;
        var cards = CardCatalog.Parse(text.text);
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].Id == id) return cards[i];
        }
        return null;
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static Sprite SpriteAt(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static RectTransform New(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static RectTransform Box(RectTransform rect, float x0, float y0, float x1, float y1)
    {
        rect.anchorMin = new Vector2(x0, y0);
        rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        return rect;
    }

    static RectTransform Stretch(RectTransform rect, float side, float vertical)
    {
        return Box(rect, side, vertical, 1f - side, 1f - vertical);
    }

    static Image Img(RectTransform rect, Sprite sprite, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = raycast;
        return image;
    }

    static TMP_Text Label(RectTransform parent, string name, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align)
    {
        var rect = New(name, parent);
        var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    static Color Hex(string html)
    {
        Color color;
        ColorUtility.TryParseHtmlString("#" + html, out color);
        return color;
    }
}
