using System;
using System.Text;
using LucasCards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Series bar, deck, and shop. Battle is armed here and opened in the next step.
/// </summary>
public sealed class SelectScreen : MonoBehaviour
{
    [SerializeField] Image seriesFill;
    [SerializeField] TMP_Text roundLabel;
    [SerializeField] TMP_Text coinLabel;
    [SerializeField] TMP_Text deckTitle;
    [SerializeField] TMP_Text deckHint;
    [SerializeField] TMP_Text deckCount;
    [SerializeField] TMP_Text shopTitle;
    [SerializeField] TMP_Text shopHint;
    [SerializeField] TMP_Text refreshLabel;
    [SerializeField] Button refreshButton;
    [SerializeField] Button battleButton;
    [SerializeField] TMP_Text backLabel;
    [SerializeField] TMP_Text battleLabel;
    [SerializeField] TMP_Text guideLabel;
    [SerializeField] RectTransform deckGrid;
    [SerializeField] RectTransform shopGrid;
    [SerializeField] RectTransform content;
    [SerializeField] CanvasGroup deckGroup;
    [SerializeField] CanvasGroup shopGroup;
    [SerializeField] GameObject guide;
    [SerializeField] TMP_Text guideTitle;
    [SerializeField] TMP_Text guideIntro;
    [SerializeField] TMP_Text guideSection;
    [SerializeField] TMP_Text guideBody;
    [SerializeField] TMP_Text guideClose;
    [SerializeField] GameObject cardPrefab;
    [SerializeField] TMP_FontAsset titleFont;
    [SerializeField] TMP_FontAsset bodyFont;
    [SerializeField] ScrollRect scroll;

    GameFlow flow;
    SeriesSession session;
    bool english;
    bool battlePrepared;
    bool dropPending;
    bool suppressDeckClick;
    int dropFrom;
    int dropTo;
    float savedScroll = 1f;
    float appliedWidth = -1f;

    public bool ShopLocked => battlePrepared;

    void OnEnable()
    {
        if (!Application.isPlaying) return;
        flow = GameFlow.Find();
        if (flow.Session == null)
        {
            flow.OpenSelect();
            return;
        }
        Present(flow.Session, flow.BattlePrepared);
        GameAudio.Find().EnterSelect();
        AudioSettingsFab.Show(false, english);
    }

    void LateUpdate()
    {
        TrackGridWidth();
        if (!dropPending) return;
        dropPending = false;
        var layout = deckGrid != null ? deckGrid.GetComponent<GridLayoutGroup>() : null;
        if (layout != null) layout.enabled = true;
        if (session != null && dropFrom != dropTo)
        {
            session.Reorder(dropFrom, dropTo);
            if (flow != null) flow.Save();
        }
        Refresh();
        suppressDeckClick = false;
    }

    public void Present(SeriesSession value, bool prepared)
    {
        session = value;
        battlePrepared = prepared;
        english = PlayerPrefs.GetString("lucasCardLang", "es") == "en";
        if (guide != null) guide.SetActive(false);
        Refresh();
    }

    public void OnBack()
    {
        if (flow == null) flow = GameFlow.Find();
        flow.OpenMenu();
    }

    public void OnBattle()
    {
        if (flow == null) flow = GameFlow.Find();
        if (!battlePrepared && (session == null || !session.CanStart)) return;
        GameAudio.Find().NotifyGesture();
        flow.OpenBattle();
    }

    public void OnRefresh()
    {
        if (battlePrepared || session == null || flow == null) return;
        if (!session.TryRefresh(flow.Rng)) return;
        Refresh();
        flow.Save();
    }

    public void OnGuide()
    {
        ClosePopovers();
        if (guide != null) guide.SetActive(true);
    }

    public void OnCloseGuide()
    {
        if (guide != null) guide.SetActive(false);
    }

    public void OnScroll(Vector2 _)
    {
        ClosePopovers();
    }

    public void BeginDeckDrag(RectTransform item)
    {
        if (battlePrepared || deckGrid == null) return;
        var layout = deckGrid.GetComponent<GridLayoutGroup>();
        if (layout != null) layout.enabled = false;
        if (item != null) item.SetAsLastSibling();
    }

    public void EndDeckDrag(int from, Vector2 screenPoint)
    {
        suppressDeckClick = true;
        dropFrom = from;
        dropTo = from;
        var cam = EventCamera();
        if (deckGrid != null)
        {
            float best = float.MaxValue;
            for (int i = 0; i < deckGrid.childCount; i++)
            {
                var drag = deckGrid.GetChild(i).GetComponent<DeckDrag>();
                if (drag == null) continue;
                var child = (RectTransform)deckGrid.GetChild(i);
                if (RectTransformUtility.RectangleContainsScreenPoint(child, screenPoint, cam))
                {
                    dropTo = drag.Index;
                    break;
                }
                Vector2 point = RectTransformUtility.WorldToScreenPoint(cam, child.TransformPoint(child.rect.center));
                float distance = (point - screenPoint).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    dropTo = drag.Index;
                }
            }
        }
        dropPending = true;
    }

    void Refresh()
    {
        if (session == null) return;
        if (scroll != null) savedScroll = scroll.verticalNormalizedPosition;
        ApplyCopy();
        Clear(deckGrid);
        Clear(shopGrid);
        int columns = Columns();
        float width = GridWidth();
        BuildDeck(columns, width);
        BuildShop(width);
        if (deckGroup != null)
        {
            deckGroup.interactable = !battlePrepared;
            deckGroup.blocksRaycasts = !battlePrepared;
            deckGroup.alpha = battlePrepared ? 0.55f : 1f;
        }
        if (shopGroup != null)
        {
            shopGroup.interactable = !battlePrepared;
            shopGroup.blocksRaycasts = !battlePrepared;
            shopGroup.alpha = battlePrepared ? 0.55f : 1f;
        }
        Canvas.ForceUpdateCanvases();
        if (content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        if (scroll != null) scroll.verticalNormalizedPosition = savedScroll;
    }

    void ApplyCopy()
    {
        int filled = 0;
        for (int i = 0; i < session.Deck.Count; i++)
            if (session.Deck[i].Filled) filled++;
        Set(roundLabel, (english ? "Round " : "Ronda ") + session.MatchNumber);
        Set(coinLabel, session.ShopCoinsLeft.ToString());
        Set(deckTitle, english ? "My cards" : "Mis cartas");
        Set(deckHint, english ? "Tap your card to remove" : "Toca tu carta para eliminar");
        Set(deckCount, filled + "/" + session.MaxSlots);
        Set(shopTitle, english ? "Shop" : "Tienda");
        Set(shopHint, english ? "Tap to buy" : "Toca para comprar");
        Set(refreshLabel, (english ? "Refresh" : "Refrescar") + "  −" + GameRules.ShopRefreshCost);
        Set(backLabel, english ? "Back" : "Volver");
        Set(battleLabel, english ? "To battle!" : "¡A la batalla!");
        Set(guideLabel, english ? "Guide: types" : "Guía: tipos");
        Set(guideTitle, english ? "Card guide" : "Guía de cartas");
        Set(guideIntro, english ? "How elemental types work in combat." : "Consulta cómo actúan los tipos elementales en combate.");
        Set(guideSection, english ? "Elemental types (combat)" : "Tipos elementales (combate)");
        Set(guideBody, GuideBody());
        Set(guideClose, english ? "Close" : "Cerrar");
        if (seriesFill != null)
        {
            float fraction = Mathf.Clamp01(session.Progress.SeriesWinsP / (float)GameRules.SeriesWinsToClinch);
            var rect = seriesFill.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(fraction, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            seriesFill.type = Image.Type.Simple;
            seriesFill.enabled = fraction > 0f;
        }
        if (refreshButton != null)
            refreshButton.interactable = !battlePrepared && session.ShopCoinsLeft >= GameRules.ShopRefreshCost;
        if (battleButton != null)
            battleButton.interactable = battlePrepared || session.CanStart;
    }

    void BuildDeck(int columns, float width)
    {
        var layout = deckGrid.GetComponent<GridLayoutGroup>();
        float gap = layout != null ? layout.spacing.x : 16f;
        float cell = columns > 0 ? (width - gap * (columns - 1)) / columns : width;
        if (cell < 40f) cell = 40f;
        float cellHeight = cell * 0.75f;
        if (layout != null)
        {
            layout.enabled = true;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = columns;
            layout.cellSize = new Vector2(cell, cellHeight);
        }
        int shown = Mathf.Max(session.Deck.Count, session.MaxSlots);
        int rows = Mathf.Max(1, Mathf.CeilToInt(shown / (float)columns));
        var element = deckGrid.GetComponent<LayoutElement>();
        if (element != null)
            element.preferredHeight = rows * cellHeight + Mathf.Max(0, rows - 1) * gap;

        for (int i = 0; i < shown; i++)
        {
            if (i < session.Deck.Count && session.Deck[i].Filled)
                SpawnDeckCard(session.Deck[i], i);
            else if (i < session.Deck.Count)
                SpawnEmpty(deckGrid, i + 1, i, true);
            else
                SpawnEmpty(deckGrid, i + 1, -1, false);
        }
    }

    void BuildShop(float width)
    {
        var layout = shopGrid.GetComponent<GridLayoutGroup>();
        float gap = layout != null ? layout.spacing.x : 16f;
        float cell = (width - gap * 2f) / 3f;
        if (cell < 40f) cell = 40f;
        float cellHeight = cell * 0.75f;
        if (layout != null)
        {
            layout.enabled = true;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.cellSize = new Vector2(cell, cellHeight);
        }
        int rows = Mathf.Max(1, Mathf.CeilToInt(session.Shop.Count / 3f));
        var element = shopGrid.GetComponent<LayoutElement>();
        if (element != null)
            element.preferredHeight = rows * cellHeight + Mathf.Max(0, rows - 1) * gap;

        for (int i = 0; i < session.Shop.Count; i++)
        {
            var offer = session.Shop[i];
            if (offer.Card == null)
            {
                SpawnEmpty(shopGrid, 0, -1, false);
                continue;
            }
            bool highlight = CanStack(offer.Card.Id);
            var view = SpawnCard(shopGrid, offer.Card, 1, highlight);
            string uid = offer.SlotUid;
            view.Clicked += _ => Take(uid);
        }
    }

    void SpawnDeckCard(DeckSlot slot, int index)
    {
        var card = FindCard(slot.Id);
        if (card == null) return;
        var view = SpawnCard(deckGrid, card, slot.Copies, false);
        var drag = view.gameObject.AddComponent<DeckDrag>();
        drag.Index = index;
        drag.Screen = this;
        string uid = slot.Uid;
        view.Clicked += _ => Remove(uid);
    }

    CardView SpawnCard(RectTransform grid, CardDefinition card, int copies, bool highlight)
    {
        var shell = new GameObject(highlight ? "Offer" : "Slot", typeof(RectTransform), typeof(Image));
        shell.transform.SetParent(grid, false);
        var frame = shell.GetComponent<Image>();
        frame.color = highlight
            ? new Color(0.961f, 0.769f, 0.318f, 1f)
            : new Color(0f, 0f, 0f, 0f);
        frame.raycastTarget = false;

        var instance = Instantiate(cardPrefab, shell.transform);
        var fitter = instance.GetComponent<AspectRatioFitter>();
        if (fitter != null) fitter.enabled = false;
        var cardRect = (RectTransform)instance.transform;
        cardRect.anchorMin = Vector2.zero;
        cardRect.anchorMax = Vector2.one;
        float inset = highlight ? 8f : 0f;
        cardRect.offsetMin = new Vector2(inset, inset);
        cardRect.offsetMax = new Vector2(-inset, -inset);
        var view = instance.GetComponent<CardView>();
        view.SetEnglish(english);
        view.Bind(card, copies, CardView.Face.Roster);
        return view;
    }

    void SpawnEmpty(RectTransform grid, int number, int dragIndex, bool draggable)
    {
        var go = new GameObject(draggable ? "Hole" : "Empty", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(grid, false);
        var image = go.GetComponent<Image>();
        image.color = new Color(0.1f, 0.14f, 0.24f, 1f);
        image.raycastTarget = draggable;
        if (number > 0)
        {
            var label = Body(go.transform, "Label", number + "\n" + (english ? "Empty" : "Vacío"), 28f, new Color(0.72f, 0.78f, 0.9f, 0.9f));
            label.alignment = TextAlignmentOptions.Center;
            Stretch((RectTransform)label.transform);
        }
        if (!draggable) return;
        var drag = go.AddComponent<DeckDrag>();
        drag.Index = dragIndex;
        drag.Screen = this;
    }

    void Take(string uid)
    {
        if (battlePrepared || session == null) return;
        if (!session.TryTake(uid))
        {
            GameAudio.Find().PlayDenial();
            return;
        }
        GameAudio.Find().PlayShopPick();
        Refresh();
        if (flow != null) flow.Save();
    }

    void Remove(string uid)
    {
        if (suppressDeckClick || battlePrepared || session == null) return;
        session.RemoveSlot(uid);
        Refresh();
        if (flow != null) flow.Save();
    }

    bool CanStack(string id)
    {
        for (int i = 0; i < session.Deck.Count; i++)
        {
            var slot = session.Deck[i];
            if (slot.Filled && slot.Id == id && slot.Copies < GameRules.MaxCopiesPerSlot) return true;
        }
        return false;
    }

    CardDefinition FindCard(string id)
    {
        var cards = session.Catalog;
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].Id == id) return cards[i];
        }
        return null;
    }

    int Columns()
    {
        int shown = Mathf.Max(session.Deck.Count, session.MaxSlots);
        if (shown <= 3 || shown == 5 || shown == 6) return 3;
        return 4;
    }

    float GridWidth()
    {
        float width = content != null ? content.rect.width : 0f;
        if (content != null)
        {
            var layout = content.GetComponent<VerticalLayoutGroup>();
            if (layout != null) width -= layout.padding.left + layout.padding.right;
        }
        if (width < 80f) width = 1008f;
        return width;
    }

    void TrackGridWidth()
    {
        if (dropPending || session == null || content == null) return;
        float width = content.rect.width;
        var layout = content.GetComponent<VerticalLayoutGroup>();
        if (layout != null) width -= layout.padding.left + layout.padding.right;
        if (width < 80f || Mathf.Abs(width - appliedWidth) <= 1f) return;
        appliedWidth = width;
        Refresh();
    }

    void ClosePopovers()
    {
        var cards = GetComponentsInChildren<CardView>(true);
        for (int i = 0; i < cards.Length; i++)
            cards[i].SetPopoverOpen(false);
    }

    Camera EventCamera()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return canvas.worldCamera;
    }

    string GuideBody()
    {
        var text = new StringBuilder();
        text.Append(english ? "<b>Name</b>" : "<b>Nombre</b>");
        text.Append("    ");
        text.AppendLine(english ? "<b>Description</b>" : "<b>Descripción</b>");
        text.AppendLine();
        TypeLine(text, "Fuego", "Fire", "#fb923c",
            "Daño ×1,25 vs Naturaleza. Débil en defensa vs Agua.",
            "×1.25 damage vs Nature. Weak on defense vs Water.");
        TypeLine(text, "Agua", "Water", "#22d3ee",
            "Daño ×1,25 vs Fuego. Débil en defensa vs Naturaleza.",
            "×1.25 damage vs Fire. Weak on defense vs Nature.");
        TypeLine(text, "Naturaleza", "Nature", "#84cc16",
            "Daño ×1,25 vs Agua. Débil en defensa vs Fuego.",
            "×1.25 damage vs Water. Weak on defense vs Fire.");
        TypeLine(text, "Luz", "Light", "#fde68a",
            "Daño ×1,25 vs Físico. Débil en defensa vs Rayo.",
            "×1.25 damage vs Physical. Weak on defense vs Lightning.");
        TypeLine(text, "Físico", "Physical", "#94a3b8",
            "Daño ×1,25 vs Rayo. Débil en defensa vs Luz.",
            "×1.25 damage vs Lightning. Weak on defense vs Light.");
        TypeLine(text, "Rayo", "Lightning", "#fbbf24",
            "Daño ×1,25 vs Luz. Débil en defensa vs Físico.",
            "×1.25 damage vs Light. Weak on defense vs Physical.");
        return text.ToString();
    }

    void TypeLine(StringBuilder text, string es, string en, string color, string descEs, string descEn)
    {
        text.Append("<color=");
        text.Append(color);
        text.Append("><b>");
        text.Append(english ? en : es);
        text.Append("</b></color>\n");
        text.AppendLine(english ? descEn : descEs);
        text.AppendLine();
    }

    TMP_Text Body(Transform parent, string objectName, string value, float size, Color color)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        label.font = bodyFont;
        label.text = value;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        return label;
    }

    static void Clear(RectTransform root)
    {
        if (root == null) return;
        for (int i = root.childCount - 1; i >= 0; i--)
            DestroyImmediate(root.GetChild(i).gameObject);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void Set(TMP_Text label, string value)
    {
        if (label != null) label.text = value;
    }
}
