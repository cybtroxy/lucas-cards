using System;
using System.Collections.Generic;

namespace LucasCards
{
    public sealed class BattleFighter
    {
        public string Id = "";
        public string Name = "";
        public string Type = "";
        public int Atk;
        public int Hp;
        public int? MaxHp;
        public int CurrentHp;
        public int Level;
        public string Art = "";
        public string ArtUrl = "";
        public string Uid = "";
        public int StackCopies = 1;
        public int StackStars;
        public bool Alive = true;

        public static BattleFighter Of(string id, string type, int atk, int hp)
        {
            return new BattleFighter
            {
                Id = id,
                Name = id,
                Type = type,
                Atk = atk,
                Hp = hp,
                MaxHp = hp,
                CurrentHp = hp,
                Alive = hp > 0,
            };
        }

        public static BattleFighter FromCard(CardDefinition card, int copies, string uid)
        {
            var stats = GameRules.StackStatsFromCopies(copies, card.Hp, card.Atk);
            return new BattleFighter
            {
                Id = card.Id,
                Name = card.Name,
                Type = card.Type,
                Atk = stats.Atk,
                Hp = stats.Hp,
                MaxHp = stats.Hp,
                CurrentHp = stats.Hp,
                Level = card.Level,
                Art = card.Art,
                ArtUrl = card.ArtUrl,
                Uid = uid,
                StackCopies = Math.Max(1, copies),
                StackStars = stats.Stars,
                Alive = true,
            };
        }
    }

    public struct StrikeHit
    {
        public int Damage;
        public string Label;
        public int DefenderHp;
    }

    public struct Exchange
    {
        public int DamageToRival;
        public int DamageToPlayer;
        public string PlayerAttackLabel;
        public string RivalAttackLabel;
    }

    /// <summary>
    /// Type triangle and simultaneous strikes. Legacy fight / fightLine are not ported.
    /// </summary>
    public static class CombatRules
    {
        public static double TypeMultiplier(string attackerType, string defenderType)
        {
            string a = attackerType ?? "";
            string d = defenderType ?? "";
            if (Beats(a, d)) return 1.25;
            if (Beats(d, a)) return 0.8;
            return 1;
        }

        public static int StrikeDamage(int atk, string attackerType, string defenderType)
        {
            return Math.Max(1, (int)Math.Ceiling(atk * TypeMultiplier(attackerType, defenderType)));
        }

        public static StrikeHit ResolveStrike(BattleFighter attacker, BattleFighter defender, bool useCurrentHp)
        {
            double mult = TypeMultiplier(attacker.Type, defender.Type);
            int damage = Math.Max(1, (int)Math.Ceiling(attacker.Atk * mult));
            string label = mult >= 1.25 ? "super" : mult <= 0.8 ? "weak" : "normal";
            if (defender.MaxHp == null) defender.MaxHp = defender.Hp;
            int next;
            if (useCurrentHp)
            {
                defender.CurrentHp = Math.Max(0, defender.CurrentHp - damage);
                next = defender.CurrentHp;
            }
            else
            {
                defender.Hp = Math.Max(0, defender.Hp - damage);
                next = defender.Hp;
            }
            return new StrikeHit { Damage = damage, Label = label, DefenderHp = next };
        }

        public static Exchange ApplySimultaneousExchange(BattleFighter player, BattleFighter rival)
        {
            int p0 = player.CurrentHp < 0 ? 0 : player.CurrentHp;
            int r0 = rival.CurrentHp < 0 ? 0 : rival.CurrentHp;
            var toRival = ResolveStrike(Clone(player, p0), Clone(rival, r0), true);
            var toPlayer = ResolveStrike(Clone(rival, r0), Clone(player, p0), true);
            player.CurrentHp = Math.Max(0, p0 - toPlayer.Damage);
            rival.CurrentHp = Math.Max(0, r0 - toRival.Damage);
            return new Exchange
            {
                DamageToRival = toRival.Damage,
                DamageToPlayer = toPlayer.Damage,
                PlayerAttackLabel = toRival.Label,
                RivalAttackLabel = toPlayer.Label,
            };
        }

        public static int? NearestLivingIndex<T>(IReadOnlyList<T> deck, int fromRow, Func<T, int> currentHp, Func<double> rng)
        {
            int best = int.MaxValue;
            var tied = new List<int>();
            for (int i = 0; i < deck.Count; i++)
            {
                if (currentHp(deck[i]) <= 0) continue;
                int dist = Math.Abs(i - fromRow);
                if (dist < best)
                {
                    best = dist;
                    tied.Clear();
                    tied.Add(i);
                }
                else if (dist == best)
                {
                    tied.Add(i);
                }
            }
            if (tied.Count == 0) return null;
            int pick = Math.Min(tied.Count - 1, (int)Math.Floor(rng() * tied.Count));
            return tied[pick];
        }

        public static int? FirstLivingRow<T>(IReadOnlyList<T> player, IReadOnlyList<T> rival, int start, Func<T, int> currentHp)
        {
            int rows = Math.Max(player.Count, rival.Count);
            if (rows == 0) return null;
            int origin = start % rows;
            if (origin < 0) origin += rows;
            for (int n = 0; n < rows; n++)
            {
                int i = (origin + n) % rows;
                if (AliveAt(player, i, currentHp) || AliveAt(rival, i, currentHp)) return i;
            }
            return null;
        }

        public static List<T> OrderColumnAgainstOpponent<T>(
            IReadOnlyList<T> column,
            IReadOnlyList<T> opponent,
            Func<T, int> atk,
            Func<T, int> hp,
            Func<T, string> type)
        {
            var copy = new List<T>(column);
            if (column.Count <= 1 || opponent.Count == 0) return copy;
            int rows = Math.Min(column.Count, opponent.Count);
            var remaining = new List<T>(column);
            var assignment = new T[rows];
            var threats = new List<int>();
            for (int i = 0; i < rows; i++) threats.Add(i);
            threats.Sort((a, b) =>
            {
                int threat = (atk(opponent[b]) * hp(opponent[b])).CompareTo(atk(opponent[a]) * hp(opponent[a]));
                if (threat != 0) return threat;
                return a.CompareTo(b);
            });
            for (int t = 0; t < threats.Count; t++)
            {
                int row = threats[t];
                int bestAt = 0;
                double bestScore = double.NegativeInfinity;
                for (int i = 0; i < remaining.Count; i++)
                {
                    double score = MatchupScore(remaining[i], opponent[row], atk, hp, type);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestAt = i;
                    }
                }
                assignment[row] = remaining[bestAt];
                remaining.RemoveAt(bestAt);
            }
            var ordered = new List<T>(assignment.Length + remaining.Count);
            for (int i = 0; i < assignment.Length; i++) ordered.Add(assignment[i]);
            ordered.AddRange(remaining);
            return ordered;
        }

        static double MatchupScore<T>(T self, T foe, Func<T, int> atk, Func<T, int> hp, Func<T, string> type)
        {
            int dealt = StrikeDamage(atk(self), type(self), type(foe));
            int taken = StrikeDamage(atk(foe), type(foe), type(self));
            return dealt / (double)Math.Max(1, hp(foe)) - taken / (double)Math.Max(1, hp(self));
        }

        static bool AliveAt<T>(IReadOnlyList<T> deck, int index, Func<T, int> currentHp)
        {
            return index < deck.Count && currentHp(deck[index]) > 0;
        }

        static bool Beats(string attacker, string defender)
        {
            switch (attacker)
            {
                case "fire": return defender == "nature";
                case "nature": return defender == "water";
                case "water": return defender == "fire";
                case "light": return defender == "physical";
                case "physical": return defender == "lightning";
                case "lightning": return defender == "light";
                default: return false;
            }
        }

        static BattleFighter Clone(BattleFighter card, int currentHp)
        {
            return new BattleFighter
            {
                Id = card.Id,
                Name = card.Name,
                Type = card.Type,
                Atk = card.Atk,
                Hp = card.Hp,
                MaxHp = card.Hp,
                CurrentHp = currentHp,
                Level = card.Level,
                Art = card.Art,
            };
        }
    }
}
