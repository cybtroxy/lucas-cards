using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sound switch and volume slider. On Select it sits with the guide. On Battle it is the first bar button.
/// </summary>
public sealed class AudioSettingsFab : MonoBehaviour
{
    GameAudio audio;
    bool english;
    bool open;
    GameObject panel;
    TMP_Text soundValue;
    TMP_Text volumeValue;
    Slider slider;
    Button gear;

    public static void Show(bool battleBar, bool useEnglish)
    {
        var existing = FindAnyObjectByType<AudioSettingsFab>();
        if (existing != null)
        {
            existing.english = useEnglish;
            existing.Refresh();
            return;
        }
        var go = new GameObject("AudioSettings");
        var fab = go.AddComponent<AudioSettingsFab>();
        fab.english = useEnglish;
        fab.Build(battleBar);
    }

    void Build(bool battleBar)
    {
        audio = GameAudio.Find();
        var canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        var cinzel = FindFont("Cinzel");
        var inter = FindFont("Inter");
        if (inter == null) inter = cinzel;

        var host = GameObject.Find(battleBar ? "Pause" : "Guide");
        if (battleBar && host != null)
        {
            gear = MakeButton(host.transform.parent, "Audio", "♪", cinzel, 42f);
            gear.transform.SetAsFirstSibling();
            var element = gear.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = 120f;
            element.minWidth = 120f;
            element.preferredHeight = 110f;
            element.minHeight = 110f;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;
        }
        else
        {
            var footer = host != null ? host.transform.parent as RectTransform : (RectTransform)canvas.transform;
            var footerElement = footer.GetComponent<LayoutElement>();
            if (footerElement != null && footerElement.preferredHeight > 0f && footerElement.preferredHeight < 480f)
                footerElement.preferredHeight = 480f;
            gear = MakeButton(footer, "Audio", "♪", cinzel, 40f);
            var element = gear.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 96f;
            element.minHeight = 96f;
            element.flexibleWidth = 1f;
            element.flexibleHeight = 0f;
        }
        CopyFace(host, gear);
        gear.onClick.AddListener(TogglePanel);

        var safe = canvas.transform.Find("SafeArea");
        var root = safe != null ? safe : canvas.transform;
        var backdrop = MakeImage(root, "AudioBackdrop", new Color(0.02f, 0.04f, 0.09f, 0.55f));
        Stretch(backdrop.rectTransform);
        IgnoreLayout(backdrop.gameObject);
        var backdropButton = backdrop.gameObject.AddComponent<Button>();
        backdropButton.targetGraphic = backdrop;
        backdropButton.onClick.AddListener(Close);
        backdrop.gameObject.SetActive(false);

        panel = new GameObject("AudioPanel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        panel.transform.SetParent(root, false);
        var panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        float width = 720f;
        var rootRect = root as RectTransform;
        if (rootRect != null && rootRect.rect.width > 240f && rootRect.rect.width - 48f < width)
            width = rootRect.rect.width - 48f;
        panelRect.sizeDelta = new Vector2(width, 420f);
        panelRect.anchoredPosition = new Vector2(0f, 24f);
        IgnoreLayout(panel);
        panel.GetComponent<Image>().color = new Color(0.1f, 0.15f, 0.28f, 0.98f);
        var layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(36, 36, 28, 28);
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var title = MakeText(panel.transform, "Title", inter, english ? "Audio" : "Audio", 36f, new Color(0.961f, 0.769f, 0.318f, 1f), 56f);
        var soundRow = Row(panel.transform, "Sound");
        MakeText(soundRow, "Label", inter, english ? "Sound" : "Sonido", 30f, new Color(0.918f, 0.941f, 1f, 1f), 64f);
        var soundButton = MakeButton(soundRow, "Value", "No", cinzel, 28f);
        soundValue = soundButton.GetComponentInChildren<TMP_Text>();
        var soundElement = soundButton.gameObject.AddComponent<LayoutElement>();
        soundElement.preferredWidth = 180f;
        soundElement.preferredHeight = 72f;
        soundElement.flexibleWidth = 0f;
        soundElement.flexibleHeight = 0f;
        soundButton.onClick.AddListener(ToggleSound);

        volumeValue = MakeText(panel.transform, "Volume", inter, VolumeLabel(), 28f, new Color(0.918f, 0.941f, 1f, 1f), 48f);
        var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider), typeof(Image));
        sliderGo.transform.SetParent(panel.transform, false);
        var sliderElement = sliderGo.AddComponent<LayoutElement>();
        sliderElement.preferredHeight = 48f;
        sliderElement.flexibleHeight = 0f;
        var sliderImage = sliderGo.GetComponent<Image>();
        sliderImage.color = new Color(0.07f, 0.1f, 0.18f, 1f);
        slider = sliderGo.GetComponent<Slider>();
        var fillArea = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillArea.transform.SetParent(sliderGo.transform, false);
        Stretch((RectTransform)fillArea.transform);
        var fill = fillArea.GetComponent<Image>();
        fill.color = new Color(0.961f, 0.769f, 0.318f, 1f);
        fill.raycastTarget = false;
        slider.fillRect = (RectTransform)fillArea.transform;
        slider.targetGraphic = sliderImage;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = audio.Master;
        slider.onValueChanged.AddListener(OnVolume);

        var close = MakeButton(panel.transform, "Close", english ? "Close" : "Cerrar", cinzel, 28f);
        var closeElement = close.gameObject.AddComponent<LayoutElement>();
        closeElement.preferredHeight = 80f;
        closeElement.flexibleHeight = 0f;
        close.onClick.AddListener(Close);
        title.raycastTarget = false;
        panel.SetActive(false);
        backdrop.transform.SetAsLastSibling();
        panel.transform.SetAsLastSibling();
        StoreBackdrop(backdrop.gameObject);
        Refresh();
    }

    GameObject backdropObject;

    void StoreBackdrop(GameObject value)
    {
        backdropObject = value;
    }

    void TogglePanel()
    {
        open = !open;
        if (panel != null) panel.SetActive(open);
        if (backdropObject != null) backdropObject.SetActive(open);
        if (open) Refresh();
    }

    void Close()
    {
        open = false;
        if (panel != null) panel.SetActive(false);
        if (backdropObject != null) backdropObject.SetActive(false);
    }

    void ToggleSound()
    {
        if (audio == null) audio = GameAudio.Find();
        audio.SetSoundOn(!audio.SoundOn);
        Refresh();
    }

    void OnVolume(float value)
    {
        if (audio == null) audio = GameAudio.Find();
        audio.SetMaster(value);
        if (volumeValue != null) volumeValue.text = VolumeLabel();
    }

    void Refresh()
    {
        if (audio == null) audio = GameAudio.Find();
        if (soundValue != null)
        {
            if (english) soundValue.text = audio.SoundOn ? "On" : "Off";
            else soundValue.text = audio.SoundOn ? "Sí" : "No";
        }
        if (slider != null && Mathf.Abs(slider.value - audio.Master) > 0.001f)
            slider.SetValueWithoutNotify(audio.Master);
        if (volumeValue != null) volumeValue.text = VolumeLabel();
    }

    string VolumeLabel()
    {
        int percent = Mathf.RoundToInt((audio != null ? audio.Master : GameAssets.MasterVolume) * 100f);
        return (english ? "Volume" : "Volumen") + " (" + percent + "%)";
    }

    static Transform Row(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var element = go.GetComponent<LayoutElement>();
        element.preferredHeight = 80f;
        element.flexibleHeight = 0f;
        var row = go.GetComponent<HorizontalLayoutGroup>();
        row.spacing = 16f;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = true;
        row.childForceExpandHeight = false;
        return go.transform;
    }

    static Button MakeButton(Transform parent, string name, string text, TMP_FontAsset font, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = new Color(0.16f, 0.2f, 0.34f, 1f);
        var button = go.GetComponent<Button>();
        button.targetGraphic = image;
        var label = MakeText(go.transform, "Label", font, text, size, new Color(0.969f, 0.953f, 0.91f, 1f), 0f);
        Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return button;
    }

    static TMP_Text MakeText(Transform parent, string name, TMP_FontAsset font, string text, float size, Color color, float height)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        if (height > 0f)
        {
            var element = go.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.flexibleHeight = 0f;
        }
        var label = go.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    static Image MakeImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    static void CopyFace(GameObject source, Button button)
    {
        if (source == null || button == null) return;
        var from = source.GetComponent<Image>();
        var to = button.GetComponent<Image>();
        if (from == null || to == null || from.sprite == null) return;
        to.sprite = from.sprite;
        to.type = from.type;
        to.color = Color.white;
    }

    static TMP_FontAsset FindFont(string token)
    {
        var labels = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].font != null && labels[i].font.name.Contains(token))
                return labels[i].font;
        }
        return labels.Length > 0 ? labels[0].font : null;
    }

    static void IgnoreLayout(GameObject go)
    {
        var element = go.GetComponent<LayoutElement>();
        if (element == null) element = go.AddComponent<LayoutElement>();
        element.ignoreLayout = true;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
