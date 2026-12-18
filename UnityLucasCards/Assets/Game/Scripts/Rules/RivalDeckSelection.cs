using System;
using System.Collections.Generic;

namespace LucasCards
{
    public sealed class RivalTraceStep
    {
        public int StepIndex;
        public int RoundIndex;
        public string Kind;
        public int CoinsLeft;
        public int ShopRefreshCoinsSpent;
        public int TargetSlotRows;
        public int MaxSlotRows;
        public int DeckSlotRows;
        public string DeckSummary;
        public string ShopSummary;
    }

    public sealed class RivalSelectionResult
    {
        public List<PersistedSlot> Slots = new List<PersistedSlot>();
        public List<RivalTraceStep> Trace = new List<RivalTraceStep>();
        public int TargetSlotRows;
        public int MaxSlotRows;
        public bool UsedFallback;
    }

    public sealed class RivalBalanceRow
    {
        public int PartidaNumber;
        public int MaxSlots;
        public string DeckSummary;
        public int TraceStepCount;
        public bool UsedFallback;
    }

    /// <summary>
    /// Rival shops with the same rules as the player: free cards, stacks to 4, refresh costs 5.
    /// </summary>
    public static class RivalDeckSelection
    {
        public static string Summarize(IReadOnlyList<PersistedSlot> slots)
        {
            if (slots == null || slots.Count == 0) return "—";
            var parts = new string[slots.Count];
            for (int i = 0; i < slots.Count; i++) parts[i] = slots[i].Id + "×" + slots[i].Copies;
            return string.Join(", ", parts);
        }

        public static RivalSelectionResult Simulate(
            int rivalCoinBudget,
            int partidaNumber,
            IReadOnlyList<CardDefinition> catalog,
            Func<double> rng)
        {
            int maxSlots = GameRules.MaxSlotsForMatch(partidaNumber);
            var trace = new List<RivalTraceStep>();
            int stepIndex = 0;
            var deck = new List<DeckSlot>();
            int spent = 0;
            int roundIndex = 0;
            var shop = GameRules.FillShop(catalog, partidaNumber, rng);

            Push(trace, ref stepIndex, roundIndex, "start", rivalCoinBudget, spent, maxSlots, deck, shop);
            Push(trace, ref stepIndex, roundIndex, "shop_filled", rivalCoinBudget, spent, maxSlots, deck, shop);

            int steps = 0;
            bool doneFilling = false;
            while (steps < 200)
            {
                var addable = AddableOffers(shop, deck, maxSlots);
                if (addable.Count > 0)
                {
                    var pool = addable;
                    if (deck.Count >= maxSlots)
                    {
                        var merges = new List<string>();
                        for (int i = 0; i < addable.Count; i++)
                        {
                            var offer = FindOffer(shop, addable[i]);
                            if (offer != null && offer.Card != null && HasId(deck, offer.Card.Id)) merges.Add(addable[i]);
                        }
                        if (merges.Count > 0) pool = merges;
                        else addable.Clear();
                    }
                    if (addable.Count > 0)
                    {
                        string pickUid = pool[(int)Math.Floor(rng() * pool.Count)];
                        if (TryAdd(deck, shop, pickUid, maxSlots))
                        {
                            steps++;
                            Push(trace, ref stepIndex, roundIndex, "after_pick", rivalCoinBudget, spent, maxSlots, deck, shop);
                            if (deck.Count >= maxSlots) doneFilling = true;
                            continue;
                        }
                    }
                }

                if (rivalCoinBudget - spent >= GameRules.ShopRefreshCost)
                {
                    spent += GameRules.ShopRefreshCost;
                    shop = GameRules.FillShop(catalog, partidaNumber, rng);
                    roundIndex++;
                    steps++;
                    Push(trace, ref stepIndex, roundIndex, "after_refresh", rivalCoinBudget, spent, maxSlots, deck, shop);
                    Push(trace, ref stepIndex, roundIndex, "shop_filled", rivalCoinBudget, spent, maxSlots, deck, shop);
                    continue;
                }

                if (doneFilling || deck.Count >= GameRules.MinDeck) break;
                break;
            }

            bool usedFallback = false;
            if (deck.Count < GameRules.MinDeck)
            {
                usedFallback = true;
                var flat = GameRules.PickRivalDeckBase(
                    Math.Max(rivalCoinBudget, GameRules.MinCoins * 3),
                    partidaNumber,
                    catalog,
                    rng);
                deck.Clear();
                deck.AddRange(FlatToSlots(flat));
                Push(trace, ref stepIndex, roundIndex, "fallback_flat_deck", rivalCoinBudget, spent, maxSlots, deck, shop);
            }

            Pad(deck, catalog, maxSlots, rng);
            Push(trace, ref stepIndex, roundIndex, "done", rivalCoinBudget, spent, maxSlots, deck, shop);

            var result = new RivalSelectionResult
            {
                TargetSlotRows = maxSlots,
                MaxSlotRows = maxSlots,
                UsedFallback = usedFallback,
                Trace = trace,
            };
            for (int i = 0; i < deck.Count; i++) result.Slots.Add(new PersistedSlot(deck[i].Id, deck[i].Copies));
            return result;
        }

        public static List<RivalBalanceRow> SampleBalance(
            IReadOnlyList<CardDefinition> catalog,
            Func<double> rng,
            int rivalBudget,
            int[] partidas)
        {
            var rows = new List<RivalBalanceRow>(partidas.Length);
            for (int i = 0; i < partidas.Length; i++)
            {
                var result = Simulate(rivalBudget, partidas[i], catalog, rng);
                rows.Add(new RivalBalanceRow
                {
                    PartidaNumber = partidas[i],
                    MaxSlots = result.MaxSlotRows,
                    DeckSummary = Summarize(result.Slots),
                    TraceStepCount = result.Trace.Count,
                    UsedFallback = result.UsedFallback,
                });
            }
            return rows;
        }

        static void Pad(List<DeckSlot> deck, IReadOnlyList<CardDefinition> catalog, int maxSlots, Func<double> rng)
        {
            if (deck.Count >= maxSlots || catalog.Count == 0) return;
            var pool = new List<CardDefinition>(catalog);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = (int)Math.Floor(rng() * (i + 1));
                var swap = pool[i];
                pool[i] = pool[j];
                pool[j] = swap;
            }
            int cursor = 0;
            while (deck.Count < maxSlots && cursor < pool.Count * 2)
            {
                CardDefinition unused = null;
                for (int i = 0; i < pool.Count; i++)
                {
                    if (!HasId(deck, pool[i].Id))
                    {
                        unused = pool[i];
                        break;
                    }
                }
                var pick = unused ?? pool[cursor % pool.Count];
                cursor++;
                if (pick == null) break;
                deck.Add(new DeckSlot { Uid = GameRules.NewUid("d"), Id = pick.Id, Copies = 1 });
            }
        }

        static List<DeckSlot> FlatToSlots(List<CardDefinition> cards)
        {
            var counts = new Dictionary<string, int>();
            var order = new List<string>();
            for (int i = 0; i < cards.Count; i++)
            {
                string id = cards[i].Id;
                if (!counts.ContainsKey(id))
                {
                    counts[id] = 0;
                    order.Add(id);
                }
                counts[id]++;
            }
            var slots = new List<DeckSlot>();
            for (int i = 0; i < order.Count; i++)
            {
                int left = counts[order[i]];
                while (left > 0)
                {
                    int copies = Math.Min(GameRules.MaxCopiesPerSlot, left);
                    slots.Add(new DeckSlot { Uid = GameRules.NewUid("d"), Id = order[i], Copies = copies });
                    left -= copies;
                }
            }
            return slots;
        }

        static bool TryAdd(List<DeckSlot> deck, List<ShopOffer> shop, string slotUid, int maxSlots)
        {
            var offer = FindOffer(shop, slotUid);
            if (offer == null || offer.Card == null) return false;
            if (!CanAdd(deck, offer.Card, maxSlots)) return false;
            int merge = -1;
            for (int i = 0; i < deck.Count; i++)
            {
                if (deck[i].Id == offer.Card.Id && deck[i].Copies < GameRules.MaxCopiesPerSlot)
                {
                    merge = i;
                    break;
                }
            }
            string id = offer.Card.Id;
            if (merge >= 0)
            {
                offer.Card = null;
                deck[merge].Copies++;
                return true;
            }
            if (deck.Count < maxSlots)
            {
                offer.Card = null;
                deck.Add(new DeckSlot { Uid = GameRules.NewUid("d"), Id = id, Copies = 1 });
                return true;
            }
            return false;
        }

        static bool CanAdd(List<DeckSlot> deck, CardDefinition card, int maxSlots)
        {
            for (int i = 0; i < deck.Count; i++)
            {
                if (deck[i].Id == card.Id && deck[i].Copies < GameRules.MaxCopiesPerSlot) return true;
            }
            return deck.Count < maxSlots;
        }

        static List<string> AddableOffers(List<ShopOffer> shop, List<DeckSlot> deck, int maxSlots)
        {
            var uids = new List<string>();
            for (int i = 0; i < shop.Count; i++)
            {
                if (shop[i].Card != null && CanAdd(deck, shop[i].Card, maxSlots)) uids.Add(shop[i].SlotUid);
            }
            return uids;
        }

        static ShopOffer FindOffer(List<ShopOffer> shop, string slotUid)
        {
            for (int i = 0; i < shop.Count; i++)
            {
                if (shop[i].SlotUid == slotUid) return shop[i];
            }
            return null;
        }

        static bool HasId(List<DeckSlot> deck, string id)
        {
            for (int i = 0; i < deck.Count; i++)
            {
                if (deck[i].Id == id) return true;
            }
            return false;
        }

        static void Push(
            List<RivalTraceStep> trace,
            ref int stepIndex,
            int roundIndex,
            string kind,
            int budget,
            int spent,
            int maxSlots,
            List<DeckSlot> deck,
            List<ShopOffer> shop)
        {
            var filled = new List<PersistedSlot>(deck.Count);
            for (int i = 0; i < deck.Count; i++) filled.Add(new PersistedSlot(deck[i].Id, deck[i].Copies));
            trace.Add(new RivalTraceStep
            {
                StepIndex = stepIndex++,
                RoundIndex = roundIndex,
                Kind = kind,
                CoinsLeft = Math.Max(0, budget - spent),
                ShopRefreshCoinsSpent = spent,
                TargetSlotRows = maxSlots,
                MaxSlotRows = maxSlots,
                DeckSlotRows = deck.Count,
                DeckSummary = Summarize(filled),
                ShopSummary = ShopSummary(shop),
            });
        }

        static string ShopSummary(List<ShopOffer> shop)
        {
            var parts = new string[shop.Count];
            for (int i = 0; i < shop.Count; i++)
            {
                var card = shop[i].Card;
                string uid = shop[i].SlotUid ?? "";
                parts[i] = card == null ? "∅" : card.Id + "@" + (uid.Length > 6 ? uid.Substring(0, 6) : uid);
            }
            return string.Join(" | ", parts);
        }
    }
}
