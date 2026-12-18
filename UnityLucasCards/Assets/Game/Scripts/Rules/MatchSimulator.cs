using System;
using System.Collections.Generic;

namespace LucasCards
{
    public sealed class RoundBlow
    {
        public int Round;
        public string PlayerId;
        public string RivalId;
        public int PlayerIndex;
        public int RivalIndex;
        public int DamageToRival;
        public int DamageToPlayer;
        public string PlayerAttackLabel;
        public string RivalAttackLabel;
        public bool PlayerDown;
        public bool RivalDown;
    }

    public sealed class MatchResult
    {
        public BattleWinner Winner;
        public int Rounds;
        public List<RoundBlow> Blows = new List<RoundBlow>();
    }

    /// <summary>
    /// Synchronous match. Dead cards stay in their row. Both sides strike from the HP they had before the exchange.
    /// </summary>
    public static class MatchSimulator
    {
        public static MatchResult Fight(IReadOnlyList<BattleFighter> player, IReadOnlyList<BattleFighter> rival, Func<double> rng)
        {
            if (rng == null) rng = () => 0;
            var result = new MatchResult();
            int fightRow = 0;
            int round = 1;
            while (true)
            {
                BattleWinner? early = WinnerFromDecks(player, rival);
                if (early != null)
                {
                    result.Winner = early.Value;
                    result.Rounds = round;
                    return result;
                }
                if (round > GameRules.MaxDuelRounds)
                {
                    result.Winner = BattleWinner.Draw;
                    result.Rounds = round;
                    return result;
                }

                int? row = CombatRules.FirstLivingRow(player, rival, fightRow, Hp);
                if (row == null)
                {
                    result.Winner = WinnerFromDecks(player, rival) ?? BattleWinner.Draw;
                    result.Rounds = round;
                    return result;
                }
                fightRow = row.Value;
                BattleWinner? ended = StrikeRow(player, rival, fightRow, rng, result, round);
                if (ended != null)
                {
                    result.Winner = ended.Value;
                    result.Rounds = round;
                    return result;
                }
                BattleWinner? after = WinnerFromDecks(player, rival);
                if (after != null)
                {
                    result.Winner = after.Value;
                    result.Rounds = round;
                    return result;
                }

                int rows = Math.Max(player.Count, rival.Count);
                if (rows < 1) rows = 1;
                fightRow = (fightRow + 1) % rows;
                round++;
            }
        }

        public static BattleWinner? WinnerFromDecks(IReadOnlyList<BattleFighter> player, IReadOnlyList<BattleFighter> rival)
        {
            bool playerAlive = AnyAlive(player);
            bool rivalAlive = AnyAlive(rival);
            if (playerAlive && rivalAlive) return null;
            if (!playerAlive && !rivalAlive) return BattleWinner.Draw;
            return playerAlive ? BattleWinner.Player : BattleWinner.Rival;
        }

        static BattleWinner? StrikeRow(
            IReadOnlyList<BattleFighter> player,
            IReadOnlyList<BattleFighter> rival,
            int row,
            Func<double> rng,
            MatchResult result,
            int round)
        {
            var facingPlayer = Facing(player, row);
            var facingRival = Facing(rival, row);
            if (facingPlayer != null && facingRival != null)
            {
                Exchange(facingPlayer, facingRival, row, row, result, round);
                return null;
            }
            if (facingPlayer != null)
            {
                int? idx = CombatRules.NearestLivingIndex(rival, row, Hp, rng);
                if (idx == null) return BattleWinner.Player;
                Exchange(facingPlayer, rival[idx.Value], row, idx.Value, result, round);
                return null;
            }
            if (facingRival != null)
            {
                int? idx = CombatRules.NearestLivingIndex(player, row, Hp, rng);
                if (idx == null) return BattleWinner.Rival;
                Exchange(player[idx.Value], facingRival, idx.Value, row, result, round);
            }
            return null;
        }

        static void Exchange(BattleFighter player, BattleFighter rival, int playerIndex, int rivalIndex, MatchResult result, int round)
        {
            var blow = CombatRules.ApplySimultaneousExchange(player, rival);
            player.Alive = player.CurrentHp > 0;
            rival.Alive = rival.CurrentHp > 0;
            result.Blows.Add(new RoundBlow
            {
                Round = round,
                PlayerId = player.Id,
                RivalId = rival.Id,
                PlayerIndex = playerIndex,
                RivalIndex = rivalIndex,
                DamageToRival = blow.DamageToRival,
                DamageToPlayer = blow.DamageToPlayer,
                PlayerAttackLabel = blow.PlayerAttackLabel,
                RivalAttackLabel = blow.RivalAttackLabel,
                PlayerDown = !player.Alive,
                RivalDown = !rival.Alive,
            });
        }

        static BattleFighter Facing(IReadOnlyList<BattleFighter> deck, int row)
        {
            if (row < 0 || row >= deck.Count) return null;
            var card = deck[row];
            return card != null && card.CurrentHp > 0 ? card : null;
        }

        static bool AnyAlive(IReadOnlyList<BattleFighter> deck)
        {
            for (int i = 0; i < deck.Count; i++)
            {
                if (deck[i] != null && deck[i].CurrentHp > 0) return true;
            }
            return false;
        }

        static int Hp(BattleFighter card)
        {
            return card == null ? 0 : card.CurrentHp;
        }
    }
}
