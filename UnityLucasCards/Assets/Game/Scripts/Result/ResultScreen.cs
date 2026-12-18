using System;
using System.Globalization;
using LucasCards;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Match result: emoji, series bar, details, and the next step in the series.
/// </summary>
public sealed class ResultScreen : MonoBehaviour
{
    [SerializeField] TMP_Text emoji;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text subtitle;
    [SerializeField] TMP_Text seriesNote;
    [SerializeField] Image seriesFill;
    [SerializeField] TMP_Text chevron;
    [SerializeField] TMP_Text detailLabel;
    [SerializeField] GameObject details;
    [SerializeField] TMP_Text matchLabel;
    [SerializeField] TMP_Text matchValue;
    [SerializeField] TMP_Text gloryGain;
    [SerializeField] TMP_Text gloryTotal;
    [SerializeField] TMP_Text alive;
    [SerializeField] TMP_Text dealt;
    [SerializeField] TMP_Text taken;
    [SerializeField] TMP_Text logButtonLabel;
    [SerializeField] TMP_Text primaryLabel;
    [SerializeField] GameObject logModal;
    [SerializeField] TMP_Text logTitle;
    [SerializeField] TMP_Text logBody;
    [SerializeField] ScrollRect scroll;

    MatchRecap recap;
    bool english;
    bool detailsOpen;
    static TMP_FontAsset emojiFont;

    void OnEnable()
    {
        if (!Application.isPlaying) return;
        var flow = GameFlow.Find();
        if (flow.Recap == null)
        {
            flow.OpenMenu();
            return;
        }
        bool en = PlayerPrefs.GetString("lucasCardLang", "es") == "en";
        Show(flow.Recap, en);
    }

    public void Show(MatchRecap value, bool useEnglish)
    {
        recap = value;
        english = useEnglish;
        detailsOpen = false;
        if (details != null) details.SetActive(false);
        if (logModal != null) logModal.SetActive(false);
        if (chevron != null) chevron.text = "▶";
        if (value == null) return;
        EnsureEmojiFont();
        Apply(value);
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        Canvas.ForceUpdateCanvases();
    }

    public void OnDetails()
    {
        detailsOpen = !detailsOpen;
        if (details != null) details.SetActive(detailsOpen);
        if (chevron != null) chevron.text = detailsOpen ? "▼" : "▶";
        Canvas.ForceUpdateCanvases();
    }

    public void OnLog()
    {
        if (logModal != null) logModal.SetActive(true);
    }

    public void OnCloseLog()
    {
        if (logModal != null) logModal.SetActive(false);
    }

    public void OnPrimary()
    {
        var flow = GameFlow.Find();
        if (recap != null && recap.SeriesOver) flow.OpenSelect();
        else flow.ContinueSelect();
    }

    public void OnMenu()
    {
        GameFlow.Find().OpenMenu();
    }

    void Apply(MatchRecap value)
    {
        bool win = value.Winner == BattleWinner.Player;
        bool draw = value.Winner == BattleWinner.Draw;
        Set(emoji, draw ? "🤝" : win ? "🏆" : "↩");
        Set(title, Title(win, draw));
        Set(subtitle, Subtitle(value, win, draw));
        Set(seriesNote, Note(value));
        Set(detailLabel, english ? "Battle details" : "Detalle de combate");
        Set(matchLabel, english ? "This match" : "Partida (esta)");
        Set(matchValue, draw ? (english ? "Draw" : "Empate") : win ? (english ? "Won" : "Ganada") : (english ? "No advance" : "Sin avance"));
        Set(gloryGain, "+" + value.GloryGained);
        Set(gloryTotal, Trophy(value.GloryTotal));
        Set(alive, value.Survivors + " / " + value.DeckSize);
        Set(dealt, value.DamageDealt.ToString());
        Set(taken, value.DamageTaken.ToString());
        Set(logButtonLabel, english ? "View battle log" : "Ver registro del combate");
        Set(logTitle, english ? "Battle log" : "Registro del combate");
        Set(logBody, string.IsNullOrEmpty(value.Log) ? "—" : value.Log);
        if (primaryLabel != null)
        {
            if (value.SeriesOver) primaryLabel.text = "Nueva serie";
            else if (!win) primaryLabel.text = english ? "Try again" : "Reintentar";
            else primaryLabel.text = english ? "Next match" : "Siguiente partida";
        }
        PaintSeries(value.SeriesWins);
    }

    string Title(bool win, bool draw)
    {
        if (draw) return english ? "Match draw" : "Empate en la partida";
        if (win) return english ? "You won the match!" : "¡Ganaste la partida!";
        return english ? "You stay on this battle" : "Perdiste la batalla. Vuelve a intentar.";
    }

    string Subtitle(MatchRecap value, bool win, bool draw)
    {
        string glory = "+" + value.GloryGained;
        string total = Trophy(value.GloryTotal);
        if (draw)
        {
            return english
                ? "A draw does not advance. The rival keeps the same cards, in the same order. Change yours and try this battle again. " + glory + " glory (total " + total + ")."
                : "Un empate no avanza. El rival conserva las mismas cartas, en el mismo orden. Cambia las tuyas y repite esta batalla. " + glory + " gloria (acum. " + total + ").";
        }
        if (win)
        {
            return english
                ? "Your cards took the round. " + glory + " glory (total " + total + ")."
                : "Tus cartas dominaron la ronda. " + glory + " gloria (acum. " + total + ").";
        }
        return english
            ? "The rival keeps the same cards, in the same order. Change yours and try this battle again. " + glory + " glory (total " + total + ")."
            : "El rival conserva las mismas cartas, en el mismo orden. Cambia las tuyas y repite esta batalla. " + glory + " gloria (acum. " + total + ").";
    }

    string Note(MatchRecap value)
    {
        if (value.SeriesOver)
        {
            return english
                ? "Series complete: " + value.SeriesWins + " wins. You won the series (" + GameRules.SeriesWinsToClinch + " match wins)!"
                : "Serie final: " + value.SeriesWins + " victorias. ¡Ganaste la serie (" + GameRules.SeriesWinsToClinch + " victorias de partida)!";
        }
        return english
            ? "Series: " + value.SeriesWins + "/" + GameRules.SeriesWinsToClinch + " wins · match " + value.MatchShown + ". Next coins: you " + value.CoinsPlayer + " · rival " + value.CoinsRival
            : "Serie: " + value.SeriesWins + "/" + GameRules.SeriesWinsToClinch + " victorias · partida " + value.MatchShown + ". Próx. 💰 tú: " + value.CoinsPlayer + " · rival: " + value.CoinsRival;
    }

    void PaintSeries(int wins)
    {
        if (seriesFill == null) return;
        float fraction = Mathf.Clamp01(wins / (float)GameRules.SeriesWinsToClinch);
        var rect = seriesFill.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(fraction, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        seriesFill.type = Image.Type.Simple;
        seriesFill.enabled = fraction > 0f;
    }

    void EnsureEmojiFont()
    {
        if (emoji == null) return;
        if (emoji.font != null && emoji.font.HasCharacters("🏆")) return;
        if (emojiFont == null)
        {
            var os = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI Emoji", "Segoe UI Symbol" }, 120);
            if (os == null) return;
            emojiFont = TMP_FontAsset.CreateFontAsset(os, 120, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        }
        if (emojiFont != null) emoji.font = emojiFont;
    }

    static string Trophy(int value)
    {
        return Math.Max(0, value).ToString("N0", CultureInfo.GetCultureInfo("es-ES"));
    }

    static void Set(TMP_Text label, string value)
    {
        if (label != null) label.text = value;
    }
}
