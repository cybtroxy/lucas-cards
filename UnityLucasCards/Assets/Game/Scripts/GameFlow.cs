using System;
using System.Collections.Generic;
using LucasCards;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Holds the series across scenes and writes it so a closed app can continue.
/// </summary>
public sealed class GameFlow : MonoBehaviour
{
    public const string MenuSceneName = "Menu";
    public const string SelectSceneName = "Select";
    public const string BattleSceneName = "Battle";
    public const string ResultSceneName = "Result";

    readonly System.Random random = new System.Random();
    List<CardDefinition> catalog;

    public SeriesSession Session { get; private set; }
    public bool BattlePrepared { get; private set; }
    public int ManualSpeed { get; private set; } = 2;
    public bool MatchApplied { get; private set; }
    public MatchRecap Recap { get; private set; }
    public MatchResult Fought { get; private set; }
    public List<BattleFighter> FoughtPlayer { get; private set; }
    public List<BattleFighter> FoughtRival { get; private set; }
    public SavePhase Phase { get; private set; }
    public int ResumeBlow { get; private set; }
    public bool ResumePaused { get; private set; }
    public bool ResumeFast { get; private set; }

    public static GameFlow Find()
    {
        var found = FindAnyObjectByType<GameFlow>();
        if (found != null) return found;
        var go = new GameObject("GameFlow");
        DontDestroyOnLoad(go);
        return go.AddComponent<GameFlow>();
    }

    void Awake()
    {
        var found = FindObjectsByType<GameFlow>(FindObjectsSortMode.None);
        if (found.Length > 1)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
        if (catalog == null) catalog = GameAssets.LoadCatalog();
        ManualSpeed = SeriesSave.ReadSpeed();
    }

    void OnApplicationPause(bool pausedApp)
    {
        if (!Application.isPlaying || !pausedApp) return;
        SeriesSave.Write(this);
    }

    void OnApplicationQuit()
    {
        if (!Application.isPlaying) return;
        SeriesSave.Write(this);
    }

    public void Save()
    {
        SeriesSave.Write(this);
    }

    public bool TryResume()
    {
        if (Session != null) return false;
        if (catalog == null || catalog.Count == 0) catalog = GameAssets.LoadCatalog();
        SeriesSession session;
        SeriesSaveState state;
        if (!SeriesSave.TryRead(catalog, out session, out state)) return false;
        Session = session;
        Install(state);
        string scene = SceneFor(Phase);
        if (scene == null)
        {
            Session = null;
            Phase = SavePhase.None;
            return false;
        }
        SceneManager.LoadScene(scene);
        return true;
    }

    void Install(SeriesSaveState state)
    {
        Phase = state.Phase;
        BattlePrepared = state.Phase == SavePhase.Battle;
        ResumeBlow = state.ResumeBlow;
        ResumePaused = state.ResumePaused;
        ResumeFast = state.ResumeFast;
        Fought = state.Phase == SavePhase.Battle ? state.Fought : null;
        FoughtPlayer = state.Phase == SavePhase.Battle ? state.FoughtPlayer : null;
        FoughtRival = state.Phase == SavePhase.Battle ? state.FoughtRival : null;
        MatchApplied = state.Phase == SavePhase.Result && state.Recap != null;
        Recap = state.Phase == SavePhase.Result ? state.Recap : null;
    }

    string SceneFor(SavePhase phase)
    {
        if (phase == SavePhase.Select) return SelectSceneName;
        if (phase == SavePhase.Battle) return BattleSceneName;
        if (phase == SavePhase.Result) return ResultSceneName;
        return null;
    }

    public void NotePlayback(int nextBlow, bool paused, bool fast)
    {
        ResumeBlow = nextBlow < 0 ? 0 : nextBlow;
        ResumePaused = paused;
        ResumeFast = fast;
        if (Phase == SavePhase.Battle) SeriesSave.Write(this);
    }

    public double Rng()
    {
        return random.NextDouble();
    }

    public void OpenSelect()
    {
        ClearMatch();
        BattlePrepared = false;
        if (catalog == null || catalog.Count == 0) catalog = GameAssets.LoadCatalog();
        Session = SeriesSession.NewSeries(catalog);
        Session.PrepareSelect(Rng);
        Phase = SavePhase.Select;
        SeriesSave.Write(this);
        SceneManager.LoadScene(SelectSceneName);
    }

    public void ContinueSelect()
    {
        if (Session == null)
        {
            OpenSelect();
            return;
        }
        ClearMatch();
        BattlePrepared = false;
        Session.PrepareSelect(Rng);
        Phase = SavePhase.Select;
        SeriesSave.Write(this);
        SceneManager.LoadScene(SelectSceneName);
    }

    public void OpenResult()
    {
        if (Recap == null)
        {
            OpenMenu();
            return;
        }
        Phase = SavePhase.Result;
        SeriesSave.Write(this);
        GameAudio.Find().Leave();
        SceneManager.LoadScene(ResultSceneName);
    }

    public void OpenMenu()
    {
        GameAudio.Find().Leave();
        ClearMatch();
        Session = null;
        BattlePrepared = false;
        Phase = SavePhase.None;
        SeriesSave.Delete();
        SceneManager.LoadScene(MenuSceneName);
    }

    public void BeginBattle()
    {
        if (BattlePrepared || Session == null || !Session.CanStart) return;
        ClearMatch();
        Session.StartBattle(Rng);
        BattlePrepared = true;
        Phase = SavePhase.Battle;
        SeriesSave.Write(this);
    }

    public void OpenBattle()
    {
        if (!BattlePrepared) BeginBattle();
        if (!BattlePrepared) return;
        SceneManager.LoadScene(BattleSceneName);
    }

    public void SetManualSpeed(int speed)
    {
        if (speed == 1 || speed == 2 || speed == 3 || speed == 5)
        {
            ManualSpeed = speed;
            SeriesSave.WriteSpeed(speed);
        }
    }

    public void EnsureFought()
    {
        if (Fought != null || Session == null) return;
        FoughtPlayer = CopyList(Session.PlayerBattle);
        FoughtRival = CopyList(Session.RivalBattle);
        Fought = MatchSimulator.Fight(FoughtPlayer, FoughtRival, Rng);
        ResumeBlow = 0;
        ResumePaused = false;
        ResumeFast = false;
    }

    public void FinishMatch()
    {
        if (MatchApplied || Fought == null || Session == null) return;
        CopyHp(FoughtPlayer, Session.PlayerBattle);
        CopyHp(FoughtRival, Session.RivalBattle);
        int gloryBefore = Session.Progress.PlayerTrophy;
        SeriesRules.Apply(Session.Progress, Fought.Winner);
        Recap = BuildRecap(Session.Progress.PlayerTrophy - gloryBefore);
        MatchApplied = true;
        Phase = SavePhase.Result;
        SeriesSave.Write(this);
    }

    public void RememberLog(string text)
    {
        if (Recap == null) return;
        Recap.Log = text ?? "";
        if (Phase == SavePhase.Result) SeriesSave.Write(this);
    }

    MatchRecap BuildRecap(int gloryGained)
    {
        var progress = Session.Progress;
        bool stayed = Fought.Winner != BattleWinner.Player;
        return new MatchRecap
        {
            Winner = Fought.Winner,
            SeriesOver = progress.SeriesOver,
            SeriesWins = progress.SeriesWinsP,
            MatchShown = stayed ? progress.GamesInSeries + 1 : progress.GamesInSeries,
            GloryGained = gloryGained,
            GloryTotal = progress.PlayerTrophy,
            CoinsPlayer = progress.CoinsForPlayer,
            CoinsRival = progress.CoinsForRival,
            Survivors = Living(Session.PlayerBattle),
            DeckSize = Session.PlayerBattle.Count,
            DamageDealt = LostHp(Session.RivalBattle),
            DamageTaken = LostHp(Session.PlayerBattle),
        };
    }

    static int Living(IList<BattleFighter> deck)
    {
        int count = 0;
        for (int i = 0; i < deck.Count; i++)
        {
            if (deck[i] != null && deck[i].CurrentHp > 0) count++;
        }
        return count;
    }

    static int LostHp(IList<BattleFighter> deck)
    {
        int sum = 0;
        for (int i = 0; i < deck.Count; i++)
        {
            var card = deck[i];
            if (card == null) continue;
            int max = card.Hp;
            if (card.MaxHp.HasValue && card.MaxHp.Value > max) max = card.MaxHp.Value;
            sum += Math.Max(0, max - card.CurrentHp);
        }
        return sum;
    }

    void ClearMatch()
    {
        Fought = null;
        FoughtPlayer = null;
        FoughtRival = null;
        MatchApplied = false;
        Recap = null;
        ResumeBlow = 0;
        ResumePaused = false;
        ResumeFast = false;
    }

    static List<BattleFighter> CopyList(IReadOnlyList<BattleFighter> source)
    {
        var copy = new List<BattleFighter>(source.Count);
        for (int i = 0; i < source.Count; i++) copy.Add(Copy(source[i]));
        return copy;
    }

    static void CopyHp(IReadOnlyList<BattleFighter> from, IList<BattleFighter> to)
    {
        int count = Math.Min(from.Count, to.Count);
        for (int i = 0; i < count; i++)
        {
            to[i].CurrentHp = from[i].CurrentHp;
            to[i].Alive = from[i].CurrentHp > 0;
        }
    }

    static BattleFighter Copy(BattleFighter src)
    {
        return new BattleFighter
        {
            Id = src.Id,
            Name = src.Name,
            Type = src.Type,
            Atk = src.Atk,
            Hp = src.Hp,
            MaxHp = src.MaxHp ?? src.Hp,
            CurrentHp = src.CurrentHp,
            Level = src.Level,
            Art = src.Art,
            ArtUrl = src.ArtUrl,
            Uid = src.Uid,
            StackCopies = src.StackCopies,
            StackStars = src.StackStars,
            Alive = src.Alive,
        };
    }
}

/// <summary>
/// What the result screen shows after one match. The series counters are already applied.
/// </summary>
public sealed class MatchRecap
{
    public BattleWinner Winner;
    public bool SeriesOver;
    public int SeriesWins;
    public int MatchShown;
    public int GloryGained;
    public int GloryTotal;
    public int CoinsPlayer;
    public int CoinsRival;
    public int Survivors;
    public int DeckSize;
    public int DamageDealt;
    public int DamageTaken;
    public string Log = "";
}
