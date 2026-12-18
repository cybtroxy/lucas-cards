using System.Collections;
using System.Collections.Generic;
using System.Text;
using LucasCards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One match: player column on the left, rival on the right. When it ends, the result screen opens.
/// </summary>
public sealed class BattleScreen : MonoBehaviour
{
    [SerializeField] TMP_Text plaque;
    [SerializeField] RectTransform stage;
    [SerializeField] RectTransform playerLane;
    [SerializeField] RectTransform rivalLane;
    [SerializeField] TMP_Text pauseLabel;
    [SerializeField] Button pauseButton;
    [SerializeField] Button resolveButton;
    [SerializeField] GameObject menu;
    [SerializeField] TMP_Text menuTitle;
    [SerializeField] TMP_Text speedLabel;
    [SerializeField] TMP_Text logTitle;
    [SerializeField] TMP_Text logBody;
    [SerializeField] Button speed1;
    [SerializeField] Button speed2;
    [SerializeField] Button speed3;
    [SerializeField] Button speed5;
    [SerializeField] GameObject cardPrefab;

    readonly List<LaneSlot> playerSlots = new List<LaneSlot>();
    readonly List<LaneSlot> rivalSlots = new List<LaneSlot>();
    readonly StringBuilder log = new StringBuilder();

    GameFlow flow;
    int[] playerHp;
    int[] rivalHp;
    int[] playerPopup;
    int[] rivalPopup;
    bool english;
    bool paused;
    bool fast;
    bool playing;
    int shown;

    sealed class LaneSlot
    {
        public RectTransform Rect;
        public Image Frame;
        public CardView Card;
    }

    void OnEnable()
    {
        if (!Application.isPlaying) return;
        flow = GameFlow.Find();
        if (flow.Session == null || !flow.BattlePrepared)
        {
            flow.OpenMenu();
            return;
        }
        if (flow.MatchApplied && flow.Recap != null)
        {
            flow.OpenResult();
            return;
        }
        english = PlayerPrefs.GetString("lucasCardLang", "es") == "en";
        if (menu != null) menu.SetActive(false);
        ApplyChrome();
        GameAudio.Find().EnterBattle();
        AudioSettingsFab.Show(true, english);
        StartCoroutine(Boot());
    }

    IEnumerator Boot()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        if (flow.MatchApplied)
        {
            ShowBoard(flow.Session.PlayerBattle, flow.Session.RivalBattle);
            SetPlaying(false);
            yield break;
        }
        flow.EnsureFought();
        if (flow.Fought == null || flow.Fought.Blows == null)
            yield break;
        ShowBoard(flow.Session.PlayerBattle, flow.Session.RivalBattle);
        flow.Save();
        yield return Run();
    }

    public void ShowBoard(IReadOnlyList<BattleFighter> player, IReadOnlyList<BattleFighter> rival)
    {
        if (player == null || rival == null) return;
        Clear(playerLane);
        Clear(rivalLane);
        playerSlots.Clear();
        rivalSlots.Clear();
        int rows = Mathf.Max(player.Count, rival.Count);
        if (rows < 1) rows = 1;
        playerHp = new int[player.Count];
        rivalHp = new int[rival.Count];
        playerPopup = new int[player.Count];
        rivalPopup = new int[rival.Count];
        for (int i = 0; i < player.Count; i++) playerHp[i] = player[i].CurrentHp;
        for (int i = 0; i < rival.Count; i++) rivalHp[i] = rival[i].CurrentHp;
        for (int i = 0; i < rows; i++)
        {
            playerSlots.Add(MakeSlot(playerLane, i < player.Count ? player[i] : null, false));
            rivalSlots.Add(MakeSlot(rivalLane, i < rival.Count ? rival[i] : null, true));
        }
        Canvas.ForceUpdateCanvases();
        LayoutSlots();
        if (flow != null && flow.Fought != null && flow.Fought.Blows.Count > 0)
            SetPlaque(flow.Fought.Blows[0].Round);
        else
            SetPlaque(1);
    }

    IEnumerator Run()
    {
        var blows = flow.Fought.Blows;
        int start = flow.ResumeBlow;
        if (start < 0) start = 0;
        if (start > blows.Count) start = blows.Count;
        paused = flow.ResumePaused;
        fast = flow.ResumeFast;
        shown = start;
        SetPlaying(true);
        for (int i = 0; i < start; i++)
            ApplyBlow(blows[i], false);
        if (start > 0)
        {
            int plaqueRound = start < blows.Count ? blows[start].Round : blows[start - 1].Round;
            SetPlaque(plaqueRound);
        }
        if (start == 0)
            yield return Wait(0.9f, false);
        for (int i = start; i < blows.Count; i++)
        {
            var blow = blows[i];
            shown = i;
            yield return Wait(0.6f, true);
            SetPlaque(blow.Round);
            Highlight(blow.PlayerIndex, blow.RivalIndex);
            Nudge(playerSlots, blow.PlayerIndex, 18f);
            Nudge(rivalSlots, blow.RivalIndex, -18f);
            yield return Wait(0.28f, true);
            ApplyBlow(blow, true);
            shown = i + 1;
            flow.NotePlayback(shown, paused, fast);
            Nudge(playerSlots, blow.PlayerIndex, 0f);
            Nudge(rivalSlots, blow.RivalIndex, 0f);
            yield return Wait(0.42f, true);
            Highlight(-1, -1);
            if (blow.PlayerDown || blow.RivalDown)
                yield return Wait(0.48f, true);
            yield return Wait(0.35f, true);
        }
        yield return Wait(0.6f, false);
        if (flow.Fought != null) GameAudio.Find().PlayMatchEnd(flow.Fought.Winner);
        flow.FinishMatch();
        flow.RememberLog(log.ToString());
        SetPlaying(false);
        flow.OpenResult();
    }

    IEnumerator Wait(float seconds, bool scaled)
    {
        float left = seconds;
        while (left > 0f)
        {
            if (paused)
            {
                yield return new WaitForSeconds(0.08f);
                continue;
            }
            float speed = 1f;
            if (scaled)
                speed = fast ? 10f : Mathf.Max(1, flow.ManualSpeed);
            yield return null;
            left -= Time.deltaTime * speed;
        }
    }

    public void OnPause()
    {
        if (!playing) return;
        paused = !paused;
        ApplyChrome();
        flow.NotePlayback(shown, paused, fast);
    }

    public void OnResolve()
    {
        if (!playing) return;
        fast = true;
        ApplyChrome();
        flow.NotePlayback(shown, paused, fast);
    }

    public void OnSpeed(int speed)
    {
        if (flow == null) return;
        flow.SetManualSpeed(speed);
        fast = false;
        ApplyChrome();
        if (playing) flow.NotePlayback(shown, paused, false);
    }

    public void OnMenu()
    {
        if (menu != null) menu.SetActive(true);
        ApplyChrome();
    }

    public void OnCloseMenu()
    {
        if (menu != null) menu.SetActive(false);
    }

    void ApplyBlow(RoundBlow blow, bool announce)
    {
        if (blow.PlayerIndex >= 0 && blow.PlayerIndex < playerHp.Length)
        {
            playerHp[blow.PlayerIndex] = Mathf.Max(0, playerHp[blow.PlayerIndex] - blow.DamageToPlayer);
            var slot = SlotAt(playerSlots, blow.PlayerIndex);
            if (slot != null && slot.Card != null)
            {
                int max = flow.Session.PlayerBattle[blow.PlayerIndex].Hp;
                slot.Card.SetBattleHp(playerHp[blow.PlayerIndex], max);
                if (announce)
                {
                    slot.Card.ShowHit(blow.DamageToPlayer, blow.RivalAttackLabel);
                    StartCoroutine(HoldPopup(slot.Card, playerPopup, blow.PlayerIndex));
                }
            }
        }
        if (blow.RivalIndex >= 0 && blow.RivalIndex < rivalHp.Length)
        {
            rivalHp[blow.RivalIndex] = Mathf.Max(0, rivalHp[blow.RivalIndex] - blow.DamageToRival);
            var slot = SlotAt(rivalSlots, blow.RivalIndex);
            if (slot != null && slot.Card != null)
            {
                int max = flow.Session.RivalBattle[blow.RivalIndex].Hp;
                slot.Card.SetBattleHp(rivalHp[blow.RivalIndex], max);
                if (announce)
                {
                    slot.Card.ShowHit(blow.DamageToRival, blow.PlayerAttackLabel);
                    StartCoroutine(HoldPopup(slot.Card, rivalPopup, blow.RivalIndex));
                }
            }
        }
        if (announce)
        {
            var cues = GameAudio.Find();
            if (blow.DamageToRival > 0) cues.PlayHitEnemy();
            if (blow.DamageToPlayer > 0) cues.PlayHitPlayer();
            cues.PlayDeath(blow.PlayerDown, blow.RivalDown);
        }
        AppendLog(blow);
    }

    IEnumerator HoldPopup(CardView view, int[] serials, int index)
    {
        int serial = ++serials[index];
        float left = 2f;
        while (left > 0f)
        {
            if (paused)
            {
                yield return new WaitForSeconds(0.08f);
                continue;
            }
            float speed = fast ? 10f : Mathf.Max(1, flow.ManualSpeed);
            yield return null;
            left -= Time.deltaTime * speed;
        }
        if (serials[index] == serial && view != null)
            view.HideHit();
    }

    void AppendLog(RoundBlow blow)
    {
        string player = Name(flow.Session.PlayerBattle, blow.PlayerIndex);
        string rival = Name(flow.Session.RivalBattle, blow.RivalIndex);
        if (english)
        {
            log.Append("Clash! ").Append(player).Append(" deals ").Append(blow.DamageToRival).Append(Tag(blow.PlayerAttackLabel));
            log.Append(" · ").Append(rival).Append(" deals ").Append(blow.DamageToPlayer).Append(Tag(blow.RivalAttackLabel));
        }
        else
        {
            log.Append("¡Choque! ").Append(player).Append(" inflige ").Append(blow.DamageToRival).Append(Tag(blow.PlayerAttackLabel));
            log.Append(" · ").Append(rival).Append(" inflige ").Append(blow.DamageToPlayer).Append(Tag(blow.RivalAttackLabel));
        }
        log.AppendLine();
        if (blow.RivalDown)
            log.AppendLine(english ? rival + " is down." : rival + " cae.");
        if (blow.PlayerDown)
            log.AppendLine(english ? player + " is down." : player + " cae.");
        if (logBody != null) logBody.text = log.ToString();
    }

    string Tag(string style)
    {
        if (style == "super") return english ? " super" : " ¡Ef.!";
        if (style == "weak") return english ? " weak" : " Déb.";
        return "";
    }

    static string Name(IReadOnlyList<BattleFighter> deck, int index)
    {
        if (index < 0 || index >= deck.Count || deck[index] == null) return "—";
        return string.IsNullOrEmpty(deck[index].Name) ? deck[index].Id : deck[index].Name;
    }

    void Highlight(int playerIndex, int rivalIndex)
    {
        Paint(playerSlots, playerIndex, new Color(0.231f, 0.510f, 0.965f, 1f));
        Paint(rivalSlots, rivalIndex, new Color(0.961f, 0.769f, 0.318f, 1f));
    }

    static void Paint(List<LaneSlot> slots, int active, Color color)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].Frame == null) continue;
            bool on = i == active && slots[i].Card != null;
            slots[i].Frame.color = on ? color : new Color(0f, 0f, 0f, 0f);
        }
    }

    static void Nudge(List<LaneSlot> slots, int index, float x)
    {
        var slot = SlotAt(slots, index);
        if (slot == null || slot.Card == null) return;
        var rect = (RectTransform)slot.Card.transform;
        rect.anchoredPosition = new Vector2(x, 0f);
    }

    static LaneSlot SlotAt(List<LaneSlot> slots, int index)
    {
        if (index < 0 || index >= slots.Count) return null;
        return slots[index];
    }

    LaneSlot MakeSlot(RectTransform lane, BattleFighter fighter, bool rival)
    {
        var go = new GameObject(fighter == null ? "Empty" : fighter.Name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(lane, false);
        var frame = go.GetComponent<Image>();
        frame.raycastTarget = false;
        frame.color = fighter == null
            ? new Color(0.04f, 0.06f, 0.12f, 0.85f)
            : new Color(0f, 0f, 0f, 0f);
        var slot = new LaneSlot { Rect = (RectTransform)go.transform, Frame = frame };
        if (fighter == null || cardPrefab == null) return slot;
        var instance = Instantiate(cardPrefab, go.transform);
        var fitter = instance.GetComponent<AspectRatioFitter>();
        if (fitter != null) fitter.enabled = false;
        var cardRect = (RectTransform)instance.transform;
        cardRect.anchorMin = Vector2.zero;
        cardRect.anchorMax = Vector2.one;
        cardRect.offsetMin = new Vector2(5f, 5f);
        cardRect.offsetMax = new Vector2(-5f, -5f);
        var view = instance.GetComponent<CardView>();
        view.SetEnglish(english);
        view.Bind(fighter, CardView.Face.Duel, rival);
        var button = instance.GetComponent<Button>();
        if (button != null) button.enabled = false;
        slot.Card = view;
        return slot;
    }

    void LayoutSlots()
    {
        float width = playerLane != null ? playerLane.rect.width : 0f;
        if (width < 80f) width = 460f;
        float height = stage != null ? stage.rect.height : 0f;
        if (height < 80f) height = 1400f;
        int rows = Mathf.Max(playerSlots.Count, 1);
        float cardW = Mathf.Max(40f, width - 16f);
        float cardH = cardW * 0.75f;
        float gap = 8f;
        float stack = rows * cardH + (rows - 1) * gap;
        if (stack > height && stack > 0f)
        {
            float scale = height / stack;
            cardW *= scale;
            cardH *= scale;
            gap *= scale;
        }
        Place(playerSlots, cardW, cardH, gap);
        Place(rivalSlots, cardW, cardH, gap);
        PlaceVs(rows * cardH + (rows - 1) * gap);
    }

    void PlaceVs(float stack)
    {
        if (stage == null) return;
        var vs = stage.Find("VS") as RectTransform;
        if (vs == null) return;
        vs.anchorMin = vs.anchorMax = new Vector2(0.5f, 1f);
        vs.pivot = new Vector2(0.5f, 0.5f);
        vs.sizeDelta = new Vector2(120f, 80f);
        vs.anchoredPosition = new Vector2(0f, -Mathf.Max(48f, stack * 0.5f));
        vs.SetAsLastSibling();
    }

    static void Place(List<LaneSlot> slots, float cardW, float cardH, float gap)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            var rect = slots[i].Rect;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(cardW, cardH);
            rect.anchoredPosition = new Vector2(0f, -(i * (cardH + gap)));
        }
    }

    void SetPlaque(int round)
    {
        if (plaque != null)
            plaque.text = (english ? "Assault " : "Asalto ") + round;
    }

    void SetPlaying(bool value)
    {
        playing = value;
        if (!value) paused = false;
        if (pauseButton != null) pauseButton.interactable = value;
        if (resolveButton != null) resolveButton.interactable = value;
        ApplyChrome();
    }

    void ApplyChrome()
    {
        if (pauseLabel != null)
            pauseLabel.text = paused ? "▶" : "II";
        if (resolveButton != null)
        {
            var label = resolveButton.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = english ? "Resolve the rest" : "Resolver resto";
        }
        if (menuTitle != null) menuTitle.text = english ? "Battle menu" : "Menú de batalla";
        if (speedLabel != null) speedLabel.text = english ? "Speed" : "Velocidad";
        if (logTitle != null) logTitle.text = english ? "Battle log" : "Registro";
        PaintSpeed(speed1, 1);
        PaintSpeed(speed2, 2);
        PaintSpeed(speed3, 3);
        PaintSpeed(speed5, 5);
    }

    void PaintSpeed(Button button, int speed)
    {
        if (button == null) return;
        bool on = !fast && flow != null && flow.ManualSpeed == speed;
        var image = button.targetGraphic as Image;
        if (image != null)
            image.color = on ? new Color(0.961f, 0.769f, 0.318f, 1f) : Color.white;
        var label = button.GetComponentInChildren<TMP_Text>();
        if (label != null)
            label.color = on ? new Color(0.239f, 0.149f, 0.031f, 1f) : new Color(0.969f, 0.953f, 0.910f, 1f);
    }

    static void Clear(RectTransform root)
    {
        if (root == null) return;
        for (int i = root.childCount - 1; i >= 0; i--)
            DestroyImmediate(root.GetChild(i).gameObject);
    }
}
