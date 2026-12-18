using System.Collections.Generic;
using System.IO;
using LucasCards;
using NUnit.Framework;
using UnityEngine;

namespace LucasCards.Tests
{
    public class SeriesSaveTests
    {
        static List<CardDefinition> Catalog()
        {
            string path = Path.Combine(Application.dataPath, "Game", "Resources", "Cards", "cards.json");
            return CardCatalog.Parse(File.ReadAllText(path));
        }

        static double Step(ref int n)
        {
            n++;
            return (n * 17 % 100) / 100.0;
        }

        [Test]
        public void SelectRoundTripKeepsDeckShopCoinsAndLockedRival()
        {
            var catalog = Catalog();
            int n = 0;
            var session = SeriesSession.NewSeries(catalog);
            session.PrepareSelect(() => Step(ref n));
            Assert.IsTrue(session.TryTake(session.Shop[0].SlotUid));
            string taken = session.Deck[0].Id;
            string takenUid = session.Deck[0].Uid;
            string emptied = session.Shop[0].SlotUid;
            session.Progress.SeriesWinsP = 4;
            session.Progress.GamesInSeries = 4;
            session.Progress.PlayerCoinsStart = 42;
            session.Progress.CoinsForPlayer = 40;
            session.Progress.PlayerTrophy = 11;
            session.Progress.LockedRival.Add(new PersistedSlot("c1_01", 2));

            var state = new SeriesSaveState { Phase = SavePhase.Select };
            SeriesSession restored;
            SeriesSaveState back;
            Assert.IsTrue(SeriesSave.TryDecode(SeriesSave.Encode(session, state), catalog, out restored, out back));

            Assert.AreEqual(SavePhase.Select, back.Phase);
            Assert.AreEqual(4, restored.Progress.SeriesWinsP);
            Assert.AreEqual(42, restored.Progress.PlayerCoinsStart);
            Assert.AreEqual(40, restored.Progress.CoinsForPlayer);
            Assert.AreEqual(11, restored.Progress.PlayerTrophy);
            Assert.AreEqual(1, restored.Deck.Count);
            Assert.AreEqual(taken, restored.Deck[0].Id);
            Assert.AreEqual(takenUid, restored.Deck[0].Uid);
            Assert.AreEqual(6, restored.Shop.Count);
            Assert.IsNull(restored.Shop[0].Card);
            Assert.AreEqual(emptied, restored.Shop[0].SlotUid);
            Assert.IsNotNull(restored.Shop[1].Card);
            Assert.AreEqual(1, restored.Progress.LockedRival.Count);
            Assert.AreEqual("c1_01", restored.Progress.LockedRival[0].Id);
            Assert.AreEqual(2, restored.Progress.LockedRival[0].Copies);
            Assert.AreEqual(session.Difficulty, restored.Difficulty);
        }

        [Test]
        public void BattleRoundTripKeepsTheSameBlowsAndFinalHp()
        {
            var catalog = Catalog();
            int n = 0;
            var session = SeriesSession.NewSeries(catalog);
            session.PrepareSelect(() => Step(ref n));
            Assert.IsTrue(session.TryTake(session.Shop[0].SlotUid));
            session.StartBattle(() => Step(ref n));
            var player = Copy(session.PlayerBattle);
            var rival = Copy(session.RivalBattle);
            var fought = MatchSimulator.Fight(player, rival, () => 0.5);
            Assert.Greater(fought.Blows.Count, 0);

            var state = new SeriesSaveState
            {
                Phase = SavePhase.Battle,
                ResumeBlow = 1,
                ResumePaused = true,
                Fought = fought,
            };
            SeriesSession restored;
            SeriesSaveState back;
            Assert.IsTrue(SeriesSave.TryDecode(SeriesSave.Encode(session, state), catalog, out restored, out back));

            Assert.AreEqual(SavePhase.Battle, back.Phase);
            Assert.AreEqual(1, back.ResumeBlow);
            Assert.IsTrue(back.ResumePaused);
            Assert.AreEqual(fought.Blows.Count, back.Fought.Blows.Count);
            Assert.AreEqual(fought.Blows[0].DamageToRival, back.Fought.Blows[0].DamageToRival);
            Assert.AreEqual(fought.Winner, back.Fought.Winner);
            Assert.AreEqual(session.PlayerBattle[0].Hp, restored.PlayerBattle[0].CurrentHp);
            Assert.AreEqual(SumHp(player), SumHp(back.FoughtPlayer));
            Assert.AreEqual(SumHp(rival), SumHp(back.FoughtRival));
        }

        [Test]
        public void ResultRoundTripKeepsTheRecap()
        {
            var catalog = Catalog();
            var session = SeriesSession.NewSeries(catalog);
            session.Progress.SeriesWinsP = 1;
            var state = new SeriesSaveState
            {
                Phase = SavePhase.Result,
                Recap = new MatchRecap
                {
                    Winner = BattleWinner.Player,
                    SeriesOver = false,
                    SeriesWins = 1,
                    MatchShown = 1,
                    GloryGained = 6,
                    GloryTotal = 6,
                    CoinsPlayer = 20,
                    CoinsRival = 25,
                    Survivors = 1,
                    DeckSize = 1,
                    DamageDealt = 40,
                    DamageTaken = 10,
                    Log = "¡Choque!",
                },
            };
            SeriesSession restored;
            SeriesSaveState back;
            Assert.IsTrue(SeriesSave.TryDecode(SeriesSave.Encode(session, state), catalog, out restored, out back));
            Assert.AreEqual(SavePhase.Result, back.Phase);
            Assert.AreEqual(BattleWinner.Player, back.Recap.Winner);
            Assert.AreEqual(6, back.Recap.GloryGained);
            Assert.AreEqual("¡Choque!", back.Recap.Log);
            Assert.AreEqual(1, restored.Progress.SeriesWinsP);
        }

        [Test]
        public void SafeAreaAnchorsClearANotchAndTheHomeBar()
        {
            var area = new Rect(0f, 102f, 1080f, 1641f);
            Vector2 min;
            Vector2 max;
            SafeAreaFitter.Anchors(area, 1080f, 1920f, out min, out max);
            Assert.AreEqual(0f, min.x, 0.001f);
            Assert.Greater(min.y, 0.04f);
            Assert.AreEqual(1f, max.x, 0.001f);
            Assert.Less(max.y, 0.92f);
            Assert.Greater(max.y, min.y);
        }

        [Test]
        public void BrokenJsonIsRejected()
        {
            SeriesSession session;
            SeriesSaveState state;
            Assert.IsFalse(SeriesSave.TryDecode("{", Catalog(), out session, out state));
            Assert.IsFalse(SeriesSave.TryDecode("{\"v\":2}", Catalog(), out session, out state));
        }

        [Test]
        public void SpeedPrefKeepsManualSpeedsAndDropsQuickResolve()
        {
            bool had = PlayerPrefs.HasKey(SeriesSave.SpeedKey);
            string previous = PlayerPrefs.GetString(SeriesSave.SpeedKey, "");
            try
            {
                SeriesSave.WriteSpeed(5);
                Assert.AreEqual(5, SeriesSave.ReadSpeed());
                PlayerPrefs.SetString(SeriesSave.SpeedKey, "{\"combatZoom\":2,\"battleSpeed\":3,\"battleAuto\":true}");
                Assert.AreEqual(2, SeriesSave.ReadSpeed());
                Assert.IsFalse(PlayerPrefs.GetString(SeriesSave.SpeedKey, "").Contains("true"));
            }
            finally
            {
                if (had) PlayerPrefs.SetString(SeriesSave.SpeedKey, previous);
                else PlayerPrefs.DeleteKey(SeriesSave.SpeedKey);
            }
        }

        static int SumHp(IReadOnlyList<BattleFighter> deck)
        {
            int sum = 0;
            for (int i = 0; i < deck.Count; i++) sum += deck[i].CurrentHp;
            return sum;
        }

        static List<BattleFighter> Copy(IReadOnlyList<BattleFighter> source)
        {
            var copy = new List<BattleFighter>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                var src = source[i];
                copy.Add(new BattleFighter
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
                });
            }
            return copy;
        }
    }
}
