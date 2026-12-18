using System;
using System.Collections.Generic;

namespace LucasCards
{
    public sealed class SeriesState
    {
        public int SeriesWinsP;
        public int GamesInSeries;
        public int CoinsForPlayer = GameRules.InitialCoins;
        public int CoinsForRival = GameRules.InitialCoins;
        public int PlayerCoinsStart = GameRules.InitialCoins;
        public int RivalCoinsStart = GameRules.InitialCoins;
        public int PlayerTrophy;
        public int RivalTrophy;
        public readonly List<PersistedSlot> LockedRival = new List<PersistedSlot>();

        public bool SeriesOver => SeriesWinsP >= GameRules.SeriesWinsToClinch;
        public int MatchNumber => GamesInSeries + 1;
    }

    public static class SeriesRules
    {
        public static void Apply(SeriesState state, BattleWinner winner)
        {
            bool stayed = winner != BattleWinner.Player;
            if (!stayed)
            {
                state.GamesInSeries++;
                state.SeriesWinsP++;
                state.LockedRival.Clear();
            }
            var coins = GameRules.CoinsAfterMatch(state.PlayerCoinsStart, state.RivalCoinsStart, winner);
            var floored = GameRules.EnsureMinCoins(coins.Player, coins.Rival);
            state.CoinsForPlayer = floored.Player;
            state.CoinsForRival = floored.Rival;
            var glory = GameRules.AwardGlory(winner, state.SeriesWinsP);
            state.PlayerTrophy += glory.Player;
            state.RivalTrophy += glory.Rival;
        }
    }

    /// <summary>
    /// One series: shop, rival lock, and the match that follows. No scene and no waits.
    /// </summary>
    public sealed class SeriesSession
    {
        readonly Dictionary<string, CardDefinition> byId;
        readonly List<PersistedSlot> lastDeck = new List<PersistedSlot>();

        public IReadOnlyList<CardDefinition> Catalog { get; }
        public SeriesState Progress { get; }
        public List<DeckSlot> Deck { get; } = new List<DeckSlot>();
        public List<ShopOffer> Shop { get; } = new List<ShopOffer>();
        public List<BattleFighter> PlayerBattle { get; private set; } = new List<BattleFighter>();
        public List<BattleFighter> RivalBattle { get; private set; } = new List<BattleFighter>();
        public int ShopRefreshSpent { get; private set; }
        public string Difficulty { get; private set; } = "";
        public IReadOnlyList<PersistedSlot> PreviousDeck => lastDeck;

        public int ShopCoinsLeft => Math.Max(0, Progress.PlayerCoinsStart - ShopRefreshSpent);
        public int MatchNumber => Progress.MatchNumber;
        public int MaxSlots => GameRules.MaxSlotsForMatch(MatchNumber);

        SeriesSession(IReadOnlyList<CardDefinition> catalog)
        {
            Catalog = catalog;
            byId = CardCatalog.Index(catalog);
            Progress = new SeriesState();
        }

        public static SeriesSession NewSeries(IReadOnlyList<CardDefinition> catalog)
        {
            return new SeriesSession(catalog);
        }

        /// <summary>
        /// Puts a saved series back. Null battle lists leave the empty decks in place.
        /// </summary>
        public void RestoreCarry(
            IList<PersistedSlot> previousDeck,
            int shopRefreshSpent,
            string difficulty,
            List<BattleFighter> playerBattle,
            List<BattleFighter> rivalBattle)
        {
            lastDeck.Clear();
            if (previousDeck != null)
            {
                for (int i = 0; i < previousDeck.Count; i++)
                {
                    var slot = previousDeck[i];
                    if (slot == null || string.IsNullOrEmpty(slot.Id) || slot.Copies < 1) continue;
                    lastDeck.Add(new PersistedSlot(slot.Id, slot.Copies));
                }
            }
            ShopRefreshSpent = shopRefreshSpent < 0 ? 0 : shopRefreshSpent;
            Difficulty = difficulty ?? "";
            if (playerBattle != null) PlayerBattle = playerBattle;
            if (rivalBattle != null) RivalBattle = rivalBattle;
        }

        public void PrepareSelect(Func<double> rng)
        {
            Progress.PlayerCoinsStart = Progress.CoinsForPlayer;
            var roll = GameRules.RivalBudget(Progress.PlayerCoinsStart, rng);
            Progress.RivalCoinsStart = roll.Budget;
            Difficulty = roll.Tier;
            ShopRefreshSpent = 0;
            Deck.Clear();
            for (int i = 0; i < lastDeck.Count; i++)
            {
                Deck.Add(new DeckSlot
                {
                    Uid = GameRules.NewUid("d"),
                    Id = lastDeck[i].Id,
                    Copies = lastDeck[i].Copies,
                });
            }
            Shop.Clear();
            Shop.AddRange(GameRules.FillShop(Catalog, MatchNumber, rng));
        }

        public bool TryTake(string slotUid)
        {
            var offer = FindOffer(slotUid);
            if (offer == null || offer.Card == null || !CanAdd(offer.Card)) return false;
            var card = offer.Card;
            int merge = MergeIndex(card.Id);
            if (merge >= 0)
            {
                offer.Card = null;
                Deck[merge].Copies++;
                return true;
            }
            int empty = EmptyIndex();
            if (empty >= 0)
            {
                offer.Card = null;
                Deck[empty].Id = card.Id;
                Deck[empty].Copies = 1;
                Deck[empty].Empty = false;
                return true;
            }
            if (Deck.Count < MaxSlots)
            {
                offer.Card = null;
                Deck.Add(new DeckSlot { Uid = GameRules.NewUid("d"), Id = card.Id, Copies = 1 });
                return true;
            }
            return false;
        }

        public int RemoveSlot(string slotUid)
        {
            for (int i = 0; i < Deck.Count; i++)
            {
                if (Deck[i].Uid != slotUid || !Deck[i].Filled) continue;
                int refund = GameRules.RefundForRemovedSlot(Deck[i].Copies);
                Progress.PlayerCoinsStart += refund;
                Deck[i].Id = null;
                Deck[i].Copies = 0;
                Deck[i].Empty = true;
                return refund;
            }
            return 0;
        }

        public void Reorder(int from, int to)
        {
            if (from == to || from < 0 || to < 0 || from >= Deck.Count || to >= Deck.Count) return;
            var slot = Deck[from];
            Deck.RemoveAt(from);
            Deck.Insert(to, slot);
        }

        public bool TryRefresh(Func<double> rng)
        {
            if (ShopCoinsLeft < GameRules.ShopRefreshCost) return false;
            ShopRefreshSpent += GameRules.ShopRefreshCost;
            Shop.Clear();
            Shop.AddRange(GameRules.FillShop(Catalog, MatchNumber, rng));
            return true;
        }

        public bool CanStart
        {
            get
            {
                int filled = FilledCount();
                return filled >= GameRules.MinDeck
                    && filled <= MaxSlots
                    && ShopRefreshSpent <= Progress.PlayerCoinsStart;
            }
        }

        public void StartBattle(Func<double> rng)
        {
            if (!CanStart) return;
            Progress.PlayerCoinsStart = Math.Max(0, Progress.PlayerCoinsStart - ShopRefreshSpent);
            ShopRefreshSpent = 0;
            lastDeck.Clear();
            for (int i = 0; i < Deck.Count; i++)
            {
                if (Deck[i].Filled) lastDeck.Add(new PersistedSlot(Deck[i].Id, Deck[i].Copies));
            }
            PlayerBattle = Build(lastDeck);
            var locked = new List<PersistedSlot>();
            for (int i = 0; i < Progress.LockedRival.Count; i++)
            {
                if (Progress.LockedRival[i].Copies >= 1) locked.Add(Progress.LockedRival[i]);
            }
            if (locked.Count >= GameRules.MinDeck)
            {
                RivalBattle = Build(locked);
                return;
            }
            var picked = RivalDeckSelection.Simulate(Progress.RivalCoinsStart, MatchNumber, Catalog, rng);
            var built = Build(picked.Slots);
            RivalBattle = CombatRules.OrderColumnAgainstOpponent(
                built,
                PlayerBattle,
                fighter => fighter.Atk,
                fighter => fighter.Hp,
                fighter => fighter.Type);
            Progress.LockedRival.Clear();
            for (int i = 0; i < RivalBattle.Count; i++)
            {
                Progress.LockedRival.Add(new PersistedSlot(RivalBattle[i].Id, Math.Max(1, RivalBattle[i].StackCopies)));
            }
        }

        public MatchResult Fight(Func<double> rng)
        {
            var result = MatchSimulator.Fight(PlayerBattle, RivalBattle, rng);
            SeriesRules.Apply(Progress, result.Winner);
            return result;
        }

        List<BattleFighter> Build(IReadOnlyList<PersistedSlot> slots)
        {
            var fighters = new List<BattleFighter>(slots.Count);
            for (int i = 0; i < slots.Count; i++)
            {
                CardDefinition card;
                if (!byId.TryGetValue(slots[i].Id, out card))
                    throw new InvalidOperationException("Unknown card " + slots[i].Id);
                fighters.Add(BattleFighter.FromCard(card, slots[i].Copies, card.Id + "-" + (i + 1)));
            }
            return fighters;
        }

        bool CanAdd(CardDefinition card)
        {
            if (MergeIndex(card.Id) >= 0) return true;
            if (EmptyIndex() >= 0) return true;
            return Deck.Count < MaxSlots;
        }

        int MergeIndex(string id)
        {
            for (int i = 0; i < Deck.Count; i++)
            {
                if (Deck[i].Filled && Deck[i].Id == id && Deck[i].Copies < GameRules.MaxCopiesPerSlot) return i;
            }
            return -1;
        }

        int EmptyIndex()
        {
            for (int i = 0; i < Deck.Count; i++)
            {
                if (!Deck[i].Filled) return i;
            }
            return -1;
        }

        int FilledCount()
        {
            int n = 0;
            for (int i = 0; i < Deck.Count; i++)
            {
                if (Deck[i].Filled) n++;
            }
            return n;
        }

        ShopOffer FindOffer(string slotUid)
        {
            for (int i = 0; i < Shop.Count; i++)
            {
                if (Shop[i].SlotUid == slotUid) return Shop[i];
            }
            return null;
        }
    }
}
