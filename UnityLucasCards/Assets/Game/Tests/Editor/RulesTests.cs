using System;
using System.Collections.Generic;
using System.IO;
using LucasCards;
using NUnit.Framework;
using UnityEngine;

namespace LucasCards.Tests
{
    public sealed class ColumnCard
    {
        public string Id;
        public int Atk;
        public int Hp;
        public string Type;
    }

    public class RulesTests
    {
        static List<CardDefinition> Catalog()
        {
            string path = Path.Combine(Application.dataPath, "Game", "Resources", "Cards", "cards.json");
            return CardCatalog.Parse(File.ReadAllText(path));
        }

        [Test]
        public void CatalogHasSixtyCardsAndTheArtFiles()
        {
            var cards = Catalog();
            Assert.AreEqual(60, cards.Count);
            var levels = new int[6];
            var types = new Dictionary<string, int>();
            for (int i = 0; i < cards.Count; i++)
            {
                levels[cards[i].Level]++;
                types.TryGetValue(cards[i].Type, out int n);
                types[cards[i].Type] = n + 1;
                string thumb = Path.Combine(Application.dataPath, "Game", "Art", "Cards", "sm", "sm_" + cards[i].ArtUrl);
                Assert.IsTrue(File.Exists(thumb), cards[i].Id);
            }
            for (int level = 1; level <= 5; level++) Assert.AreEqual(12, levels[level], "level " + level);
            Assert.AreEqual(10, types["fire"]);
            Assert.AreEqual(10, types["nature"]);
            Assert.AreEqual(10, types["water"]);
            Assert.AreEqual(10, types["light"]);
            Assert.AreEqual(10, types["physical"]);
            Assert.AreEqual(10, types["lightning"]);

            var aria = cards.Find(card => card.Id == "c1_01");
            Assert.AreEqual("Aria", aria.Name);
            Assert.AreEqual("nature", aria.Type);
            Assert.AreEqual("archer", aria.ClassName);
            Assert.AreEqual(22, aria.Atk);
            Assert.AreEqual(40, aria.Hp);
            Assert.AreEqual("c1_01-aria.png", aria.ArtUrl);

            Assert.That(Find(cards, "c3_12").ArtUrl, Does.Contain("verdin"));
            Assert.That(Find(cards, "c4_12").ArtUrl, Does.Contain("azulon"));
            Assert.That(Find(cards, "c5_02").ArtUrl, Does.Contain("brasal"));
            Assert.That(Find(cards, "c5_03").ArtUrl, Does.Contain("boreas"));

            for (int level = 1; level <= 5; level++)
            {
                string border = Path.Combine(Application.dataPath, "Game", "Art", "Cards", "border", "border-" + level + ".png");
                Assert.IsTrue(File.Exists(border), border);
            }

            string[] audio =
            {
                "songs/mixkit-banjo-man-in-africa-822.mp3",
                "loops/SLP_Glitch_Beat_BPM100_18.mp3",
                "shopping/denial.mp3",
                "shopping/shop-pick.mp3",
                "battle/hit-enemy.mp3",
                "battle/hit-player.mp3",
                "battle/heal.mp3",
                "battle/death-single.mp3",
                "battle/death-double.mp3",
                "battle/round-win.mp3",
                "battle/round-lose.mp3",
                "battle/match-win.mp3",
                "battle/match-lose.mp3",
            };
            for (int i = 0; i < audio.Length; i++)
            {
                string file = Path.Combine(Application.dataPath, "Game", "Audio", audio[i].Replace('/', Path.DirectorySeparatorChar));
                Assert.IsTrue(File.Exists(file), file);
            }

            var loaded = Resources.Load<TextAsset>("Cards/cards");
            Assert.IsNotNull(loaded);
            Assert.AreEqual(60, CardCatalog.Parse(loaded.text).Count);
        }

        [Test]
        public void Mulberry32MatchesTheWebOracle()
        {
            var rng = Rng32.Mulberry32(42);
            Assert.AreEqual(0.6011037519201636, rng(), 1e-12);
            Assert.AreEqual(0.44829055899754167, rng(), 1e-12);
        }

        [Test]
        public void EconomyMatchesTheWebRules()
        {
            var easy = GameRules.RivalBudget(30, () => 0.05);
            Assert.AreEqual("easy", easy.Tier);
            Assert.AreEqual(-20, easy.BudgetDelta);
            Assert.AreEqual(10, easy.Budget);

            var normal = GameRules.RivalBudget(40, () => 0.65);
            Assert.AreEqual("normal", normal.Tier);
            Assert.AreEqual(-5, normal.BudgetDelta);
            Assert.AreEqual(35, normal.Budget);

            var hard = GameRules.RivalBudget(25, () => 0.92);
            Assert.AreEqual("hard", hard.Tier);
            Assert.AreEqual(30, hard.BudgetDelta);
            Assert.AreEqual(55, hard.Budget);

            Assert.AreEqual(GameRules.MinCoins, GameRules.RivalBudget(12, () => 0.05).Budget);
            Assert.AreEqual("easy", GameRules.RivalBudget(1, () => 0).Tier);
            Assert.AreEqual("easy", GameRules.RivalBudget(1, () => 0.299).Tier);
            Assert.AreEqual("normal", GameRules.RivalBudget(1, () => 0.3).Tier);
            Assert.AreEqual("normal", GameRules.RivalBudget(1, () => 0.899).Tier);
            Assert.AreEqual("hard", GameRules.RivalBudget(1, () => 0.9).Tier);

            Assert.AreEqual(3, GameRules.MaxSlotsForMatch(1));
            Assert.AreEqual(3, GameRules.MaxSlotsForMatch(2));
            Assert.AreEqual(4, GameRules.MaxSlotsForMatch(3));
            Assert.AreEqual(4, GameRules.MaxSlotsForMatch(4));
            Assert.AreEqual(5, GameRules.MaxSlotsForMatch(5));
            Assert.AreEqual(5, GameRules.MaxSlotsForMatch(6));
            Assert.AreEqual(6, GameRules.MaxSlotsForMatch(7));
            Assert.AreEqual(6, GameRules.MaxSlotsForMatch(100));

            var one = GameRules.StackStatsFromCopies(1, 40, 22);
            Assert.AreEqual(40, one.Hp);
            Assert.AreEqual(22, one.Atk);
            Assert.AreEqual(0, one.Stars);
            var two = GameRules.StackStatsFromCopies(2, 40, 22);
            Assert.AreEqual(52, two.Hp);
            Assert.AreEqual(22, two.Atk);
            Assert.AreEqual(1, two.Stars);
            var three = GameRules.StackStatsFromCopies(3, 40, 22);
            Assert.AreEqual(60, three.Hp);
            Assert.AreEqual(33, three.Atk);
            var four = GameRules.StackStatsFromCopies(4, 40, 22);
            Assert.AreEqual(68, four.Hp);
            Assert.AreEqual(37, four.Atk);
            Assert.AreEqual(3, four.Stars);
            Assert.AreEqual(2, GameRules.StackStatsFromCopies(2, 1, 5).Hp);

            Assert.AreEqual(1, GameRules.RefundForRemovedSlot(1));
            Assert.AreEqual(2, GameRules.RefundForRemovedSlot(2));
            Assert.AreEqual(4, GameRules.RefundForRemovedSlot(3));
            Assert.AreEqual(8, GameRules.RefundForRemovedSlot(4));

            var won = GameRules.CoinsAfterMatch(25, 20, BattleWinner.Player);
            Assert.AreEqual(45, won.Player);
            Assert.AreEqual(45, won.Rival);
            var lost = GameRules.CoinsAfterMatch(30, 30, BattleWinner.Rival);
            Assert.AreEqual(55, lost.Player);
            Assert.AreEqual(50, lost.Rival);
            var drew = GameRules.CoinsAfterMatch(30, 30, BattleWinner.Draw);
            Assert.AreEqual(45, drew.Player);
            Assert.AreEqual(45, drew.Rival);
            var floored = GameRules.EnsureMinCoins(3, 9);
            Assert.AreEqual(10, floored.Player);
            Assert.AreEqual(10, floored.Rival);

            Assert.AreEqual(6, GameRules.AwardGlory(BattleWinner.Player, 1).Player);
            Assert.AreEqual(3, GameRules.AwardGlory(BattleWinner.Player, 1).Rival);
            Assert.AreEqual(3, GameRules.AwardGlory(BattleWinner.Rival, 1).Player);
            Assert.AreEqual(6, GameRules.AwardGlory(BattleWinner.Rival, 1).Rival);
            Assert.AreEqual(4, GameRules.AwardGlory(BattleWinner.Draw, 1).Player);
            Assert.AreEqual(14, GameRules.AwardGlory(BattleWinner.Player, 10).Player);
            Assert.AreEqual(3, GameRules.AwardGlory(BattleWinner.Player, 10).Rival);

            CollectionAssert.AreEqual(new double[] { 0.6, 0.3, 0.1, 0, 0 }, GameRules.ShopLevelWeights(1));
            CollectionAssert.AreEqual(new double[] { 0.3, 0.4, 0.2, 0.1, 0 }, GameRules.ShopLevelWeights(4));
            CollectionAssert.AreEqual(new double[] { 0.05, 0.1, 0.25, 0.4, 0.2 }, GameRules.ShopLevelWeights(7));
            CollectionAssert.AreEqual(new double[] { 0, 0, 0.2, 0.3, 0.5 }, GameRules.ShopLevelWeights(10));

            var cards = Catalog();
            var low = GameRules.FillShop(cards, 1, () => 0.95);
            var high = GameRules.FillShop(cards, 10, () => 0);
            Assert.AreEqual(6, low.Count);
            for (int i = 0; i < low.Count; i++) Assert.AreEqual(3, low[i].Card.Level);
            for (int i = 0; i < high.Count; i++) Assert.AreEqual(3, high[i].Card.Level);
        }

        [Test]
        public void CombatOraclesMatchTheWeb()
        {
            var attacker = BattleFighter.Of("a", "fire", 4, 5);
            var defender = BattleFighter.Of("b", "nature", 2, 8);
            var hit = CombatRules.ResolveStrike(attacker, defender, false);
            Assert.AreEqual(5, hit.Damage);
            Assert.AreEqual(3, defender.Hp);

            Assert.AreEqual(13, CombatRules.StrikeDamage(10, "fire", "nature"));
            Assert.AreEqual(8, CombatRules.StrikeDamage(10, "nature", "fire"));
            Assert.AreEqual(1, CombatRules.StrikeDamage(0, "fire", "nature"));

            var player = BattleFighter.Of("p", "water", 3, 10);
            var rival = BattleFighter.Of("r", "fire", 2, 8);
            var exchange = CombatRules.ApplySimultaneousExchange(player, rival);
            Assert.AreEqual(4, exchange.DamageToRival);
            Assert.AreEqual(2, exchange.DamageToPlayer);
            Assert.AreEqual(8, player.CurrentHp);
            Assert.AreEqual(4, rival.CurrentHp);
            Assert.AreEqual("super", exchange.PlayerAttackLabel);
            Assert.AreEqual("weak", exchange.RivalAttackLabel);

            var deck = new List<BattleFighter>
            {
                FighterHp(0), FighterHp(4), FighterHp(0), FighterHp(3),
            };
            Assert.AreEqual(1, CombatRules.NearestLivingIndex(deck, 2, Hp, () => 0));
            Assert.AreEqual(1, CombatRules.NearestLivingIndex(deck, 0, Hp, () => 0));
            var tied = new List<BattleFighter> { FighterHp(2), FighterHp(0), FighterHp(2) };
            Assert.AreEqual(0, CombatRules.NearestLivingIndex(tied, 1, Hp, () => 0));
            Assert.AreEqual(2, CombatRules.NearestLivingIndex(tied, 1, Hp, () => 0.99));
            Assert.IsNull(CombatRules.NearestLivingIndex(new List<BattleFighter> { FighterHp(0) }, 0, Hp, () => 0));

            var rowPlayer = new List<BattleFighter> { FighterHp(0), FighterHp(5), FighterHp(0) };
            var rowRival = new List<BattleFighter> { FighterHp(0), FighterHp(0), FighterHp(4) };
            Assert.AreEqual(1, CombatRules.FirstLivingRow(rowPlayer, rowRival, 0, Hp));
            Assert.AreEqual(2, CombatRules.FirstLivingRow(rowPlayer, rowRival, 2, Hp));
            Assert.AreEqual(1, CombatRules.FirstLivingRow(rowPlayer, rowRival, 3, Hp));
            Assert.IsNull(CombatRules.FirstLivingRow(new List<BattleFighter> { FighterHp(0) }, new List<BattleFighter> { FighterHp(0) }, 0, Hp));

            var threats = new List<ColumnCard>
            {
                new ColumnCard { Id = "bear", Atk = 10, Hp = 10, Type = "nature" },
                new ColumnCard { Id = "fish", Atk = 2, Hp = 4, Type = "water" },
            };
            var column = new List<ColumnCard>
            {
                new ColumnCard { Id = "golem", Atk = 6, Hp = 8, Type = "metal" },
                new ColumnCard { Id = "imp", Atk = 6, Hp = 8, Type = "fire" },
            };
            var ordered = CombatRules.OrderColumnAgainstOpponent(column, threats, card => card.Atk, card => card.Hp, card => card.Type);
            Assert.AreEqual("imp", ordered[0].Id);
            Assert.AreEqual("golem", ordered[1].Id);
        }

        [Test]
        public void RivalDeckFillsEverySlot()
        {
            var cards = Catalog();
            var one = RivalDeckSelection.Simulate(30, 1, cards, Rng32.Mulberry32(42));
            Assert.AreEqual(one.MaxSlotRows, one.Slots.Count);
            Assert.AreEqual(GameRules.MaxSlotsForMatch(1), one.MaxSlotRows);
            Assert.AreNotEqual("—", RivalDeckSelection.Summarize(one.Slots));
            Assert.GreaterOrEqual(one.Trace.Count, 10);
            Assert.AreEqual("start", one.Trace[0].Kind);
            Assert.AreEqual("done", one.Trace[one.Trace.Count - 1].Kind);

            var report = RivalDeckSelection.SampleBalance(cards, Rng32.Mulberry32(99), 30, new[] { 1, 2, 3, 4, 5 });
            Assert.AreEqual(5, report.Count);
            for (int i = 0; i < report.Count; i++)
            {
                Assert.GreaterOrEqual(report[i].TraceStepCount, 10, "partida " + report[i].PartidaNumber);
                var parts = report[i].DeckSummary.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
                int slots = 0;
                for (int p = 0; p < parts.Length; p++)
                {
                    if (parts[p] != "—") slots++;
                }
                Assert.AreEqual(GameRules.MaxSlotsForMatch(report[i].PartidaNumber), slots);
            }
        }

        [Test]
        public void AMatchCanWinLoseOrDrawWithoutAScene()
        {
            var draw = MatchSimulator.Fight(
                new List<BattleFighter> { BattleFighter.Of("p", "light", 10, 10) },
                new List<BattleFighter> { BattleFighter.Of("r", "light", 10, 10) },
                () => 0);
            Assert.AreEqual(BattleWinner.Draw, draw.Winner);
            Assert.AreEqual(10, draw.Blows[0].DamageToPlayer);
            Assert.AreEqual(10, draw.Blows[0].DamageToRival);
            Assert.IsTrue(draw.Blows[0].PlayerDown);
            Assert.IsTrue(draw.Blows[0].RivalDown);

            var win = MatchSimulator.Fight(
                new List<BattleFighter> { BattleFighter.Of("p", "fire", 50, 100) },
                new List<BattleFighter> { BattleFighter.Of("r", "nature", 1, 10) },
                () => 0);
            Assert.AreEqual(BattleWinner.Player, win.Winner);
            Assert.AreEqual(63, win.Blows[0].DamageToRival);
            Assert.AreEqual(1, win.Blows[0].DamageToPlayer);

            var loss = MatchSimulator.Fight(
                new List<BattleFighter> { BattleFighter.Of("p", "nature", 1, 10) },
                new List<BattleFighter> { BattleFighter.Of("r", "fire", 50, 100) },
                () => 0);
            Assert.AreEqual(BattleWinner.Rival, loss.Winner);

            var player = new List<BattleFighter> { BattleFighter.Of("dead", "physical", 1, 0), BattleFighter.Of("live", "physical", 20, 20) };
            player[0].CurrentHp = 0;
            var rival = new List<BattleFighter> { BattleFighter.Of("dead", "physical", 1, 0), BattleFighter.Of("live", "physical", 1, 5) };
            rival[0].CurrentHp = 0;
            var kept = MatchSimulator.Fight(player, rival, () => 0);
            Assert.AreEqual(BattleWinner.Player, kept.Winner);
            Assert.AreEqual(2, player.Count);
            Assert.AreEqual(2, rival.Count);
            Assert.AreEqual(0, player[0].CurrentHp);
            Assert.AreEqual(0, rival[0].CurrentHp);

            var capped = MatchSimulator.Fight(
                new List<BattleFighter> { BattleFighter.Of("p", "light", 1, 1000) },
                new List<BattleFighter> { BattleFighter.Of("r", "light", 1, 1000) },
                () => 0);
            Assert.AreEqual(BattleWinner.Draw, capped.Winner);
            Assert.AreEqual(601, capped.Rounds);

            var afterWin = new SeriesState { PlayerCoinsStart = 25, RivalCoinsStart = 20 };
            afterWin.LockedRival.Add(new PersistedSlot("c1_01", 2));
            SeriesRules.Apply(afterWin, BattleWinner.Player);
            Assert.AreEqual(1, afterWin.SeriesWinsP);
            Assert.AreEqual(1, afterWin.GamesInSeries);
            Assert.AreEqual(0, afterWin.LockedRival.Count);
            Assert.AreEqual(45, afterWin.CoinsForPlayer);
            Assert.AreEqual(45, afterWin.CoinsForRival);
            Assert.AreEqual(6, afterWin.PlayerTrophy);

            var afterLoss = new SeriesState();
            afterLoss.LockedRival.Add(new PersistedSlot("c1_01", 1));
            SeriesRules.Apply(afterLoss, BattleWinner.Rival);
            Assert.AreEqual(0, afterLoss.SeriesWinsP);
            Assert.AreEqual(0, afterLoss.GamesInSeries);
            Assert.AreEqual(1, afterLoss.LockedRival.Count);
            Assert.AreEqual(55, afterLoss.CoinsForPlayer);
            Assert.AreEqual(3, afterLoss.PlayerTrophy);

            var afterDraw = new SeriesState();
            afterDraw.LockedRival.Add(new PersistedSlot("c1_02", 1));
            SeriesRules.Apply(afterDraw, BattleWinner.Draw);
            Assert.AreEqual(0, afterDraw.GamesInSeries);
            Assert.AreEqual(1, afterDraw.LockedRival.Count);
            Assert.AreEqual(45, afterDraw.CoinsForPlayer);
            Assert.AreEqual(4, afterDraw.PlayerTrophy);

            var climb = new SeriesState();
            for (int i = 0; i < 10; i++) SeriesRules.Apply(climb, BattleWinner.Player);
            Assert.IsTrue(climb.SeriesOver);
            Assert.AreEqual(10, climb.SeriesWinsP);
            Assert.AreEqual(9 * 6 + 14, climb.PlayerTrophy);
            Assert.AreEqual(30, climb.RivalTrophy);
        }

        [Test]
        public void ShopIsFreeAndALossKeepsTheRivalDeck()
        {
            var session = SeriesSession.NewSeries(Catalog());
            int n = 0;
            session.PrepareSelect(() => n++ == 0 ? 0.5 : 0);
            Assert.AreEqual("normal", session.Difficulty);
            Assert.AreEqual(25, session.Progress.RivalCoinsStart);

            var offer = session.Shop[0];
            int coins = session.Progress.CoinsForPlayer;
            Assert.IsTrue(session.TryTake(offer.SlotUid));
            Assert.AreEqual(coins, session.Progress.CoinsForPlayer);
            Assert.IsNull(session.Shop[0].Card);
            Assert.IsTrue(session.CanStart);

            Assert.IsTrue(session.TryRefresh(() => 0));
            Assert.AreEqual(5, session.ShopRefreshSpent);
            Assert.AreEqual(25, session.ShopCoinsLeft);

            string removed = session.Deck[0].Uid;
            Assert.AreEqual(1, session.RemoveSlot(removed));
            Assert.IsFalse(session.Deck[0].Filled);
            Assert.AreEqual(31, session.Progress.PlayerCoinsStart);
            Assert.IsFalse(session.CanStart);

            Assert.IsTrue(session.TryTake(session.Shop[0].SlotUid));
            session.StartBattle(() => 0.2);
            Assert.AreEqual(26, session.Progress.PlayerCoinsStart);
            Assert.GreaterOrEqual(session.RivalBattle.Count, 1);
            var rivalIds = Ids(session.RivalBattle);

            SeriesRules.Apply(session.Progress, BattleWinner.Rival);
            Assert.AreEqual(0, session.Progress.GamesInSeries);
            Assert.AreEqual(0, session.Progress.SeriesWinsP);
            Assert.AreEqual(rivalIds.Count, session.Progress.LockedRival.Count);
            Assert.AreEqual(51, session.Progress.CoinsForPlayer);

            session.PrepareSelect(() => 0.5);
            session.StartBattle(() => 0.9);
            CollectionAssert.AreEqual(rivalIds, Ids(session.RivalBattle));

            SeriesRules.Apply(session.Progress, BattleWinner.Player);
            Assert.AreEqual(1, session.Progress.SeriesWinsP);
            Assert.AreEqual(1, session.Progress.GamesInSeries);
            Assert.AreEqual(0, session.Progress.LockedRival.Count);
        }

        static CardDefinition Find(List<CardDefinition> cards, string id)
        {
            return cards.Find(card => card.Id == id);
        }

        static BattleFighter FighterHp(int hp)
        {
            return new BattleFighter { CurrentHp = hp, Hp = hp };
        }

        static int Hp(BattleFighter card)
        {
            return card.CurrentHp;
        }

        static List<string> Ids(List<BattleFighter> fighters)
        {
            var ids = new List<string>(fighters.Count);
            for (int i = 0; i < fighters.Count; i++) ids.Add(fighters[i].Id);
            return ids;
        }
    }
}
