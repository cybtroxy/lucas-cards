using System;
using System.Collections.Generic;

namespace LucasCards
{
    public enum BattleWinner
    {
        Player,
        Rival,
        Draw,
    }

    public struct CoinPayout
    {
        public int Player;
        public int Rival;
    }

    public struct RivalBudgetRoll
    {
        public string Tier;
        public int BudgetDelta;
        public int Budget;
    }

    public struct StackStats
    {
        public int Hp;
        public int Atk;
        public int Stars;
    }

    public struct GloryGrant
    {
        public int Player;
        public int Rival;
    }

    public sealed class ShopOffer
    {
        public string SlotUid;
        public CardDefinition Card;
    }

    public sealed class DeckSlot
    {
        public string Uid;
        public string Id;
        public int Copies;
        public bool Empty;

        public bool Filled => !Empty && !string.IsNullOrEmpty(Id) && Copies >= 1;
    }

    public sealed class PersistedSlot
    {
        public string Id;
        public int Copies;

        public PersistedSlot()
        {
        }

        public PersistedSlot(string id, int copies)
        {
            Id = id;
            Copies = copies;
        }
    }

    /// <summary>
    /// Economy, shop, stars, slots, and glory. Same numbers as game-rules.ts.
    /// </summary>
    public static class GameRules
    {
        public const int MinCoins = 10;
        public const int InitialCoins = 30;
        public const int MaxDeck = 6;
        public const int MinDeck = 1;
        public const int SeriesWinsToClinch = 10;
        public const int MaxCopiesPerSlot = 4;
        public const int MaxDuelRounds = 600;
        public const int ShopOfferCount = 6;
        public const int ShopMaxSameCard = 3;
        public const int ShopRefreshCost = 5;
        public const int GloryParticipate = 1;
        public const int GloryWin = 5;
        public const int GloryLoss = 2;
        public const int GloryDraw = 3;
        public const int GlorySeriesBonus = 8;

        public const int PaceBeforeHitMs = 600;
        public const int PaceAttackPoseMs = 280;
        public const int PaceHitPoseMs = 420;
        public const int PaceFaintMs = 480;
        public const int PaceBetweenRoundsMs = 350;
        public const int HitPopupMs = 2000;
        public const int DefaultBattleSpeed = 2;
        public const int ResolveRestSpeed = 10;

        public static string NewUid(string prefix)
        {
            return prefix + Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        public static int MaxSlotsForMatch(int partidaNumber)
        {
            int p = Math.Max(1, partidaNumber);
            return Math.Min(MaxDeck, 3 + (p - 1) / 2);
        }

        public static StackStats StackStatsFromCopies(int copies, int baseHp, int baseAtk)
        {
            int c = Math.Max(1, copies);
            int stars = c >= 4 ? 3 : c >= 3 ? 2 : c >= 2 ? 1 : 0;
            int hp = baseHp;
            int atk = baseAtk;
            if (stars == 1)
            {
                hp = (int)Math.Floor(baseHp * 1.3);
                if (hp <= baseHp) hp = baseHp + 1;
            }
            else if (stars == 2)
            {
                hp = (int)Math.Floor(baseHp * 1.5);
                atk = (int)Math.Floor(baseAtk * 1.5);
                if (hp <= baseHp) hp = baseHp + 1;
                if (atk <= baseAtk) atk = baseAtk + 1;
            }
            else if (stars == 3)
            {
                hp = (int)Math.Floor(baseHp * 1.7);
                atk = (int)Math.Floor(baseAtk * 1.7);
                if (hp <= baseHp) hp = baseHp + 1;
                if (atk <= baseAtk) atk = baseAtk + 1;
            }
            return new StackStats { Hp = hp, Atk = atk, Stars = stars };
        }

        public static int RefundForRemovedSlot(int copies)
        {
            int c = Math.Max(1, copies);
            if (c == 1) return 1;
            if (c == 2) return 2;
            if (c == 3) return 4;
            return 8;
        }

        public static CoinPayout CoinsAfterMatch(int playerCoinsStart, int rivalCoinsStart, BattleWinner winner)
        {
            int grant = 3 * ShopRefreshCost;
            int extraPlayer = 0;
            int extraRival = 0;
            if (winner == BattleWinner.Player)
            {
                extraPlayer = ShopRefreshCost;
                extraRival = 2 * ShopRefreshCost;
            }
            else if (winner == BattleWinner.Rival)
            {
                extraRival = ShopRefreshCost;
                extraPlayer = 2 * ShopRefreshCost;
            }
            return new CoinPayout
            {
                Player = playerCoinsStart + grant + extraPlayer,
                Rival = rivalCoinsStart + grant + extraRival,
            };
        }

        public static CoinPayout EnsureMinCoins(int player, int rival)
        {
            return new CoinPayout
            {
                Player = Math.Max(MinCoins, player),
                Rival = Math.Max(MinCoins, rival),
            };
        }

        public static GloryGrant AwardGlory(BattleWinner winner, int seriesWinsP)
        {
            int player = GloryParticipate;
            int rival = GloryParticipate;
            if (winner == BattleWinner.Player)
            {
                player += GloryWin;
                rival += GloryLoss;
            }
            else if (winner == BattleWinner.Rival)
            {
                rival += GloryWin;
                player += GloryLoss;
            }
            else
            {
                player += GloryDraw;
                rival += GloryDraw;
            }
            if (seriesWinsP >= SeriesWinsToClinch) player += GlorySeriesBonus;
            return new GloryGrant { Player = player, Rival = rival };
        }

        public static RivalBudgetRoll RivalBudget(int playerBudget, Func<double> rng)
        {
            double u = rng();
            string tier;
            int delta;
            if (u < 0.3)
            {
                tier = "easy";
                delta = -20;
            }
            else if (u < 0.9)
            {
                tier = "normal";
                delta = -5;
            }
            else
            {
                tier = "hard";
                delta = 30;
            }
            return new RivalBudgetRoll
            {
                Tier = tier,
                BudgetDelta = delta,
                Budget = Math.Max(MinCoins, playerBudget + delta),
            };
        }

        public static double[] ShopLevelWeights(int partida)
        {
            int p = Math.Max(1, partida);
            if (p >= 10) return new double[] { 0, 0, 0.2, 0.3, 0.5 };
            if (p >= 7) return new double[] { 0.05, 0.1, 0.25, 0.4, 0.2 };
            if (p >= 4) return new double[] { 0.3, 0.4, 0.2, 0.1, 0 };
            return new double[] { 0.6, 0.3, 0.1, 0, 0 };
        }

        public static List<ShopOffer> FillShop(IReadOnlyList<CardDefinition> catalog, int partida, Func<double> rng)
        {
            var slots = new List<ShopOffer>();
            if (catalog == null || catalog.Count == 0) return slots;
            var weights = ShopLevelWeights(partida);
            var idCount = new Dictionary<string, int>();
            for (int i = 0; i < ShopOfferCount; i++)
            {
                var pick = PickShopCard(catalog, weights, idCount, rng);
                idCount.TryGetValue(pick.Id, out int n);
                idCount[pick.Id] = n + 1;
                slots.Add(new ShopOffer { SlotUid = NewUid("s"), Card = pick.Clone() });
            }
            return slots;
        }

        public static List<CardDefinition> PickRivalDeckBase(
            int rivalCoins,
            int partidaNumber,
            IReadOnlyList<CardDefinition> catalog,
            Func<double> rng)
        {
            int maxSlots = MaxSlotsForMatch(partidaNumber);
            var pool = new List<CardDefinition>(catalog);
            for (int tryN = 0; tryN < 40; tryN++)
            {
                var chosen = TakeAffordable(Shuffle(pool, rng), rivalCoins, maxSlots);
                if (chosen.Count >= MinDeck) return chosen;
            }
            var second = TakeAffordable(Shuffle(pool, rng), rivalCoins, maxSlots);
            if (second.Count >= MinDeck) return second;
            var fallback = new List<CardDefinition>(pool);
            fallback.Sort((a, b) => a.Level.CompareTo(b.Level));
            for (int i = 0; i < fallback.Count; i++)
            {
                if (fallback[i].Level <= rivalCoins) return new List<CardDefinition> { fallback[i] };
            }
            if (fallback.Count == 0) return new List<CardDefinition>();
            return new List<CardDefinition> { fallback[0] };
        }

        static List<CardDefinition> TakeAffordable(List<CardDefinition> shuffled, int budget, int maxSlots)
        {
            var chosen = new List<CardDefinition>();
            int total = 0;
            for (int i = 0; i < shuffled.Count; i++)
            {
                if (chosen.Count >= maxSlots) break;
                int level = shuffled[i].Level;
                if (total + level <= budget)
                {
                    chosen.Add(shuffled[i]);
                    total += level;
                }
            }
            return chosen;
        }

        static List<CardDefinition> Shuffle(List<CardDefinition> pool, Func<double> rng)
        {
            var copy = new List<CardDefinition>(pool);
            copy.Sort((a, b) =>
            {
                double d = rng() - 0.5;
                if (d < 0) return -1;
                if (d > 0) return 1;
                return 0;
            });
            return copy;
        }

        static CardDefinition PickShopCard(
            IReadOnlyList<CardDefinition> catalog,
            double[] weights,
            Dictionary<string, int> idCount,
            Func<double> rng)
        {
            for (int t = 0; t < 60; t++)
            {
                int level = SampleLevel(weights, rng);
                var pool = new List<CardDefinition>();
                for (int i = 0; i < catalog.Count; i++)
                {
                    var card = catalog[i];
                    idCount.TryGetValue(card.Id, out int have);
                    if (card.Level == level && have < ShopMaxSameCard) pool.Add(card);
                }
                if (pool.Count > 0) return pool[(int)Math.Floor(rng() * pool.Count)];
            }
            var eligible = new List<CardDefinition>();
            for (int i = 0; i < catalog.Count; i++)
            {
                idCount.TryGetValue(catalog[i].Id, out int have);
                if (have < ShopMaxSameCard) eligible.Add(catalog[i]);
            }
            var pickFrom = eligible.Count > 0 ? eligible : new List<CardDefinition>(catalog);
            return pickFrom[(int)Math.Floor(rng() * pickFrom.Count)];
        }

        static int SampleLevel(double[] weights, Func<double> rng)
        {
            double u = rng();
            double cum = 0;
            for (int i = 0; i < 5; i++)
            {
                cum += weights[i];
                if (u < cum) return i + 1;
            }
            for (int i = 4; i >= 0; i--)
            {
                if (weights[i] > 0) return i + 1;
            }
            return 1;
        }
    }
}
