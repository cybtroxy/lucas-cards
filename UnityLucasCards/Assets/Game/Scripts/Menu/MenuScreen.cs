using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Title screen: background, logo, Play, How to play, and ES/EN.
/// Play starts a new series and opens Select.
/// </summary>
public class MenuScreen : MonoBehaviour
{
    public enum Lang
    {
        Es,
        En,
    }

    const string PrefKey = "lucasCardLang";

    [SerializeField] Lang lang = Lang.Es;
    [SerializeField] TMP_Text tagline;
    [SerializeField] TMP_Text playLabel;
    [SerializeField] TMP_Text howLabel;
    [SerializeField] TMP_Text spanishLabel;
    [SerializeField] TMP_Text englishLabel;
    [SerializeField] TMP_Text howTitle;
    [SerializeField] TMP_Text howBody;
    [SerializeField] TMP_Text understoodLabel;
    [SerializeField] GameObject howModal;
    [SerializeField] Image spanishFace;
    [SerializeField] Image englishFace;
    [SerializeField] Sprite langActiveSprite;
    [SerializeField] Sprite langIdleSprite;
    [SerializeField] Color langActiveColor = new Color(0.239f, 0.149f, 0.031f, 1f);
    [SerializeField] Color langIdleColor = new Color(0.969f, 0.953f, 0.910f, 1f);

    void Awake()
    {
        var saved = PlayerPrefs.GetString(PrefKey, lang == Lang.En ? "en" : "es");
        lang = saved == "en" ? Lang.En : Lang.Es;
        if (howModal != null)
            howModal.SetActive(false);
        WireSceneButtons();
        FitHowBody();
        Apply();
    }

    IEnumerator Start()
    {
        if (!Application.isPlaying) yield break;
        yield return null;
        GameFlow.Find().TryResume();
    }

    void WireSceneButtons()
    {
        var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            switch (ButtonRole(button))
            {
                case "Play": Listen(button, OnPlay); break;
                case "How": Listen(button, OpenHow); break;
                case "ES": Listen(button, SetSpanish); break;
                case "EN": Listen(button, SetEnglish); break;
                case "Backdrop": Listen(button, CloseHow); break;
                case "Understood": Listen(button, CloseHow); break;
            }
        }
    }

    static string ButtonRole(Button button)
    {
        var name = button.gameObject.name;
        if (name == "Face" && button.transform.parent != null)
            return button.transform.parent.name;
        return name;
    }

    static void Listen(Button button, UnityEngine.Events.UnityAction action)
    {
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    public void SetSpanish()
    {
        SetLang(Lang.Es);
    }

    public void SetEnglish()
    {
        SetLang(Lang.En);
    }

    public void OpenHow()
    {
        if (howModal != null)
            howModal.SetActive(true);
        FitHowBody();
    }

    public void CloseHow()
    {
        if (howModal != null)
            howModal.SetActive(false);
    }

    public void OnPlay()
    {
        GameAudio.Find().NotifyGesture();
        GameFlow.Find().OpenSelect();
    }

    public void Apply()
    {
        var en = lang == Lang.En;
        Set(tagline, en ? "Choose your deck. Face your rival." : "Elige tu mazo. Enfrenta al rival.");
        Set(playLabel, en ? "PLAY" : "JUGAR");
        Set(howLabel, en ? "How to play?" : "¿Cómo se juega?");
        Set(spanishLabel, "ES");
        Set(englishLabel, "EN");
        Set(howTitle, en ? "How to play?" : "¿Cómo se juega?");
        Set(understoodLabel, en ? "GOT IT" : "¡ENTENDIDO!");
        Set(howBody, en ? HowEn : HowEs);
        PaintLang(spanishFace, spanishLabel, !en);
        PaintLang(englishFace, englishLabel, en);
    }

    void SetLang(Lang value)
    {
        lang = value;
        PlayerPrefs.SetString(PrefKey, lang == Lang.En ? "en" : "es");
        Apply();
    }

    void FitHowBody()
    {
        if (howBody == null) return;
        var text = howBody.rectTransform;
        text.anchorMin = new Vector2(0f, 1f);
        text.anchorMax = new Vector2(1f, 1f);
        text.pivot = new Vector2(0.5f, 1f);
        text.anchoredPosition = Vector2.zero;
        text.sizeDelta = new Vector2(0f, 0f);
        var ownFit = text.GetComponent<ContentSizeFitter>();
        if (ownFit != null)
            ownFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        var content = text.parent as RectTransform;
        if (content == null) return;
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, content.sizeDelta.y);
        var layout = content.GetComponent<VerticalLayoutGroup>();
        if (layout == null) layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 0f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }

    static void Set(TMP_Text label, string value)
    {
        if (label != null)
            label.text = value;
    }

    void PaintLang(Image face, TMP_Text label, bool active)
    {
        if (face != null)
        {
            face.sprite = active ? langActiveSprite : langIdleSprite;
            face.color = Color.white;
        }

        if (label != null)
            label.color = active ? langActiveColor : langIdleColor;
    }

    const string HowEs =
        "<b>Serie.</b> Ganas con <b>10 victorias</b>. Si pierdes o empatas, <b>repites esa misma partida</b>: el rival conserva las mismas cartas, en el mismo orden. Tú puedes cambiar las tuyas. La barra de arriba cuenta solo victorias, de 0 a 10.\n\n" +
        "<b>Mazo.</b> Empiezas con <b>3 huecos</b>. Cada 2 victorias ganas un hueco, hasta <b>6</b>. Puedes luchar con al menos 1 carta. Toca una oferta de la tienda para tomarla (no cuesta monedas). Toca una carta tuya para quitarla y recuperar algunas monedas. Arrastra para cambiar el orden: arriba pelea primero.\n\n" +
        "<b>Estrellas.</b> La misma carta en un hueco se apila hasta 4. 2 copias: 1 estrella, +30 % de vida. 3 copias: 2 estrellas, +50 % de vida y de ataque. 4 copias: 3 estrellas, +70 % de vida y de ataque.\n\n" +
        "<b>Monedas.</b> Sirven para <b>refrescar la tienda</b> (5). Al cerrar la partida recibes monedas para la siguiente. Quien pierde recibe un poco más, para poder cambiar el mazo.\n\n" +
        "<b>Tipos.</b> Fuego gana a Naturaleza, Naturaleza a Agua, Agua a Fuego. Luz gana a Físico, Físico a Rayo, Rayo a Luz. Ventaja: el golpe hace ×1,25. Desventaja: ×0,8.\n\n" +
        "<b>Batalla.</b> En cada asalto las dos cartas se golpean <b>a la vez</b>. A 0 de vida, la carta se queda gris en su sitio. Si una fila está vacía de tu lado, tu carta de esa fila busca al rival vivo más cercano, y al revés. Gana quien deje al otro sin cartas vivas. Si caen las últimas a la vez, es empate.";

    const string HowEn =
        "<b>Series.</b> You win with <b>10 match wins</b>. If you lose or draw, <b>you replay that same match</b>: the rival keeps the same cards, in the same order. You may change yours. The bar at the top counts wins only, from 0 to 10.\n\n" +
        "<b>Deck.</b> You start with <b>3 slots</b>. Every 2 wins you gain one slot, up to <b>6</b>. You can fight with at least 1 card. Tap a shop offer to take it (it costs no coins). Tap one of your cards to remove it and get some coins back. Drag to change order: the top card fights first.\n\n" +
        "<b>Stars.</b> The same card in one slot stacks up to 4. 2 copies: 1 star, +30% HP. 3 copies: 2 stars, +50% HP and ATK. 4 copies: 3 stars, +70% HP and ATK.\n\n" +
        "<b>Coins.</b> They <b>refresh the shop</b> (cost 5). When the match ends you receive coins for the next one. The loser receives a bit more, so they can change the deck.\n\n" +
        "<b>Types.</b> Fire beats Nature, Nature beats Water, Water beats Fire. Light beats Physical, Physical beats Lightning, Lightning beats Light. Advantage: the hit deals ×1.25. Disadvantage: ×0.8.\n\n" +
        "<b>Battle.</b> Each assault, both cards hit <b>at the same time</b>. At 0 HP the card stays grey in its place. If your side of a row is empty, that card looks for the nearest living rival, and the other way around. Whoever leaves the other side with no living cards wins. If the last cards fall together, it is a draw.";
}
