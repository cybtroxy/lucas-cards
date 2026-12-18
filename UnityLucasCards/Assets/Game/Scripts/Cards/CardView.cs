using System;
using LucasCards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One landscape card: frame, art, stars, and either the shop numbers or the battle bars.
/// </summary>
public sealed class CardView : MonoBehaviour
{
    public enum Face
    {
        Roster,
        Duel,
    }

    [SerializeField] CardArtCatalog catalog;
    [SerializeField] Image art;
    [SerializeField] Image border;
    [SerializeField] Image[] stars;
    [SerializeField] RectTransform starRow;
    [SerializeField] GameObject magnifier;
    [SerializeField] GameObject rosterBar;
    [SerializeField] TMP_Text rosterAtk;
    [SerializeField] TMP_Text rosterHp;
    [SerializeField] GameObject duelBars;
    [SerializeField] TMP_Text atkValue;
    [SerializeField] Image hpFill;
    [SerializeField] TMP_Text hpValue;
    [SerializeField] TMP_Text popup;
    [SerializeField] GameObject popover;
    [SerializeField] TMP_Text popoverBody;
    [SerializeField] Material grayscale;
    [SerializeField] Button button;
    [SerializeField] Button lupaButton;

    public string CardId { get; private set; }
    public event Action<CardView> Clicked;

    bool english;
    int shownAtk;
    int shownHp;
    int baseAtk;
    int baseHp;
    int shownStars;
    Transform popoverHome;
    int popoverIndex;

    void OnEnable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OnCardClicked);
            button.onClick.AddListener(OnCardClicked);
        }
        if (lupaButton != null)
        {
            lupaButton.onClick.RemoveListener(TogglePopover);
            lupaButton.onClick.AddListener(TogglePopover);
        }
    }

    void OnDisable()
    {
        ClosePopover();
        if (button != null) button.onClick.RemoveListener(OnCardClicked);
        if (lupaButton != null) lupaButton.onClick.RemoveListener(TogglePopover);
    }

    public void SetEnglish(bool value)
    {
        english = value;
        RefreshPopover();
    }

    public void Bind(CardDefinition card, int copies, Face face, bool rival = false)
    {
        if (card == null) return;
        var stats = GameRules.StackStatsFromCopies(copies, card.Hp, card.Atk);
        Apply(card.Id, card.ArtUrl, card.Level, stats.Atk, stats.Hp, stats.Hp, stats.Stars, card.Atk, card.Hp, face, rival, false);
    }

    public void Bind(BattleFighter fighter, Face face, bool rival = false, CardDefinition source = null)
    {
        if (fighter == null) return;
        int originAtk = source != null ? source.Atk : fighter.Atk;
        int originHp = source != null ? source.Hp : fighter.Hp;
        string artUrl = source != null ? source.ArtUrl : fighter.ArtUrl;
        Apply(fighter.Id, artUrl, fighter.Level, fighter.Atk, fighter.Hp, fighter.CurrentHp, fighter.StackStars, originAtk, originHp, face, rival, fighter.CurrentHp <= 0);
    }

    public void ShowHit(int amount, bool heal)
    {
        if (popup == null || amount <= 0) return;
        popup.gameObject.SetActive(true);
        popup.text = heal ? "+" + amount : "-" + amount;
        popup.color = heal ? new Color(0.525f, 0.937f, 0.675f, 1f) : Color.white;
    }

    public void ShowHit(int amount, string style)
    {
        ShowHit(amount, false);
        if (popup == null) return;
        if (style == "super") popup.color = new Color(1f, 0.86f, 0.35f, 1f);
        else if (style == "weak") popup.color = new Color(0.72f, 0.76f, 0.84f, 1f);
    }

    public void SetBattleHp(int current, int max)
    {
        int safeMax = Mathf.Max(1, max);
        float fraction = Mathf.Clamp01(current / (float)safeMax);
        if (hpFill != null)
        {
            if (catalog != null) hpFill.sprite = catalog.HpFill(fraction);
            var anchor = hpFill.rectTransform.anchorMax;
            anchor.x = fraction;
            hpFill.rectTransform.anchorMax = anchor;
            hpFill.enabled = fraction > 0f;
        }
        if (hpValue != null) hpValue.text = Mathf.Max(0, current) + " / " + max;
        SetGray(current <= 0);
    }

    public void HideHit()
    {
        if (popup != null) popup.gameObject.SetActive(false);
    }

    public void SetPopoverOpen(bool open)
    {
        if (popover == null) return;
        if (!open)
        {
            ClosePopover();
            return;
        }
        popover.SetActive(true);
        RefreshPopover();
        LiftPopover();
    }

    void Apply(
        string id,
        string artUrl,
        int level,
        int atk,
        int hp,
        int currentHp,
        int starCount,
        int originAtk,
        int originHp,
        Face face,
        bool rival,
        bool dead)
    {
        CardId = id;
        shownAtk = atk;
        shownHp = hp;
        baseAtk = originAtk;
        baseHp = originHp;
        shownStars = Mathf.Clamp(starCount, 0, stars == null ? 0 : stars.Length);
        if (art != null && catalog != null) art.sprite = catalog.ArtFor(artUrl);
        if (art != null) art.rectTransform.localScale = new Vector3(rival ? -1f : 1f, 1f, 1f);
        if (border != null && catalog != null) border.sprite = catalog.BorderFor(level);
        if (rosterAtk != null) rosterAtk.text = atk.ToString();
        if (rosterHp != null) rosterHp.text = hp.ToString();
        if (atkValue != null) atkValue.text = atk.ToString();
        int safeMax = Mathf.Max(1, hp);
        float fraction = Mathf.Clamp01(currentHp / (float)safeMax);
        if (hpFill != null)
        {
            hpFill.sprite = catalog != null ? catalog.HpFill(fraction) : hpFill.sprite;
            var anchor = hpFill.rectTransform.anchorMax;
            anchor.x = fraction;
            hpFill.rectTransform.anchorMax = anchor;
            hpFill.enabled = fraction > 0f;
        }
        if (hpValue != null) hpValue.text = Mathf.Max(0, currentHp) + " / " + hp;
        for (int i = 0; i < (stars == null ? 0 : stars.Length); i++)
        {
            if (stars[i] != null) stars[i].enabled = i >= stars.Length - shownStars;
        }
        bool duel = face == Face.Duel;
        if (rosterBar != null) rosterBar.SetActive(!duel);
        if (duelBars != null) duelBars.SetActive(duel);
        if (magnifier != null) magnifier.SetActive(!duel);
        if (starRow != null)
        {
            starRow.anchorMin = duel ? new Vector2(0.58f, 0.78f) : new Vector2(0.42f, 0.78f);
            starRow.anchorMax = duel ? new Vector2(0.96f, 0.96f) : new Vector2(0.80f, 0.96f);
            starRow.offsetMin = Vector2.zero;
            starRow.offsetMax = Vector2.zero;
        }
        SetGray(dead);
        HideHit();
        SetPopoverOpen(false);
    }

    void SetGray(bool dead)
    {
        var mat = dead ? grayscale : null;
        var images = GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].gameObject == gameObject) continue;
            images[i].material = mat;
        }
    }

    void OnCardClicked()
    {
        ClosePopover();
        Clicked?.Invoke(this);
    }

    void TogglePopover()
    {
        if (popover == null) return;
        SetPopoverOpen(!popover.activeSelf);
    }

    void ClosePopover()
    {
        if (popover != null) popover.SetActive(false);
        RestorePopover();
    }

    void LiftPopover()
    {
        if (popover == null || popoverHome != null) return;
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        popoverHome = popover.transform.parent;
        popoverIndex = popover.transform.GetSiblingIndex();
        popover.transform.SetParent(canvas.rootCanvas.transform, true);
        popover.transform.SetAsLastSibling();
    }

    void RestorePopover()
    {
        if (popover == null || popoverHome == null) return;
        popover.transform.SetParent(popoverHome, false);
        popover.transform.SetSiblingIndex(popoverIndex);
        popoverHome = null;
    }

    void RefreshPopover()
    {
        if (popoverBody == null) return;
        string atkLabel = english ? "ATK" : "ATQ";
        string hpLabel = english ? "HP" : "PV";
        popoverBody.text = Line(atkLabel, baseAtk, shownAtk, AtkTag()) + "\n" + Line(hpLabel, baseHp, shownHp, HpTag());
    }

    string AtkTag()
    {
        if (shownStars == 2) return "+50%";
        if (shownStars >= 3) return "+70%";
        return "";
    }

    string HpTag()
    {
        if (shownStars == 1) return "+30%";
        if (shownStars == 2) return "+50%";
        if (shownStars >= 3) return "+70%";
        return "";
    }

    static string Line(string label, int origin, int current, string tag)
    {
        if (origin == current) return label + "   " + current;
        string bonus = string.IsNullOrEmpty(tag) ? "" : "   " + tag;
        return label + "   " + origin + " → " + current + bonus;
    }
}
