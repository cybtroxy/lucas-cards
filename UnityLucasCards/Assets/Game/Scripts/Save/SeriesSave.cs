using System;
using System.Collections.Generic;
using LucasCards;
using UnityEngine;

public enum SavePhase
{
    None = 0,
    Select = 1,
    Battle = 2,
    Result = 3,
}

/// <summary>
/// What to write beside the series itself: which screen, the rolled match, and the result snapshot.
/// </summary>
public sealed class SeriesSaveState
{
    public SavePhase Phase;
    public int ResumeBlow;
    public bool ResumePaused;
    public bool ResumeFast;
    public MatchResult Fought;
    public List<BattleFighter> FoughtPlayer;
    public List<BattleFighter> FoughtRival;
    public MatchRecap Recap;
}

/// <summary>
/// Series in PlayerPrefs under the web session key, so it survives the app being closed.
/// Battle speed uses the web preference key. Language and audio keep their own keys.
/// </summary>
public static class SeriesSave
{
    public const string SessionKey = "lucas-cards.game-session";
    public const string SpeedKey = "lucasCardsBattleUiPrefs";

    public static void Write(GameFlow flow)
    {
        if (flow == null || flow.Session == null || flow.Phase == SavePhase.None) return;
        var state = new SeriesSaveState
        {
            Phase = flow.Phase,
            ResumeBlow = flow.ResumeBlow,
            ResumePaused = flow.ResumePaused,
            ResumeFast = flow.ResumeFast,
            Fought = flow.Phase == SavePhase.Battle ? flow.Fought : null,
            Recap = flow.Phase == SavePhase.Result ? flow.Recap : null,
        };
        PlayerPrefs.SetString(SessionKey, Encode(flow.Session, state));
        PlayerPrefs.Save();
    }

    public static void Delete()
    {
        PlayerPrefs.DeleteKey(SessionKey);
        PlayerPrefs.Save();
    }

    public static bool TryRead(IReadOnlyList<CardDefinition> catalog, out SeriesSession session, out SeriesSaveState state)
    {
        session = null;
        state = null;
        if (!PlayerPrefs.HasKey(SessionKey)) return false;
        if (!TryDecode(PlayerPrefs.GetString(SessionKey, ""), catalog, out session, out state))
        {
            Delete();
            return false;
        }
        return true;
    }

    public static int ReadSpeed()
    {
        if (!PlayerPrefs.HasKey(SpeedKey)) return 2;
        var pref = JsonUtility.FromJson<SpeedPref>(PlayerPrefs.GetString(SpeedKey, ""));
        if (pref == null) return 2;
        if (pref.battleAuto)
        {
            WriteSpeed(2);
            return 2;
        }
        if (pref.battleSpeed == 2 || pref.battleSpeed == 3 || pref.battleSpeed == 5) return pref.battleSpeed;
        return 1;
    }

    public static void WriteSpeed(int speed)
    {
        if (speed != 1 && speed != 2 && speed != 3 && speed != 5) return;
        var pref = new SpeedPref { combatZoom = 2, battleSpeed = speed, battleAuto = false };
        PlayerPrefs.SetString(SpeedKey, JsonUtility.ToJson(pref));
        PlayerPrefs.Save();
    }

    public static string Encode(SeriesSession session, SeriesSaveState state)
    {
        if (session == null || state == null) return "";
        var data = new SavedSeries { v = 1, phase = (int)state.Phase };
        var progress = session.Progress;
        data.seriesWinsP = progress.SeriesWinsP;
        data.gamesInSeries = progress.GamesInSeries;
        data.coinsForPlayer = progress.CoinsForPlayer;
        data.coinsForRival = progress.CoinsForRival;
        data.playerCoinsStart = progress.PlayerCoinsStart;
        data.rivalCoinsStart = progress.RivalCoinsStart;
        data.playerTrophy = progress.PlayerTrophy;
        data.rivalTrophy = progress.RivalTrophy;
        data.difficulty = session.Difficulty ?? "";
        data.shopRefreshSpent = session.ShopRefreshSpent;
        data.deck = EncodeDeck(session.Deck);
        data.shop = EncodeShop(session.Shop);
        data.lastDeck = EncodeSlots(session.PreviousDeck);
        data.lockedRival = EncodeSlots(progress.LockedRival);
        if (state.Phase == SavePhase.Battle)
        {
            data.player = EncodeFighters(session.PlayerBattle);
            data.rival = EncodeFighters(session.RivalBattle);
            data.resumeBlow = state.ResumeBlow;
            data.resumePaused = state.ResumePaused;
            data.resumeFast = state.ResumeFast;
            if (state.Fought != null)
            {
                data.winner = (int)state.Fought.Winner;
                data.rounds = state.Fought.Rounds;
                data.blows = EncodeBlows(state.Fought.Blows);
            }
        }
        if (state.Phase == SavePhase.Result && state.Recap != null)
            data.recap = EncodeRecap(state.Recap);
        return JsonUtility.ToJson(data);
    }

    public static bool TryDecode(string json, IReadOnlyList<CardDefinition> catalog, out SeriesSession session, out SeriesSaveState state)
    {
        session = null;
        state = null;
        if (string.IsNullOrEmpty(json) || catalog == null || catalog.Count == 0) return false;
        SavedSeries data;
        try
        {
            data = JsonUtility.FromJson<SavedSeries>(json);
        }
        catch (Exception)
        {
            return false;
        }
        if (data == null || data.v != 1) return false;
        var phase = PhaseOf(data.phase);
        if (phase == SavePhase.None) return false;

        session = SeriesSession.NewSeries(catalog);
        var progress = session.Progress;
        progress.SeriesWinsP = NonNegative(data.seriesWinsP);
        progress.GamesInSeries = NonNegative(data.gamesInSeries);
        progress.CoinsForPlayer = NonNegative(data.coinsForPlayer);
        progress.CoinsForRival = NonNegative(data.coinsForRival);
        progress.PlayerCoinsStart = NonNegative(data.playerCoinsStart);
        progress.RivalCoinsStart = NonNegative(data.rivalCoinsStart);
        progress.PlayerTrophy = NonNegative(data.playerTrophy);
        progress.RivalTrophy = NonNegative(data.rivalTrophy);
        CopyLocked(progress.LockedRival, data.lockedRival);
        var byId = CardCatalog.Index(catalog);
        CopyDeck(session.Deck, data.deck, byId);
        CopyShop(session.Shop, data.shop, byId);

        var player = phase == SavePhase.Battle ? ReadFighters(data.player) : null;
        var rival = phase == SavePhase.Battle ? ReadFighters(data.rival) : null;
        if (phase == SavePhase.Battle && (player == null || rival == null || player.Count < 1 || rival.Count < 1))
        {
            phase = SavePhase.Select;
            player = null;
            rival = null;
        }
        session.RestoreCarry(ReadSlots(data.lastDeck), data.shopRefreshSpent, CleanDifficulty(data.difficulty), player, rival);

        state = new SeriesSaveState { Phase = phase };
        if (phase == SavePhase.Battle && data.blows != null && data.blows.Count > 0)
        {
            var blows = ReadBlows(data.blows);
            state.Fought = new MatchResult
            {
                Winner = WinnerOf(data.winner),
                Rounds = data.rounds < 1 ? 1 : data.rounds,
                Blows = blows,
            };
            state.FoughtPlayer = CloneAndApply(player, blows, true);
            state.FoughtRival = CloneAndApply(rival, blows, false);
            int resume = data.resumeBlow;
            if (resume < 0) resume = 0;
            if (resume > blows.Count) resume = blows.Count;
            state.ResumeBlow = resume;
            state.ResumePaused = data.resumePaused;
            state.ResumeFast = data.resumeFast;
        }
        if (phase == SavePhase.Result)
        {
            state.Recap = ReadRecap(data.recap);
            if (state.Recap == null)
            {
                state.Phase = SavePhase.Select;
                return true;
            }
        }
        return true;
    }

    static SavePhase PhaseOf(int phase)
    {
        if (phase == (int)SavePhase.Select) return SavePhase.Select;
        if (phase == (int)SavePhase.Battle) return SavePhase.Battle;
        if (phase == (int)SavePhase.Result) return SavePhase.Result;
        return SavePhase.None;
    }

    static int NonNegative(int value)
    {
        return value < 0 ? 0 : value;
    }

    static string CleanDifficulty(string value)
    {
        if (value == "easy" || value == "normal" || value == "hard") return value;
        return "";
    }

    static BattleWinner WinnerOf(int value)
    {
        if (value == (int)BattleWinner.Rival) return BattleWinner.Rival;
        if (value == (int)BattleWinner.Draw) return BattleWinner.Draw;
        return BattleWinner.Player;
    }

    static List<SavedSlot> EncodeDeck(List<DeckSlot> deck)
    {
        var list = new List<SavedSlot>();
        if (deck == null) return list;
        for (int i = 0; i < deck.Count; i++)
        {
            var slot = deck[i];
            if (slot == null) continue;
            list.Add(new SavedSlot
            {
                uid = slot.Uid ?? "",
                id = slot.Filled ? slot.Id : "",
                copies = slot.Filled ? slot.Copies : 0,
                empty = !slot.Filled,
            });
        }
        return list;
    }

    static List<SavedOffer> EncodeShop(List<ShopOffer> shop)
    {
        var list = new List<SavedOffer>();
        if (shop == null) return list;
        for (int i = 0; i < shop.Count; i++)
        {
            var offer = shop[i];
            if (offer == null) continue;
            list.Add(new SavedOffer
            {
                slotUid = offer.SlotUid ?? "",
                cardId = offer.Card != null ? offer.Card.Id : "",
            });
        }
        return list;
    }

    static List<SavedSlot> EncodeSlots(IReadOnlyList<PersistedSlot> slots)
    {
        var list = new List<SavedSlot>();
        if (slots == null) return list;
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot == null || string.IsNullOrEmpty(slot.Id) || slot.Copies < 1) continue;
            list.Add(new SavedSlot { id = slot.Id, copies = slot.Copies });
        }
        return list;
    }

    static List<SavedFighter> EncodeFighters(IReadOnlyList<BattleFighter> deck)
    {
        var list = new List<SavedFighter>();
        if (deck == null) return list;
        for (int i = 0; i < deck.Count; i++)
        {
            var card = deck[i];
            if (card == null || string.IsNullOrEmpty(card.Id)) continue;
            int max = card.MaxHp ?? card.Hp;
            list.Add(new SavedFighter
            {
                id = card.Id,
                name = card.Name ?? "",
                type = card.Type ?? "",
                atk = card.Atk,
                hp = card.Hp,
                maxHp = max,
                currentHp = card.CurrentHp,
                level = card.Level,
                art = card.Art ?? "",
                artUrl = card.ArtUrl ?? "",
                uid = card.Uid ?? "",
                stackCopies = card.StackCopies,
                stackStars = card.StackStars,
            });
        }
        return list;
    }

    static List<SavedBlow> EncodeBlows(List<RoundBlow> blows)
    {
        var list = new List<SavedBlow>();
        if (blows == null) return list;
        for (int i = 0; i < blows.Count; i++)
        {
            var blow = blows[i];
            if (blow == null) continue;
            list.Add(new SavedBlow
            {
                round = blow.Round,
                playerIndex = blow.PlayerIndex,
                rivalIndex = blow.RivalIndex,
                damageToRival = blow.DamageToRival,
                damageToPlayer = blow.DamageToPlayer,
                playerAttackLabel = blow.PlayerAttackLabel ?? "",
                rivalAttackLabel = blow.RivalAttackLabel ?? "",
                playerDown = blow.PlayerDown,
                rivalDown = blow.RivalDown,
            });
        }
        return list;
    }

    static SavedRecap EncodeRecap(MatchRecap recap)
    {
        return new SavedRecap
        {
            winner = (int)recap.Winner,
            seriesOver = recap.SeriesOver,
            seriesWins = recap.SeriesWins,
            matchShown = recap.MatchShown,
            gloryGained = recap.GloryGained,
            gloryTotal = recap.GloryTotal,
            coinsPlayer = recap.CoinsPlayer,
            coinsRival = recap.CoinsRival,
            survivors = recap.Survivors,
            deckSize = recap.DeckSize,
            damageDealt = recap.DamageDealt,
            damageTaken = recap.DamageTaken,
            log = recap.Log ?? "",
        };
    }

    static void CopyLocked(List<PersistedSlot> target, List<SavedSlot> saved)
    {
        target.Clear();
        var slots = ReadSlots(saved);
        for (int i = 0; i < slots.Count; i++) target.Add(slots[i]);
    }

    static List<PersistedSlot> ReadSlots(List<SavedSlot> saved)
    {
        var list = new List<PersistedSlot>();
        if (saved == null) return list;
        for (int i = 0; i < saved.Count; i++)
        {
            var slot = saved[i];
            if (slot == null || string.IsNullOrEmpty(slot.id) || slot.copies < 1) continue;
            int copies = slot.copies;
            if (copies > GameRules.MaxCopiesPerSlot) copies = GameRules.MaxCopiesPerSlot;
            list.Add(new PersistedSlot(slot.id, copies));
        }
        return list;
    }

    static void CopyDeck(List<DeckSlot> target, List<SavedSlot> saved, Dictionary<string, CardDefinition> byId)
    {
        target.Clear();
        if (saved == null) return;
        for (int i = 0; i < saved.Count; i++)
        {
            var slot = saved[i];
            if (slot == null) continue;
            string uid = string.IsNullOrEmpty(slot.uid) ? GameRules.NewUid("d") : slot.uid;
            bool known = !slot.empty && !string.IsNullOrEmpty(slot.id) && slot.copies >= 1 && byId.ContainsKey(slot.id);
            if (!known)
            {
                target.Add(new DeckSlot { Uid = uid, Empty = true });
                continue;
            }
            int copies = slot.copies;
            if (copies > GameRules.MaxCopiesPerSlot) copies = GameRules.MaxCopiesPerSlot;
            target.Add(new DeckSlot { Uid = uid, Id = slot.id, Copies = copies, Empty = false });
        }
    }

    static void CopyShop(List<ShopOffer> target, List<SavedOffer> saved, Dictionary<string, CardDefinition> byId)
    {
        target.Clear();
        if (saved == null) return;
        for (int i = 0; i < saved.Count; i++)
        {
            var offer = saved[i];
            if (offer == null) continue;
            CardDefinition card = null;
            if (!string.IsNullOrEmpty(offer.cardId))
            {
                CardDefinition found;
                if (byId.TryGetValue(offer.cardId, out found)) card = found.Clone();
            }
            target.Add(new ShopOffer
            {
                SlotUid = string.IsNullOrEmpty(offer.slotUid) ? GameRules.NewUid("s") : offer.slotUid,
                Card = card,
            });
        }
    }

    static List<BattleFighter> ReadFighters(List<SavedFighter> saved)
    {
        var list = new List<BattleFighter>();
        if (saved == null) return list;
        for (int i = 0; i < saved.Count; i++)
        {
            var raw = saved[i];
            if (raw == null || string.IsNullOrEmpty(raw.id)) continue;
            int hp = raw.hp < 1 ? 1 : raw.hp;
            int max = raw.maxHp < 1 ? hp : raw.maxHp;
            int current = raw.currentHp < 0 ? 0 : raw.currentHp;
            if (current > max) current = max;
            int stars = raw.stackStars;
            if (stars < 0) stars = 0;
            if (stars > 3) stars = 3;
            list.Add(new BattleFighter
            {
                Id = raw.id,
                Name = string.IsNullOrEmpty(raw.name) ? raw.id : raw.name,
                Type = raw.type ?? "",
                Atk = raw.atk < 1 ? 1 : raw.atk,
                Hp = hp,
                MaxHp = max,
                CurrentHp = current,
                Level = raw.level,
                Art = raw.art ?? "",
                ArtUrl = raw.artUrl ?? "",
                Uid = string.IsNullOrEmpty(raw.uid) ? raw.id : raw.uid,
                StackCopies = raw.stackCopies < 1 ? 1 : raw.stackCopies,
                StackStars = stars,
                Alive = current > 0,
            });
        }
        return list;
    }

    static List<RoundBlow> ReadBlows(List<SavedBlow> saved)
    {
        var list = new List<RoundBlow>();
        if (saved == null) return list;
        for (int i = 0; i < saved.Count; i++)
        {
            var raw = saved[i];
            if (raw == null) continue;
            list.Add(new RoundBlow
            {
                Round = raw.round < 1 ? 1 : raw.round,
                PlayerIndex = raw.playerIndex,
                RivalIndex = raw.rivalIndex,
                DamageToRival = raw.damageToRival < 0 ? 0 : raw.damageToRival,
                DamageToPlayer = raw.damageToPlayer < 0 ? 0 : raw.damageToPlayer,
                PlayerAttackLabel = raw.playerAttackLabel ?? "",
                RivalAttackLabel = raw.rivalAttackLabel ?? "",
                PlayerDown = raw.playerDown,
                RivalDown = raw.rivalDown,
            });
        }
        return list;
    }

    static MatchRecap ReadRecap(SavedRecap saved)
    {
        if (saved == null) return null;
        if (saved.winner != (int)BattleWinner.Player
            && saved.winner != (int)BattleWinner.Rival
            && saved.winner != (int)BattleWinner.Draw)
            return null;
        return new MatchRecap
        {
            Winner = WinnerOf(saved.winner),
            SeriesOver = saved.seriesOver,
            SeriesWins = saved.seriesWins,
            MatchShown = saved.matchShown,
            GloryGained = saved.gloryGained,
            GloryTotal = saved.gloryTotal,
            CoinsPlayer = saved.coinsPlayer,
            CoinsRival = saved.coinsRival,
            Survivors = saved.survivors,
            DeckSize = saved.deckSize,
            DamageDealt = saved.damageDealt,
            DamageTaken = saved.damageTaken,
            Log = saved.log ?? "",
        };
    }

    static List<BattleFighter> CloneAndApply(List<BattleFighter> source, List<RoundBlow> blows, bool playerSide)
    {
        var copy = new List<BattleFighter>(source.Count);
        for (int i = 0; i < source.Count; i++) copy.Add(Clone(source[i]));
        for (int i = 0; i < blows.Count; i++)
        {
            var blow = blows[i];
            int index = playerSide ? blow.PlayerIndex : blow.RivalIndex;
            int damage = playerSide ? blow.DamageToPlayer : blow.DamageToRival;
            if (index < 0 || index >= copy.Count) continue;
            var card = copy[index];
            card.CurrentHp = Math.Max(0, card.CurrentHp - damage);
            card.Alive = card.CurrentHp > 0;
        }
        return copy;
    }

    static BattleFighter Clone(BattleFighter src)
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

    [Serializable]
    sealed class SpeedPref
    {
        public int combatZoom = 2;
        public int battleSpeed = 2;
        public bool battleAuto;
    }

    [Serializable]
    sealed class SavedSeries
    {
        public int v;
        public int phase;
        public int seriesWinsP;
        public int gamesInSeries;
        public int coinsForPlayer;
        public int coinsForRival;
        public int playerCoinsStart;
        public int rivalCoinsStart;
        public int playerTrophy;
        public int rivalTrophy;
        public string difficulty;
        public int shopRefreshSpent;
        public List<SavedSlot> deck;
        public List<SavedOffer> shop;
        public List<SavedSlot> lastDeck;
        public List<SavedSlot> lockedRival;
        public List<SavedFighter> player;
        public List<SavedFighter> rival;
        public int resumeBlow;
        public bool resumePaused;
        public bool resumeFast;
        public int winner;
        public int rounds;
        public List<SavedBlow> blows;
        public SavedRecap recap;
    }

    [Serializable]
    sealed class SavedSlot
    {
        public string uid;
        public string id;
        public int copies;
        public bool empty;
    }

    [Serializable]
    sealed class SavedOffer
    {
        public string slotUid;
        public string cardId;
    }

    [Serializable]
    sealed class SavedFighter
    {
        public string id;
        public string name;
        public string type;
        public int atk;
        public int hp;
        public int maxHp;
        public int currentHp;
        public int level;
        public string art;
        public string artUrl;
        public string uid;
        public int stackCopies;
        public int stackStars;
    }

    [Serializable]
    sealed class SavedBlow
    {
        public int round;
        public int playerIndex;
        public int rivalIndex;
        public int damageToRival;
        public int damageToPlayer;
        public string playerAttackLabel;
        public string rivalAttackLabel;
        public bool playerDown;
        public bool rivalDown;
    }

    [Serializable]
    sealed class SavedRecap
    {
        public int winner;
        public bool seriesOver;
        public int seriesWins;
        public int matchShown;
        public int gloryGained;
        public int gloryTotal;
        public int coinsPlayer;
        public int coinsRival;
        public int survivors;
        public int deckSize;
        public int damageDealt;
        public int damageTaken;
        public string log;
    }
}
