using NUnit.Framework;
using PeNaAreia.UI;

namespace PeNaAreia.Tests
{
    public class MenuTests
    {
        static MenuPage PageWithInfoInMiddle()
        {
            var page = new MenuPage();
            page.Rows.Add(MenuRow.Button("A", () => { }));
            page.Rows.Add(MenuRow.Info("Info", "x"));
            page.Rows.Add(MenuRow.Button("B", () => { }));
            page.EnsureSelection();
            return page;
        }

        [Test]
        public void Cursor_StartsOnFirstSelectableRow()
        {
            var page = new MenuPage();
            page.Rows.Add(MenuRow.Info("Info", "x"));
            page.Rows.Add(MenuRow.Button("B", () => { }));
            page.EnsureSelection();
            Assert.AreEqual(1, page.Selected);
        }

        [Test]
        public void Cursor_SkipsInfoRowsAndWraps()
        {
            MenuPage page = PageWithInfoInMiddle();
            Assert.AreEqual(0, page.Selected);
            page.Move(1);
            Assert.AreEqual(2, page.Selected);
            page.Move(1);
            Assert.AreEqual(0, page.Selected);
            page.Move(-1);
            Assert.AreEqual(2, page.Selected);
        }

        [Test]
        public void Page_WithOnlyInfo_HasNoSelection()
        {
            var page = new MenuPage();
            page.Rows.Add(MenuRow.Info("Info", "x"));
            page.EnsureSelection();
            page.Move(1);
            Assert.AreEqual(-1, page.Selected);
            Assert.IsNull(page.Current);
        }

        [Test]
        public void Choice_WrapsAroundBothWays()
        {
            int value = 0;
            MenuRow row = MenuRow.Choice("Bots", new[] { "Fácil", "Normal", "Difícil" }, () => value, i => value = i);
            row.Adjust(-1);
            Assert.AreEqual(2, value);
            Assert.AreEqual("Difícil", row.ValueText());
            row.Adjust(1);
            Assert.AreEqual(0, value);
        }

        [Test]
        public void Slider_StaysBetweenZeroAndOne()
        {
            float value = 0.95f;
            MenuRow row = MenuRow.Slider("Volume", () => value, v => value = v);
            row.Adjust(1);
            Assert.AreEqual(1f, value, 0.001f);
            row.Adjust(1);
            Assert.AreEqual(1f, value, 0.001f);
            Assert.AreEqual("100%", row.ValueText());
            value = 0.05f;
            row.Adjust(-1);
            row.Adjust(-1);
            Assert.AreEqual(0f, value, 0.001f);
        }

        [Test]
        public void DisabledRow_DoesNothing()
        {
            MenuRow row = MenuRow.Disabled("Ranqueado", "em breve");
            row.Submit();
            Assert.IsFalse(row.Adjustable);
        }

        [Test]
        public void Toggle_SubmitFlipsValue()
        {
            bool on = false;
            MenuRow row = MenuRow.Toggle("Dicas", () => on, v => on = v);
            row.Submit();
            Assert.IsTrue(on);
            Assert.AreEqual("Ligado", row.ValueText());
        }

        [Test]
        public void MatchSetup_Default_IsOneSetOf18()
        {
            MatchSetup.PointsIndex = 1;
            MatchSetup.SetsIndex = 0;
            var config = MatchSetup.ToConfig();
            Assert.AreEqual(18, config.pointsPerSet);
            Assert.AreEqual(1, config.setsToWin);
        }

        [Test]
        public void MatchSetup_BestOfThree_UsesDecidingSetOf15()
        {
            MatchSetup.PointsIndex = 2;
            MatchSetup.SetsIndex = 1;
            var config = MatchSetup.ToConfig();
            Assert.AreEqual(21, config.pointsPerSet);
            Assert.AreEqual(2, config.setsToWin);
            Assert.AreEqual(15, config.decidingSetPoints);
            MatchSetup.PointsIndex = 1;
            MatchSetup.SetsIndex = 0;
        }

        [Test]
        public void BotDifficulty_HarderMeansMoreAccurate()
        {
            MatchSetup.DifficultyIndex = 0;
            float easy = MatchSetup.BotAccuracy();
            MatchSetup.DifficultyIndex = 2;
            float hard = MatchSetup.BotAccuracy();
            MatchSetup.DifficultyIndex = 1;
            Assert.Less(easy, hard);
        }
    }
}
