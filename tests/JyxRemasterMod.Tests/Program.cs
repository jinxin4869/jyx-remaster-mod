using System;
using System.Collections.Generic;
using System.IO;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            Run("ItemSortKey orders books before weapons, consumables, and by rarity desc", TestItemSortKey);
            Run("MoveRangeSolver relaxes cheaper cost-1 path around enemy ZOC cost-2", TestMoveRangeWeightedDijkstra);
            Run("MoveRangeSolver ignores enemy ZOC when Qinggong Master is active", TestMoveRangeQinggongMaster);
            Run("TalentSkillMatcher repairs Shaolin Rulai Qianshou and Jiuyin typos without double-applying", TestTalentSkillMatcher);
            Run("AtomicFileWriter creates directories, writes content, and preserves .bak backup", TestAtomicFileWriter);
            Run("UiTextScaleCalculator scales standard, large, extra-large and clamps bounds", TestUiTextScaleCalculator);
            Run("ItemSortKey supports cycling CategoryThenRarity, RarityDesc, and NameAsc", TestItemSortModes);
            Run("StatAllocationCalculator computes +1/+5/+10 deltas respecting leftpoints and 200 cap", TestStatAllocationCalculator);

            Console.WriteLine();
            Console.WriteLine(string.Format("Summary: {0} passed, {1} failed", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " -> " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void TestItemSortKey()
        {
            // Book (rank 0) < Weapon (rank 2) < Costa (rank 5)
            Assert(ItemSortKey.Compare(ItemSortKey.TypeBook, 1, "B", "b", ItemSortKey.TypeWeapon, 9, "A", "a") < 0,
                "Book must sort before Weapon regardless of rarity");
            // Same category: higher rarity first
            Assert(ItemSortKey.Compare(ItemSortKey.TypeWeapon, 8, "倚天剑", "w2", ItemSortKey.TypeWeapon, 3, "木刀", "w1") < 0,
                "Higher rarity weapon must sort before lower rarity weapon");
            // Same category & rarity: name ascending
            Assert(ItemSortKey.Compare(ItemSortKey.TypeCosta, 2, "大蟠桃", "c2", ItemSortKey.TypeCosta, 2, "小还丹", "c1") < 0,
                "Equal category/rarity must tie-break by Name ordinal");
        }

        private static void TestMoveRangeWeightedDijkstra()
        {
            // Start at (0,0), moveAbility=3. Enemy sits at (2,0).
            // Tile (1,0) is adjacent to enemy -> step cost 2.
            // Direct path (0,0)->(1,0)->(1,1) costs 2 + 1 = 3, leaving 0 move for (2,1).
            // Detour path (0,0)->(0,1)->(1,1)->(1,2) costs 1 + 1 + 1 = 3 (normal cost 1 each!).
            // Critically, (1,1) reached via (0,1) costs 2, whereas via (1,0) costs 3!
            // With moveAbility=3, (1,2) IS reachable via (0,1)->(1,1)->(1,2) (cost 3),
            // whereas vanilla unweighted BFS could visit (1,1) via (1,0) first at cost 3 and fail to reach (1,2)!
            List<GridPoint> reachable = MoveRangeSolver.ComputeReachable(
                0,
                0,
                3,
                false,
                (x, y) => !(x == 2 && y == 0),
                (x, y) => x == 2 && y == 0);

            Assert(reachable.Contains(new GridPoint(1, 2)), "Cheaper cost-1 detour must reach (1,2) at cost 3");
            Assert(reachable.Contains(new GridPoint(1, 0)), "Enemy-adjacent tile (1,0) is reachable at cost 2");
            Assert(!reachable.Contains(new GridPoint(2, 0)), "Occupied enemy tile must not be reachable");
            Assert(!reachable.Contains(new GridPoint(2, 1)), "(2,1) is adjacent to enemy (cost 2 from (1,1), total 4 > 3)");
        }

        private static void TestMoveRangeQinggongMaster()
        {
            List<GridPoint> reachable = MoveRangeSolver.ComputeReachable(
                0,
                0,
                3,
                true,
                (x, y) => !(x == 2 && y == 0),
                (x, y) => x == 2 && y == 0);

            Assert(reachable.Contains(new GridPoint(2, 1)), "Qinggong Master ignores ZOC so (2,1) costs 3 and is reachable");
        }

        private static void TestTalentSkillMatcher()
        {
            TalentDamageBonusRule[] shaolin = TalentSkillMatcher.GetMissingBonusRules(t => t == "易经伐髓", "如来千手法");
            Assert(shaolin.Length == 1 && shaolin[0].TalentName == "易经伐髓", "易经伐髓 must match 如来千手法");

            TalentDamageBonusRule[] guojing = TalentSkillMatcher.GetMissingBonusRules(t => t == "射雕英雄", "九阴神功.九阴极意");
            Assert(guojing.Length == 1 && guojing[0].TalentName == "射雕英雄", "射雕英雄 must match 九阴神功.九阴极意");

            TalentDamageBonusRule[] huangrong = TalentSkillMatcher.GetMissingBonusRules(t => t == "玲珑璇玑", "九阴白骨爪.九阴神爪");
            Assert(huangrong.Length == 1 && huangrong[0].TalentName == "玲珑璇玑", "玲珑璇玑 must match 九阴白骨爪");

            TalentDamageBonusRule[] noDouble = TalentSkillMatcher.GetMissingBonusRules(t => t == "射雕英雄", "九阴真经");
            Assert(noDouble.Length == 0, "Must never double-apply if skill name already contains 九阴真经");
        }

        private static void TestAtomicFileWriter()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "jyx_atomic_test_" + Guid.NewGuid().ToString("N"));
            string target = Path.Combine(tempDir, "Save", "autosave.xml");
            try
            {
                AtomicFileWriter.WriteTextWithBackup(target, "v1-payload");
                Assert(File.Exists(target), "Target file must exist after first write");
                Assert(File.ReadAllText(target) == "v1-payload", "First write content mismatch");
                Assert(!File.Exists(target + ".tmp"), "Temp file must be cleaned up");

                AtomicFileWriter.WriteTextWithBackup(target, "v2-payload");
                Assert(File.ReadAllText(target) == "v2-payload", "Second write content mismatch");
                Assert(File.Exists(target + ".bak"), "Backup .bak file must exist after overwrite");
                Assert(File.ReadAllText(target + ".bak") == "v1-payload", "Backup .bak must retain previous save content");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        private static void TestUiTextScaleCalculator()
        {
            Assert(UiTextScaleCalculator.NormalizeMode(-3) == UiTextScaleCalculator.ModeStandard, "Negative mode must clamp to Standard");
            Assert(UiTextScaleCalculator.NormalizeMode(99) == UiTextScaleCalculator.ModeExtraLarge, "Oversized mode must clamp to ExtraLarge");
            Assert(UiTextScaleCalculator.ComputeScaledFontSize(20, UiTextScaleCalculator.ModeStandard) == 20, "Standard mode must preserve base size");
            Assert(UiTextScaleCalculator.ComputeScaledFontSize(20, UiTextScaleCalculator.ModeLarge) == 23, "Large mode must scale 20 -> 23");
            Assert(UiTextScaleCalculator.ComputeScaledFontSize(20, UiTextScaleCalculator.ModeExtraLarge) == 26, "ExtraLarge mode must scale 20 -> 26");
            Assert(UiTextScaleCalculator.ComputeScaledFontSize(40, UiTextScaleCalculator.ModeExtraLarge, 12, 34) == 34, "Must clamp at configured maxSize");
        }

        private static void TestItemSortModes()
        {
            Assert(ItemSortKey.NextMode(ItemSortMode.CategoryThenRarity) == ItemSortMode.RarityDesc, "Next after Category must be Rarity");
            Assert(ItemSortKey.NextMode(ItemSortMode.RarityDesc) == ItemSortMode.NameAsc, "Next after Rarity must be Name");
            Assert(ItemSortKey.NextMode(ItemSortMode.NameAsc) == ItemSortMode.CategoryThenRarity, "Next after Name must wrap to Category");

            // In RarityDesc mode, a level-9 weapon sorts BEFORE a level-1 book
            Assert(ItemSortKey.Compare(
                ItemSortKey.TypeWeapon, 9, "倚天剑", "w",
                ItemSortKey.TypeBook, 1, "基本拳法", "b",
                ItemSortMode.RarityDesc) < 0, "RarityDesc must prioritize higher level over category");

            // In NameAsc mode, "A" sorts before "B" regardless of category/rarity
            Assert(ItemSortKey.Compare(
                ItemSortKey.TypeCosta, 1, "A药", "c",
                ItemSortKey.TypeBook, 9, "B书", "b",
                ItemSortMode.NameAsc) < 0, "NameAsc must sort by name first");
        }

        private static void TestStatAllocationCalculator()
        {
            Assert(StatAllocationCalculator.ComputeDelta(100, 25, 10) == 10, "Normal +10 step should allocate 10");
            Assert(StatAllocationCalculator.ComputeDelta(100, 4, 10) == 4, "Should cap at remaining leftPoints");
            Assert(StatAllocationCalculator.ComputeDelta(197, 20, 10) == 3, "Should cap at 200 manual ceiling");
            Assert(StatAllocationCalculator.ComputeDelta(200, 20, 5) == 0, "At 200 ceiling delta must be 0");
            Assert(StatAllocationCalculator.NormalizeStep(7) == 5, "Step 7 normalizes to 5");
        }
    }
}
