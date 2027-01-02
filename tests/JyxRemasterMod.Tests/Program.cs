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
            Run("LruEvictionTracker evicts least-recently-used key when capacity exceeded", TestLruEvictionTracker);
            Run("WudaoTournamentLogic progresses 5 VIP tiers and unlocks all reached VIP shops", TestWudaoTierProgression);
            Run("WudaoTournamentLogic gates WudaoDan & MasterScroll by Round, Crazy mode, and Crazy-clear carryover", TestWudaoTrainingItemUnlocks);
            Run("WudaoTournamentLogic never downgrades an already-better rank on replay", TestWudaoRankImprovement);
            Run("WudaoTournamentLogic parses gauntlet stages and caps stage picks to prevent soft-locks", TestWudaoOneUseLockReserve);
            Run("WudaoTournamentLogic serializes and parses locked character key sets cleanly", TestWudaoLockedRoleSerialization);
            Run("NpcSkillCatalog defines 19 manuals including symmetric Good/Evil Hanbing True Manuals", TestNpcSkillManualCatalog);
            Run("NpcSkillCatalog maps all 17 Canzhang scrolls across VIP1-VIP3 and enforces Lv20 Zhou Botong 2nd fight", TestNpcSkillCanzhangAndZhouGate);
            Run("HiddenBossSkillLogic partitions 5 Mojia and 2 Heiyan exclusive Lv12 manuals", TestHiddenBossCatalog);
            Run("HiddenBossSkillLogic enforces Male=Moyang, Female=Moyin, Neutral(阉人)=Both equip rules", TestHiddenBossGenderAndEunuchRule);
            Run("HiddenBossSkillLogic tracks separate per-round claim keys and clamps configurable boss HP", TestHiddenBossClaimAndHpClamp);
            Run("BattleHudLogic cycles 2-boost battle speed stages cleanly (1.8x -> 3.0x -> 4.5x -> 1.8x)", TestBattleHudSpeedCycle);
            Run("BattleHudLogic prioritizes debuffs in compact overhead pills and appends remaining rounds to hover tooltips", TestBattleHudBuffFormatting);
            Run("WorldMapMemoLogic tracks Ludingji, Tiejianmen, Wudao rank, and per-round Hidden Boss claim status", TestWorldMapMemoEvaluation);
            Run("WorldMapMemoLogic counts actionable items accurately for top-left seal badge", TestWorldMapMemoActionableCount);
            Run("TianguanRewardLogic awards next unowned Tianguan token in order and supports all-unowned mode", TestTianguanGuaranteedTokens);
            Run("TianguanRewardLogic falls back cleanly when all 5 Tianguan tokens are already owned", TestTianguanAllOwnedFallback);
            Run("TrialRolesRewardLogic counts unique non-empty trial roles ignoring vanilla leading '#'", TestTrialRolesUniqueCount);
            Run("TrialRolesRewardLogic accumulates rewards across all reached tiers (3/6/9/12/15/20+)", TestTrialRolesCumulativeRewards);
            Run("SaberExpansionCatalog defines 4 new saber skills covering Yang/Yin/Neutral, 1 internal art, and 5 Canzhangs", TestSaberSkillAndInternalCatalog);
            Run("SaberExpansionCatalog defines 5 new equipment items and 6 custom icons with safe vanilla fallbacks", TestSaberEquipmentAndIconFallbacks);
            Run("SaberExpansionCatalog defines 4 new Aoyis including 鸳鸯刀法's 绝学.仁者无敌", TestSaberAoyisAndRebalance);
            Run("SaberExpansionCatalog gates Daohuang trial at Rank 10 (VIP2+) and matches Tianguan saber towers", TestSaberAcquisitionGates);
            Run("SaberExpansionCatalog covers all 7 audited underperformer vanilla skills cleanly", TestUnderperformerRebalanceCatalog);
            Run("NewSectExpansionCatalog defines 玄火教 and 六扇门 with distinct non-overlapping world map coordinates", TestNewSectsCatalogAndCoords);
            Run("NewSectExpansionCatalog assigns distinct graduate-exclusive talents for 玄火教 and 六扇门", TestNewSectsExclusiveTalents);
            Run("NewSectExpansionCatalog defines 6 custom NPC roles with valid skills and internal arts", TestNewSectsRolesIntegrity);
            Run("NewSectExpansionCatalog provides safe vanilla high-res fallbacks for all 4 custom NPC heads + legacy aliases", TestNewSectsHeadFallbacks);
            Run("BattleSpriteRectMath maps trimmed textureRect, pivot offset, and PPU onto 2x HD atlas with zero drift", TestBattleSpriteRectMath);
            Run("PortraitVariantCatalog groups multi-variant heads and resolves selected variant paths cleanly", TestPortraitVariantGroupingAndResolution);
            Run("PortraitVariantCatalog serializes and parses per-character variant selections cleanly", TestPortraitVariantPersistenceAndCycling);
            Run("GlobalDataMergeLogic clamps save slot counts cleanly (6..50)", TestSaveSlotClamping);
            Run("GlobalDataMergeLogic unions nicks and takes max skill levels / round counters without downgrading", TestGlobalDataUnionAndMaxMerge);
            Run("BattleHudLogic maps 1-char seal glyphs and Xuan-paper hover effect explanations cleanly", TestBattleHudSealGlyphsAndXuanTooltip);
            Run("AchievementLegacyBonusLogic accumulates 10/25/45/65/80 achievement tiers cleanly", TestAchievementLegacyTiers);
            Run("AchievementLegacyBonusLogic applies catch-up EXP below maxRound, stops at frontier, and adds round supplies", TestCatchUpAndRoundMilestones);
            Run("YuanbaoDropLogic scales normal battle rate/quantity and Zhenlongqiju bonus by difficulty & Round", TestYuanbaoDropScaling);
            Run("TianguanRewardLogic maps the 4 missing vanilla Tianguan tower keys to exact achievement nicks", TestTianguanMissingAchievementMapping);
            Run("AchievementRegistryCatalog registers 7 vanilla + 2 new-sect hidden titles with unique keys", TestAchievementRegistryCatalog);
            Run("AchievementLegacyBonusLogic Tier 100 grants heirloom 百战侠名佩, training supplies, and companion catch-up", TestTier100HeirloomBonus);
            Run("AchievementHintLogic filters unlocked/missing entries and provides route hints", TestAchievementHintLogic);
            Run("InternalSkillExpansionLogic gates Zhenlong hard 8..10 internal Canzhang drops at R11+ and excludes hidden bosses", TestInternalSkillExpansionLogic);
            Run("GuestHeroEventsLogic validates portrait mappings and Wudang Taiji quiz answers", TestGuestHeroEventsLogic);
            Run("LevelBreakthroughLogic scales caps R11=30, R21=35, R31=40 and Lv25/Lv30 damage bonuses", TestLevelBreakthroughLogic);
            Run("ItemRarityLogic expands R11+ slots to 6 and maps World A seal stamps & titles cleanly", TestItemRarityLogic);
            Run("WorldMapMemoLogic builds 6-item per-round repeatable challenge checklist accurately", TestPerRoundChecklist);
            Run("TongfuMinigameLogic parses _tfkz acquired unique items ignoring empty tokens", TestTongfuParseAcquiredUniqueItems);
            Run("TongfuMinigameLogic maps Dodge elapsed seconds to exact tiers and progress ratios", TestTongfuDodgeTiersAndProgress);
            Run("TongfuMinigameLogic keeps acquired unique item names visible in Dodge tier summaries", TestTongfuDodgeSummaryKeepsAcquiredNames);
            Run("TongfuMinigameLogic computes WhacAMole countdown ratio and unique loot checklist", TestTongfuWhacAMoleCountdownAndChecklist);
            Run("AutoDiceRollerLogic mirrors vanilla +10x3 and +1x10 (+40 total pool) formula", TestAutoDiceBonusPool);
            Run("AutoDiceRollerLogic flags impossible targets above base+40", TestAutoDiceImpossibleTargets);
            Run("AutoDiceRollerLogic supports AND/OR matching and keeps Top 3 candidates", TestAutoDiceSimulateTop3);
            Run("TongfuMinigameLogic prioritizes unowned uniques and weights 雷震剑法秘籍 at 3x", TestTongfuWeightedPool);
            Run("WudaoTournamentLogic rebalances Canzhang VIP shop prices (Plan B: 20/12/8/4)", TestWudaoCanzhangRebalance);
            Run("RefiningLogic enables dynamic pool coexistence, enforces 2-slot cap, and applies 3x focus weights", TestRefiningLogic);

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

        private static void TestLruEvictionTracker()
        {
            LruEvictionTracker lru = new LruEvictionTracker(3);
            Assert(lru.Touch("Maps/a") == null, "1st entry must not evict");
            Assert(lru.Touch("Maps/b") == null, "2nd entry must not evict");
            Assert(lru.Touch("Maps/c") == null, "3rd entry must not evict");
            // Refresh Maps/a so Maps/b becomes least-recently-used
            Assert(lru.Touch("Maps/a") == null, "Touching existing entry must not evict");
            string evicted = lru.Touch("Maps/d");
            Assert(evicted == "Maps/b", "Expected Maps/b to be evicted, got: " + evicted);
            Assert(lru.Count == 3 && !lru.Contains("Maps/b") && lru.Contains("Maps/a") && lru.Contains("Maps/d"),
                "Tracker must retain 3 most recently used keys");
        }

        private static void TestWudaoTierProgression()
        {
            Assert(WudaoTournamentLogic.GetNextPromotionTier(-1).VipLevel == 5, "Unranked next tier must be VIP5");
            Assert(WudaoTournamentLogic.GetNextPromotionTier(500).VipLevel == 4, "Rank 500 next tier must be VIP4");
            Assert(WudaoTournamentLogic.GetNextPromotionTier(100).VipLevel == 3, "Rank 100 next tier must be VIP3");
            Assert(WudaoTournamentLogic.GetNextPromotionTier(50).VipLevel == 2, "Rank 50 next tier must be VIP2");
            Assert(WudaoTournamentLogic.GetNextPromotionTier(10).VipLevel == 1, "Rank 10 next tier must be VIP1");
            Assert(WudaoTournamentLogic.GetNextPromotionTier(1) == null, "Rank 1 must have no remaining promotion tier");

            int[] unrankedVips = WudaoTournamentLogic.GetUnlockedVipLevels(-1);
            Assert(unrankedVips.Length == 0, "Unranked must unlock 0 VIP shops");

            int[] r50Vips = WudaoTournamentLogic.GetUnlockedVipLevels(50);
            Assert(r50Vips.Length == 3 && r50Vips[0] == 3 && r50Vips[2] == 5, "Rank 50 must unlock VIP3, VIP4, VIP5");

            int[] r1Vips = WudaoTournamentLogic.GetUnlockedVipLevels(1);
            Assert(r1Vips.Length == 5 && r1Vips[0] == 1 && r1Vips[4] == 5, "Rank 1 must unlock all 5 VIP shops (VIP1..VIP5)");
        }

        private static void TestWudaoTrainingItemUnlocks()
        {
            // WudaoDan: Crazy or CrazyCleared -> Round 2+; Hard/Normal without Crazy clear -> Round 3+
            Assert(!WudaoTournamentLogic.IsWudaoDanUnlocked(1, "crazy", false), "Round 1 Crazy must not unlock WudaoDan");
            Assert(WudaoTournamentLogic.IsWudaoDanUnlocked(2, "crazy", false), "Round 2 Crazy must unlock WudaoDan");
            Assert(!WudaoTournamentLogic.IsWudaoDanUnlocked(2, "hard", false), "Round 2 Hard without Crazy clear must not unlock WudaoDan");
            Assert(WudaoTournamentLogic.IsWudaoDanUnlocked(2, "hard", true), "Round 2 Hard WITH prior Crazy clear must unlock WudaoDan");
            Assert(WudaoTournamentLogic.IsWudaoDanUnlocked(3, "hard", false), "Round 3 Hard must unlock WudaoDan");

            // MasterScroll: Crazy or CrazyCleared -> Round 4+; Hard/Normal without Crazy clear -> Round 6+
            Assert(!WudaoTournamentLogic.IsMasterScrollUnlocked(3, "crazy", false), "Round 3 Crazy must not unlock MasterScroll");
            Assert(WudaoTournamentLogic.IsMasterScrollUnlocked(4, "crazy", false), "Round 4 Crazy must unlock MasterScroll");
            Assert(!WudaoTournamentLogic.IsMasterScrollUnlocked(5, "hard", false), "Round 5 Hard without Crazy clear must not unlock MasterScroll");
            Assert(WudaoTournamentLogic.IsMasterScrollUnlocked(4, "hard", true), "Round 4 Hard WITH prior Crazy clear must unlock MasterScroll");
            Assert(WudaoTournamentLogic.IsMasterScrollUnlocked(6, "hard", false), "Round 6 Hard must unlock MasterScroll");
        }

        private static void TestWudaoRankImprovement()
        {
            Assert(WudaoTournamentLogic.ComputeImprovedRank(-1, 500) == 500, "Unranked -> 500");
            Assert(WudaoTournamentLogic.ComputeImprovedRank(500, 100) == 100, "500 -> 100");
            Assert(WudaoTournamentLogic.ComputeImprovedRank(1, 500) == 1, "Replaying VIP5 at Rank 1 must keep Rank 1");
        }

        private static void TestWudaoOneUseLockReserve()
        {
            Assert(WudaoTournamentLogic.IsWudaoGauntletBattleKey("wudao_t3_2"), "wudao_t3_2 must be recognized as gauntlet battle");
            Assert(!WudaoTournamentLogic.IsWudaoGauntletBattleKey("wudao_free_3v3"), "Free battle must not enforce gauntlet lock");
            Assert(WudaoTournamentLogic.GetGauntletStageNumber("wudao_t5_3") == 3, "Stage suffix _3 must parse as 3");
            Assert(WudaoTournamentLogic.GetRemainingBattlesAfterStage(1) == 2, "After stage 1, 2 battles remain");
            Assert(WudaoTournamentLogic.GetRemainingBattlesAfterStage(3) == 0, "After stage 3, 0 battles remain");

            // 9 eligible teammates on stage 1 (3 slots, 2 remaining battles): can deploy full 3
            Assert(WudaoTournamentLogic.GetMaxAllowedSelectionsForStage(3, 9, 2) == 3, "9 eligible allows full 3 on stage 1");
            // 4 eligible teammates on stage 1 (3 slots, 2 remaining battles): capped at 2 to reserve 1+1
            Assert(WudaoTournamentLogic.GetMaxAllowedSelectionsForStage(3, 4, 2) == 2, "4 eligible must cap stage 1 at 2");
            // 3 eligible teammates on stage 1 (3 slots, 2 remaining battles): capped at 1 to reserve 1+1
            Assert(WudaoTournamentLogic.GetMaxAllowedSelectionsForStage(3, 3, 2) == 1, "3 eligible must cap stage 1 at 1");
            // 2 eligible teammates on stage 1 (2 remaining battles): cannot field 3 distinct stages -> 0
            Assert(WudaoTournamentLogic.GetMaxAllowedSelectionsForStage(3, 2, 2) == 0, "2 eligible cannot cover 3 stages");
        }

        private static void TestWudaoLockedRoleSerialization()
        {
            HashSet<string> keys = WudaoTournamentLogic.ParseUsedRoleKeys("主角#郭襄#铃兰#主角");
            Assert(keys.Count == 3 && keys.Contains("主角") && keys.Contains("郭襄") && keys.Contains("铃兰"),
                "ParseUsedRoleKeys must deduplicate and trim keys");
            string serialized = WudaoTournamentLogic.SerializeUsedRoleKeys(keys);
            HashSet<string> roundTrip = WudaoTournamentLogic.ParseUsedRoleKeys(serialized);
            Assert(roundTrip.Count == 3 && roundTrip.Contains("郭襄"), "Round-trip serialization must preserve all keys");
        }

        private static void TestNpcSkillManualCatalog()
        {
            Assert(NpcSkillCatalog.Manuals.Length == 19, "Expected 19 manuals (17 standard + 2 True Manuals)");
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            bool hasHanbingQiTrue = false;
            bool hasHanbingZhangTrue = false;
            for (int i = 0; i < NpcSkillCatalog.Manuals.Length; i++)
            {
                NpcManualSpec m = NpcSkillCatalog.Manuals[i];
                Assert(names.Add(m.ItemName), "Duplicate manual item name: " + m.ItemName);
                if (m.ItemName == "寒冰真气真本" && m.IsInternalSkill && m.TeachMaxLevel == 13) hasHanbingQiTrue = true;
                if (m.ItemName == "寒冰神掌真本" && !m.IsInternalSkill && m.TeachMaxLevel == 13) hasHanbingZhangTrue = true;
            }
            Assert(hasHanbingQiTrue && hasHanbingZhangTrue, "Both symmetric Hanbing True Manuals (Lv13) must be defined");
        }

        private static void TestNpcSkillCanzhangAndZhouGate()
        {
            Assert(NpcSkillCatalog.VipCanzhangs.Length == 17, "Expected 17 Canzhang shop listings");
            for (int i = 0; i < NpcSkillCatalog.VipCanzhangs.Length; i++)
            {
                NpcCanzhangShopSpec cz = NpcSkillCatalog.VipCanzhangs[i];
                Assert(cz.VipLevel >= 1 && cz.VipLevel <= 3, "VIP level must be 1..3 for " + cz.SkillName);
                Assert(cz.CanzhangItemName.EndsWith("残章", StringComparison.Ordinal), "Canzhang name must end with 残章");
            }

            Assert(!NpcSkillCatalog.CanChallengeSeriousZhouBotong(false, 30), "Must beat 1st spar before 2nd Zhou Botong fight");
            Assert(!NpcSkillCatalog.CanChallengeSeriousZhouBotong(true, 19), "Must reach Lv20 before 2nd Zhou Botong fight");
            Assert(NpcSkillCatalog.CanChallengeSeriousZhouBotong(true, 20), "Lv20 after 1st win unlocks 2nd Zhou Botong fight");
            Assert(NpcSkillCatalog.GetOnceEverStoryUnlockKey("七伤拳") == "jyx_mod_story_unlock_七伤拳",
                "Once-ever story unlock key must be deterministic");
        }

        private static void TestHiddenBossCatalog()
        {
            Assert(HiddenBossSkillLogic.AllSpecs.Length == 7, "Expected 7 hidden-boss exclusive skills");
            HiddenBossSkillSpec[] mojia = HiddenBossSkillLogic.GetSpecsByGroup(BossSkillGroup.Mojia);
            HiddenBossSkillSpec[] heiyan = HiddenBossSkillLogic.GetSpecsByGroup(BossSkillGroup.Heiyan);
            Assert(mojia.Length == 5, "Mojia group must have 5 skills");
            Assert(heiyan.Length == 2, "Heiyan group must have 2 skills");
            for (int i = 0; i < HiddenBossSkillLogic.AllSpecs.Length; i++)
            {
                HiddenBossSkillSpec s = HiddenBossSkillLogic.AllSpecs[i];
                Assert(s.TeachMaxLevel == 12, "Hidden boss manual must teach Lv12: " + s.ManualItemName);
                Assert(s.CanzhangItemName == s.SkillName + "残章", "Canzhang suffix mismatch for " + s.SkillName);
            }
        }

        private static void TestHiddenBossGenderAndEunuchRule()
        {
            // Male (isFemale=false, isEunuch=false) -> 墨阳 OK, 墨阴 NG
            Assert(HiddenBossSkillLogic.CanRoleEquipManual("墨阳神功秘本", false, false), "Male must be able to equip 墨阳神功秘本");
            Assert(!HiddenBossSkillLogic.CanRoleEquipManual("墨阴神功秘本", false, false), "Male must NOT equip 墨阴神功秘本");

            // Female (isFemale=true, isEunuch=false) -> 墨阴 OK, 墨阳 NG
            Assert(HiddenBossSkillLogic.CanRoleEquipManual("墨阴神功秘本", true, false), "Female must be able to equip 墨阴神功秘本");
            Assert(!HiddenBossSkillLogic.CanRoleEquipManual("墨阳神功秘本", true, false), "Female must NOT equip 墨阳神功秘本");

            // Neutral / Eunuch (isEunuch=true) -> BOTH OK regardless of Female flag
            Assert(HiddenBossSkillLogic.CanRoleEquipManual("墨阳神功秘本", false, true), "Eunuch must be able to equip 墨阳神功秘本");
            Assert(HiddenBossSkillLogic.CanRoleEquipManual("墨阴神功秘本", false, true), "Eunuch must be able to equip 墨阴神功秘本");
            Assert(HiddenBossSkillLogic.CanRoleEquipManual("墨阳神功秘本", true, true), "Eunuch (female flag) must be able to equip 墨阳神功秘本");

            // Non-gendered manuals -> Everyone OK
            Assert(HiddenBossSkillLogic.CanRoleEquipManual("墨拳秘本", true, false), "Non-gendered manual must allow everyone");
            Assert(HiddenBossSkillLogic.CanRoleEquipManual("黑炎心法秘本", false, false), "Non-gendered manual must allow everyone");
            Assert(HiddenBossSkillLogic.GetGenderRequirementText("墨阴神功秘本").Contains("阉人"), "EquipCase hint must mention 阉人");
        }

        private static void TestHiddenBossClaimAndHpClamp()
        {
            Assert(HiddenBossSkillLogic.GetRewardClaimKey(BossSkillGroup.Mojia) != HiddenBossSkillLogic.GetRewardClaimKey(BossSkillGroup.Heiyan),
                "Mojia and Heiyan must use separate per-round claim keys");
            Assert(HiddenBossSkillLogic.ClampBossHp(35000, 35000) == 35000, "Valid HP must stay unchanged");
            Assert(HiddenBossSkillLogic.ClampBossHp(0, 20000) == 20000, "Zero HP must fall back to default");
            Assert(HiddenBossSkillLogic.ClampBossHp(100, 20000) == HiddenBossSkillLogic.MinBossBaseHp, "Too low HP must clamp to min");
            Assert(HiddenBossSkillLogic.ClampBossHp(999999, 35000) == HiddenBossSkillLogic.MaxBossBaseHp, "Too high HP must clamp to max");
        }

        private static void TestBattleHudSpeedCycle()
        {
            Assert(BattleHudLogic.CycleNextStage(BattleHudLogic.StageNormal) == BattleHudLogic.StageFast1, "Normal -> Fast1");
            Assert(BattleHudLogic.CycleNextStage(BattleHudLogic.StageFast1) == BattleHudLogic.StageFast2, "Fast1 -> Fast2");
            Assert(BattleHudLogic.CycleNextStage(BattleHudLogic.StageFast2) == BattleHudLogic.StageNormal, "Fast2 -> Normal");

            Assert(Math.Abs(BattleHudLogic.GetTimeScaleForStage(0, 4.5f) - 1.8f) < 0.001f, "Stage 0 must be 1.8x");
            Assert(Math.Abs(BattleHudLogic.GetTimeScaleForStage(1, 4.5f) - 3.0f) < 0.001f, "Stage 1 must be 3.0x");
            Assert(Math.Abs(BattleHudLogic.GetTimeScaleForStage(2, 4.5f) - 4.5f) < 0.001f, "Stage 2 must be 4.5x");
            Assert(Math.Abs(BattleHudLogic.GetTimeScaleForStage(2, 6.0f) - 6.0f) < 0.001f, "Stage 2 respects 6.0x config");
            Assert(BattleHudLogic.FormatSpeedLabel(2, 4.5f) == "倍速 4.5x", "Speed label format mismatch");
        }

        private static void TestBattleHudBuffFormatting()
        {
            List<BuffHudSnapshot> list = new List<BuffHudSnapshot>
            {
                new BuffHudSnapshot("攻击强化", 3, 2, false),
                new BuffHudSnapshot("中毒", 4, 3, true),
                new BuffHudSnapshot("破甲", 2, 2, true),
                new BuffHudSnapshot("护盾", 3, 1, false)
            };

            string overhead = BattleHudLogic.FormatOverheadBuffText(list, 3);
            Assert(overhead.IndexOf("中毒4(3)", StringComparison.Ordinal) < overhead.IndexOf("攻强3(2)", StringComparison.Ordinal),
                "Debuffs must appear before buffs in overhead text");
            Assert(overhead.Contains("+1"), "Overflow indicator (+1) must appear when exceeding maxDisplayed");

            string tooltip = BattleHudLogic.FormatTooltipBuffText(list);
            Assert(tooltip.Contains("攻击强化 3（剩2回）"), "Hover tooltip must include full name and remaining turns");
            Assert(tooltip.Contains("中毒 4（剩3回）"), "Hover tooltip must include debuff remaining turns");
            Assert(BattleHudLogic.FormatOverheadBuffText(new List<BuffHudSnapshot>()) == string.Empty, "Empty buff list must render empty");
        }

        private static void TestWorldMapMemoEvaluation()
        {
            HashSet<string> flags = new HashSet<string> { "鹿鼎记_皇宫太后7", "bixuejianShyou_铁剑门3", "笑傲江湖_吸星大法" };
            MemoEntry[] entries = WorldMapMemoLogic.BuildEntries(2, 10, k => flags.Contains(k), false, false);
            Assert(entries.Length == 13, "Expected 13 World Map memo entries (11 scrollable storylines/Wudao + 2 hidden bosses)");
            Assert(entries[0].Title == "鹿鼎记支线" && entries[0].BadgeText == "进行中", "Ludingji late stage mismatch");
            Assert(entries[1].Title == "碧血剑・铁剑门" && entries[1].BadgeText == "秘籍已得", "Tiejianmen manual stage mismatch");
            Assert(entries[2].Title == "离线武道大会" && entries[2].BadgeText == "Rank 10", "Wudao Rank 10 mismatch");
            Assert(entries[6].Title == "笑傲江湖" && entries[6].BadgeKind == MemoBadgeKind.Done, "Xiaoao finished mismatch");
            Assert(entries[11].Title == "墨家・魔君残影" && entries[11].BadgeKind == MemoBadgeKind.Locked, "Mojia must be locked below Rank 1");
            Assert(entries[12].Title == "黑炎・黑炎使者" && entries[12].BadgeKind == MemoBadgeKind.Actionable, "Heiyan must be actionable on Round 2+");
        }

        private static void TestWorldMapMemoActionableCount()
        {
            MemoEntry[] r2Rank1Unclaimed = WorldMapMemoLogic.BuildEntries(2, 1, _ => false, false, false);
            Assert(WorldMapMemoLogic.CountActionable(r2Rank1Unclaimed) == 2, "Round 2 + Rank 1 unclaimed must show 2 actionable bosses");

            MemoEntry[] r2Rank1BothClaimed = WorldMapMemoLogic.BuildEntries(2, 1, _ => false, true, true);
            Assert(WorldMapMemoLogic.CountActionable(r2Rank1BothClaimed) == 0, "Once both bosses claimed at Rank 1, actionable count must be 0");
        }

        private static void TestTianguanGuaranteedTokens()
        {
            HashSet<string> owned = new HashSet<string> { "天关.决战光明顶之证", "天关.林平之的复仇" };
            string[] single = TianguanRewardLogic.PickGuaranteedTokens(t => owned.Contains(t), false, 0);
            Assert(single.Length == 1 && single[0] == "天关.血战少室山", "Must pick next unowned token in order");

            string[] allMissing = TianguanRewardLogic.PickGuaranteedTokens(t => owned.Contains(t), true, 0);
            Assert(allMissing.Length == 3 && allMissing[0] == "天关.血战少室山" && allMissing[2] == "天关.越女剑",
                "GrantAllUnowned mode must return all 3 remaining missing tokens");
        }

        private static void TestTianguanAllOwnedFallback()
        {
            string[] fallback = TianguanRewardLogic.PickGuaranteedTokens(_ => true, false, 3);
            Assert(fallback.Length == 1 && fallback[0] == TianguanRewardLogic.AllTianguanTokens[3],
                "When all 5 tokens are already owned, must still guarantee 1 token deterministically");
        }

        private static void TestTrialRolesUniqueCount()
        {
            Assert(TrialRolesRewardLogic.CountCompletedTrialRoles("") == 0, "Empty string must count as 0");
            Assert(TrialRolesRewardLogic.CountCompletedTrialRoles("#主角#杨过") == 2, "Leading '#' must not inflate count to 3");
            Assert(TrialRolesRewardLogic.CountCompletedTrialRoles("#主角#杨过#小龙女#杨过#") == 3, "Duplicates and trailing '#' must be ignored");
        }

        private static void TestTrialRolesCumulativeRewards()
        {
            Assert(TrialRolesRewardLogic.GetCumulativeRewardItems(2).Length == 0, "Below 3 must grant 0 items");
            Assert(TrialRolesRewardLogic.GetCumulativeRewardItems(3).Length == 2, "3 roles -> 2 items (tier 3)");
            Assert(TrialRolesRewardLogic.GetCumulativeRewardItems(6).Length == 4, "6 roles -> 4 items (tiers 3+6)");
            Assert(TrialRolesRewardLogic.GetCumulativeRewardItems(9).Length == 7, "9 roles -> 7 items (tiers 3+6+9)");
            Assert(TrialRolesRewardLogic.GetCumulativeRewardItems(12).Length == 10, "12 roles -> 10 items (tiers 3..12)");
            Assert(TrialRolesRewardLogic.GetCumulativeRewardItems(15).Length == 12, "15 roles -> 12 items (tiers 3..15)");
            string[] all20 = TrialRolesRewardLogic.GetCumulativeRewardItems(20);
            Assert(all20.Length == 13 && all20[0] == "王母蟠桃" && all20[12] == "真葵花宝典",
                "20+ roles must accumulate all 13 items from 王母蟠桃 through 真葵花宝典");
        }

        private static void TestSaberSkillAndInternalCatalog()
        {
            Assert(SaberExpansionCatalog.NewSaberSkills.Length == 4, "Expected 4 new saber skills");
            Assert(SaberExpansionCatalog.NewInternalSkills.Length == 1 && SaberExpansionCatalog.NewInternalSkills[0].Name == "玄阳离火功",
                "Expected 玄阳离火功 internal skill");
            Assert(SaberExpansionCatalog.NewManuals.Length == 5, "Expected 5 new manuals matching 4 saber + 1 internal");
            Assert(SaberExpansionCatalog.VipCanzhangs.Length == 5, "Expected 5 VIP Canzhang scrolls");

            bool hasYang = false;
            bool hasYin = false;
            for (int i = 0; i < SaberExpansionCatalog.NewSaberSkills.Length; i++)
            {
                SaberSkillSpec s = SaberExpansionCatalog.NewSaberSkills[i];
                Assert(s.Unique != null, "Every new saber skill must include a Unique skill: " + s.Name);
                if (s.Suit == "1") hasYang = true;
                if (s.Suit == "-1") hasYin = true;
            }
            Assert(hasYang && hasYin, "New saber skills must fill both Yang-100% and Yin-100% top-tier gaps");
        }

        private static void TestSaberEquipmentAndIconFallbacks()
        {
            Assert(SaberExpansionCatalog.NewEquipItems.Length == 5, "Expected 5 new saber equipment items");
            Assert(SaberExpansionCatalog.CustomIcons.Length == 6, "Expected 6 custom icons (5 new + 冷月宝刀 upgrade)");

            string fb;
            Assert(SaberExpansionCatalog.TryGetIconFallback("物品.冷月宝刀", out fb) && fb == "物品.屠龙刀",
                "冷月宝刀 must fall back safely to 物品.屠龙刀 until custom PNG is deployed");
            Assert(SaberExpansionCatalog.TryGetIconFallback("物品.青龙偃月刀", out fb) && fb == "物品.屠龙刀",
                "青龙偃月刀 must fall back safely to 物品.屠龙刀");
            Assert(!SaberExpansionCatalog.TryGetIconFallback("物品.不存在", out fb),
                "Unknown key must return false");
        }

        private static void TestSaberAoyisAndRebalance()
        {
            bool foundRenzhe = false;
            bool foundPili = false;
            for (int i = 0; i < SaberExpansionCatalog.NewAoyis.Length; i++)
            {
                SaberAoyiSpec a = SaberExpansionCatalog.NewAoyis[i];
                if (a.Name == "绝学.仁者无敌" && a.StartSkill == "鸳鸯刀法" && a.IsRebalanceOnly)
                {
                    foundRenzhe = true;
                }
                if (a.Name == "霸刀绝学.霹雳惊雷" && a.StartSkill == "霹雳霸刀" && !a.IsRebalanceOnly)
                {
                    foundPili = true;
                }
            }
            Assert(foundRenzhe, "Must define 绝学.仁者无敌 for vanilla 鸳鸯刀法");
            Assert(foundPili, "Must define 霸刀绝学.霹雳惊雷 for 霹雳霸刀");
        }

        private static void TestSaberAcquisitionGates()
        {
            Assert(!SaberExpansionCatalog.CanChallengeDaohuangTrial(-1), "Unranked cannot challenge Daohuang trial");
            Assert(!SaberExpansionCatalog.CanChallengeDaohuangTrial(50), "Rank 50 (VIP3) cannot challenge Daohuang trial");
            Assert(SaberExpansionCatalog.CanChallengeDaohuangTrial(10), "Rank 10 (VIP2) must unlock Daohuang trial");
            Assert(SaberExpansionCatalog.CanChallengeDaohuangTrial(1), "Rank 1 (VIP1) must unlock Daohuang trial");

            Assert(SaberExpansionCatalog.IsSaberTianguanTowerKey("血战少室山"), "血战少室山 must trigger saber Tianguan bonus");
            Assert(SaberExpansionCatalog.IsSaberTianguanTowerKey("决战光明顶"), "决战光明顶 must trigger saber Tianguan bonus");
            Assert(!SaberExpansionCatalog.IsSaberTianguanTowerKey("江湖异人"), "江湖异人 must not trigger saber Tianguan bonus");
        }

        private static void TestUnderperformerRebalanceCatalog()
        {
            Assert(SaberExpansionCatalog.UnderperformerRebalances.Length == 7, "Expected 7 audited underperformer skills");
            bool foundRanmuUnique = false;
            bool foundTianshan = false;
            for (int i = 0; i < SaberExpansionCatalog.UnderperformerRebalances.Length; i++)
            {
                SkillRebalanceSpec r = SaberExpansionCatalog.UnderperformerRebalances[i];
                if (r.SkillName == "燃木刀法" && r.AddUniqueSpec != null && r.AddUniqueSpec.Name == "燃木刀法.炽炎焚空")
                {
                    foundRanmuUnique = true;
                }
                if (r.SkillName == "天山剑法" && r.BuffUniqueName == "天山剑法.白莲" && r.BuffUniqueNewPowerAdd == "2")
                {
                    foundTianshan = true;
                }
            }
            Assert(foundRanmuUnique, "燃木刀法 rebalance must attach 燃木刀法.炽炎焚空 unique skill");
            Assert(foundTianshan, "天山剑法 rebalance must lift 白莲 poweradd to 2");
        }

        private static void TestNewSectsCatalogAndCoords()
        {
            Assert(NewSectExpansionCatalog.NewSects.Length == 2, "Expected 2 new playable sects (玄火教 & 六扇门)");
            Assert(NewSectExpansionCatalog.IsCustomSectName("玄火教"), "玄火教 must be recognized as custom sect");
            Assert(NewSectExpansionCatalog.IsCustomSectName("六扇门"), "六扇门 must be recognized as custom sect");
            Assert(!NewSectExpansionCatalog.IsCustomSectName("武当派"), "Vanilla sect must return false");

            NewSectSpec xh = NewSectExpansionCatalog.NewSects[0];
            NewSectSpec ls = NewSectExpansionCatalog.NewSects[1];
            Assert(xh.BigMapX != ls.BigMapX && xh.BigMapY != ls.BigMapY, "Sect world map positions must be distinct");
            Assert(xh.EntryStory == "门派玄火教_入门" && ls.EntryStory == "门派六扇门_入门", "Entry story keys mismatch");
        }

        private static void TestNewSectsExclusiveTalents()
        {
            string[] xhTalents = NewSectExpansionCatalog.GetExclusiveTalents("玄火教");
            string[] lsTalents = NewSectExpansionCatalog.GetExclusiveTalents("六扇门");
            Assert(xhTalents.Length == 2 && xhTalents[0] == "至刚至阳" && xhTalents[1] == "刀法增益",
                "玄火教 exclusive graduate talents mismatch");
            Assert(lsTalents.Length == 2 && lsTalents[0] == "追魂" && lsTalents[1] == "鬼魅",
                "六扇门 exclusive graduate talents mismatch");
        }

        private static void TestNewSectsRolesIntegrity()
        {
            Assert(NewSectExpansionCatalog.NewSectRoles.Length == 6, "Expected 6 custom sect NPC roles");
            for (int i = 0; i < NewSectExpansionCatalog.NewSectRoles.Length; i++)
            {
                NewSectRoleSpec r = NewSectExpansionCatalog.NewSectRoles[i];
                Assert(r.MaxHp >= 2000 && r.SkillPairs.Length >= 2, "Role must have valid HP and >=2 skills: " + r.Key);
            }
        }

        private static void TestNewSectsHeadFallbacks()
        {
            Assert(NewSectExpansionCatalog.CustomNpcHeads.Length == 6, "Expected 4 Wiki NPC heads + 2 legacy aliases");
            string fb;
            Assert(NewSectExpansionCatalog.TryGetHeadFallback("头像.瑶姬", out fb) && fb == "头像.任盈盈",
                "瑶姬 portrait must fall back safely to 任盈盈");
            Assert(NewSectExpansionCatalog.TryGetHeadFallback("头像.玄离", out fb) && fb == "头像.任我行",
                "玄离 portrait must fall back safely to 任我行");
            Assert(NewSectExpansionCatalog.TryGetHeadFallback("头像.刘雄", out fb) && fb == "头像.左冷禅",
                "刘雄 portrait must fall back safely to 左冷禅");
            Assert(NewSectExpansionCatalog.TryGetHeadFallback("头像.冷无情", out fb) && fb == "头像.胡斐",
                "冷无情 portrait must fall back safely to 胡斐");
            Assert(NewSectExpansionCatalog.TryGetHeadFallback("头像.玄火教主", out fb) && fb == "头像.任我行",
                "Legacy 玄火教主 alias must remain valid");
            Assert(!NewSectExpansionCatalog.TryGetHeadFallback("头像.不存在", out fb),
                "Unknown portrait key must return false");
        }

        private static void TestBattleSpriteRectMath()
        {
            HdSpriteRectParams p = BattleSpriteRectMath.ComputeScaledSpriteParams(
                240f, 120f, 80f, 160f,
                110f, 30f,
                150f, 70f,
                1f,
                2f, 2f,
                2048, 1024);

            Assert(Math.Abs(p.RectX - 480f) < 0.01f && Math.Abs(p.RectY - 240f) < 0.01f, "Scaled rect origin mismatch");
            Assert(Math.Abs(p.RectWidth - 160f) < 0.01f && Math.Abs(p.RectHeight - 320f) < 0.01f, "Scaled rect size mismatch");
            Assert(Math.Abs(p.NormPivotX - 0.5f) < 0.001f && Math.Abs(p.NormPivotY - 0.25f) < 0.001f,
                "Trimmed-relative normalized pivot must keep feet locked to ground");
            Assert(Math.Abs(p.PixelsPerUnit - 2f) < 0.001f, "PPU must scale 2x so world size stays identical");
            Assert(BattleHudLogic.FormatCompactSpeedLabel(BattleHudLogic.StageNormal, 4.5f) == "1.8x", "Compact normal speed label mismatch");
            Assert(BattleHudLogic.FormatCompactSpeedLabel(BattleHudLogic.StageFast2, 4.5f) == "» 4.5x", "Compact fast speed label mismatch");
        }

        private static void TestPortraitVariantGroupingAndResolution()
        {
            string[] files =
            {
                "renyingying",
                "mod_yaoji",
                "mod_yaoji_v2",
                "mod_xuanli_v2",
                "mod_xuanli",
                "mod_xuanli_v3",
                "single_only"
            };

            PortraitVariantGroup[] groups = PortraitVariantCatalog.BuildMultiVariantGroups(files);
            Assert(groups.Length == 2, "Only characters with >=2 variants must be returned");
            Assert(groups[0].BaseKey == "mod_xuanli" && groups[0].VariantCount == 3, "mod_xuanli should have 3 sorted variants");
            Assert(groups[0].VariantRelativePaths[0] == "Heads/mod_xuanli"
                && groups[0].VariantRelativePaths[1] == "Heads/mod_xuanli_v2"
                && groups[0].VariantRelativePaths[2] == "Heads/mod_xuanli_v3",
                "Variants must be sorted ascending by version number");

            Dictionary<string, string[]> map = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < groups.Length; i++) map[groups[i].BaseKey] = groups[i].VariantRelativePaths;

            string resolvedV2 = PortraitVariantCatalog.ResolveEffectiveRelativePath(
                "Heads/mod_yaoji",
                k => map.ContainsKey(k) ? map[k] : null,
                k => 1);
            Assert(resolvedV2 == "Heads/mod_yaoji_v2", "Selected index 1 must resolve to _v2");

            string explicitV2 = PortraitVariantCatalog.ResolveEffectiveRelativePath(
                "Heads/mod_yaoji_v2",
                k => map.ContainsKey(k) ? map[k] : null,
                k => 0);
            Assert(explicitV2 == "Heads/mod_yaoji_v2", "Explicit _v2 request must pass through verbatim");

            string nonHead = PortraitVariantCatalog.ResolveEffectiveRelativePath(
                "Items/W_xuanhuoduanyudao",
                k => map.ContainsKey(k) ? map[k] : null,
                k => 1);
            Assert(nonHead == "Items/W_xuanhuoduanyudao", "Non-Head paths must not be rewritten");
        }

        private static void TestPortraitVariantPersistenceAndCycling()
        {
            Assert(PortraitVariantCatalog.CycleVariantIndex(0, 2, 1) == 1, "Forward cycle 0->1");
            Assert(PortraitVariantCatalog.CycleVariantIndex(1, 2, 1) == 0, "Forward wrap 1->0");
            Assert(PortraitVariantCatalog.CycleVariantIndex(0, 3, -1) == 2, "Backward wrap 0->2");

            Dictionary<string, int> prefs = new Dictionary<string, int>
            {
                { "mod_yaoji", 1 },
                { "mod_xuanli", 0 },
                { "mod_lengwuqing", 2 }
            };
            string text = PortraitVariantCatalog.SerializeSelections(prefs);
            Dictionary<string, int> parsed = PortraitVariantCatalog.ParseSelections(text);
            Assert(!parsed.ContainsKey("mod_xuanli"), "Default index 0 should be omitted from persisted text");
            Assert(parsed["mod_yaoji"] == 1 && parsed["mod_lengwuqing"] == 2, "Non-default selections must round-trip cleanly");
        }

        private static void TestSaveSlotClamping()
        {
            Assert(GlobalDataMergeLogic.ClampSaveSlotCount(2) == 6, "Below min must clamp to 6");
            Assert(GlobalDataMergeLogic.ClampSaveSlotCount(24) == 24, "Valid default 24 must stay 24");
            Assert(GlobalDataMergeLogic.ClampSaveSlotCount(99) == 50, "Above max must clamp to 50");
        }

        private static void TestGlobalDataUnionAndMaxMerge()
        {
            List<string> nicks = new List<string> { "初出茅庐" };
            Dictionary<string, string> kvs = new Dictionary<string, string>
            {
                { "max_round", "2" },
                { "end_count", "5" },
                { "custom_flag", "live" }
            };
            Dictionary<string, int> skills = new Dictionary<string, int>
            {
                { "九阴神功", 14 },
                { "野球拳", 20 }
            };

            string[] backupNicks = { "初出茅庐", "独孤求败", "无量逍遥" };
            Dictionary<string, string> backupKvs = new Dictionary<string, string>
            {
                { "max_round", "12" },
                { "end_count", "3" },
                { "custom_flag", "backup" },
                { "yuanbao", "50" }
            };
            Dictionary<string, int> backupSkills = new Dictionary<string, int>
            {
                { "九阴神功", 20 },
                { "野球拳", 18 },
                { "龙象般若功", 25 }
            };

            bool changed = GlobalDataMergeLogic.MergeGlobalData(
                nicks, kvs, skills,
                backupNicks, backupKvs, backupSkills);

            Assert(changed, "Merge should report changes");
            Assert(nicks.Count == 3 && nicks.Contains("独孤求败") && nicks.Contains("无量逍遥"), "Nicks must union without duplicates");
            Assert(skills["九阴神功"] == 20, "Higher backup skill max must upgrade live skill max");
            Assert(skills["野球拳"] == 20, "Lower backup skill max must never downgrade live skill max");
            Assert(skills["龙象般若功"] == 25, "Incoming skill max within breakthrough cap 40 must be preserved");
            Assert(kvs["max_round"] == "12", "Higher monotonic counter max_round must upgrade");
            Assert(kvs["end_count"] == "5", "Lower monotonic counter end_count must never downgrade");
            Assert(kvs["custom_flag"] == "live", "Existing non-counter key must not be overwritten");
            Assert(kvs["yuanbao"] == "50", "Missing key from backup must be restored");

            bool secondRun = GlobalDataMergeLogic.MergeGlobalData(
                nicks, kvs, skills,
                backupNicks, backupKvs, backupSkills);
            Assert(!secondRun, "Idempotent second merge must report no changes");
        }

        private static void TestBattleHudSealGlyphsAndXuanTooltip()
        {
            Assert(BattleHudLogic.GetSingleCharSealGlyph("伤害加深") == "伤", "伤害加深 glyph must be 伤");
            Assert(BattleHudLogic.GetSingleCharSealGlyph("恢复") == "回", "恢复 glyph must be 回");
            Assert(BattleHudLogic.GetSingleCharSealGlyph("诸般封印") == "禁", "诸般封印 glyph must be 禁");
            Assert(BattleHudLogic.GetBuffEffectHint("内伤").Contains("损失"), "内伤 must provide concise effect hint");

            BuffHudSnapshot[] snaps =
            {
                new BuffHudSnapshot("恢复", 2, 3, false),
                new BuffHudSnapshot("伤害加深", 1, 4, true)
            };
            string tip = BattleHudLogic.FormatXuanPaperTooltipBuffText(snaps);
            Assert(tip.IndexOf("伤害加深", StringComparison.Ordinal) < tip.IndexOf("恢复", StringComparison.Ordinal),
                "Debuffs must appear before buffs in hover tooltip");
            Assert(tip.Contains("#9E2B22") && tip.Contains("#225C44"), "Tooltip must use high-contrast Xuan-paper ink hues");
            Assert(tip.Contains("所受伤害增加") && tip.Contains("每回合回复生命"), "Hover tooltip must include effect reminders");
        }

        private static void TestAchievementLegacyTiers()
        {
            LegacyBonusPackage zero = AchievementLegacyBonusLogic.EvaluateOpeningBonus(5, 1, 1);
            Assert(!zero.HasAnyReward && zero.Silver == 0 && zero.FreeStatPoints == 0, "Below 10 achievements on first run gives no bonus");

            LegacyBonusPackage r78 = AchievementLegacyBonusLogic.EvaluateOpeningBonus(78, 1, 1);
            Assert(r78.ReachedAchievementTier == 65, "78 achievements should reach tier 65");
            Assert(r78.Silver == 8000, "Cumulative silver through tier 65 should be 8000");
            Assert(r78.FreeStatPoints == 30, "Cumulative free points through tier 65 should be 30");
            Assert(!r78.IsCatchUpActive, "No catch-up when historicalMaxRound == 1");

            LegacyBonusPackage r85 = AchievementLegacyBonusLogic.EvaluateOpeningBonus(85, 1, 1);
            Assert(r85.ReachedAchievementTier == 80 && r85.FreeStatPoints == 45, "80+ tier adds +15 points (total 45)");
        }

        private static void TestCatchUpAndRoundMilestones()
        {
            // Restarting at Round 1 with 78 achievements & historical max_round = 12 -> 2.0x catch-up + extra 武学悟道丹
            LegacyBonusPackage restartR1 = AchievementLegacyBonusLogic.EvaluateOpeningBonus(78, 1, 12);
            Assert(restartR1.IsCatchUpActive, "Round 1 < historical max 12 must activate catch-up");
            Assert(Math.Abs(restartR1.CatchUpExpMultiplier - 2.0f) < 0.001f, "65+ achievements catch-up must grant 2.0x EXP");
            int wudaoDanCount = 0;
            for (int i = 0; i < restartR1.Items.Length; i++) if (restartR1.Items[i] == "武学悟道丹") wudaoDanCount++;
            Assert(wudaoDanCount == 2, "Tier 65 (1) + Catch-up (1) must grant 2 武学悟道丹");

            // Reaching frontier Round 12 (max_round = 12) -> catch-up stops automatically, Round 10+ supplies kick in
            LegacyBonusPackage frontierR12 = AchievementLegacyBonusLogic.EvaluateOpeningBonus(78, 12, 12);
            Assert(!frontierR12.IsCatchUpActive && Math.Abs(frontierR12.CatchUpExpMultiplier - 1.0f) < 0.001f,
                "Catch-up must stop automatically once currentRound reaches historicalMaxRound");
            Assert(frontierR12.Silver == 8000 + 15000, "Round 10+ milestone must add +15000 silver on top of achievement silver");
            string summary = AchievementLegacyBonusLogic.BuildLogSummary(restartR1);
            Assert(summary.Contains("追赶加速中") && summary.Contains("78项成就"), "Log summary must explain active tiers and catch-up");
        }

        private static void TestYuanbaoDropScaling()
        {
            // Normal difficulty preserves vanilla 0.5% x 1
            Assert(Math.Abs(YuanbaoDropLogic.GetNormalBattleDropRate("normal", 10) - 0.005) < 0.0001, "Normal rate must stay 0.5%");
            Assert(YuanbaoDropLogic.GetNormalBattleDropAmount("normal", 12) == 1, "Normal amount must stay 1");

            // Hard difficulty: 1.0%, 1 in R1-4, 2 in R5+
            Assert(Math.Abs(YuanbaoDropLogic.GetNormalBattleDropRate("hard", 3) - 0.010) < 0.0001, "Hard rate must be 1.0%");
            Assert(YuanbaoDropLogic.GetNormalBattleDropAmount("hard", 4) == 1, "Hard R4 amount must be 1");
            Assert(YuanbaoDropLogic.GetNormalBattleDropAmount("hard", 5) == 2, "Hard R5+ amount must be 2");

            // Crazy difficulty: 1.5% + (R-1)*0.2% capped at 4.0%, 1 + R/4 capped at 4
            Assert(Math.Abs(YuanbaoDropLogic.GetNormalBattleDropRate("crazy", 1) - 0.015) < 0.0001, "Crazy R1 rate must be 1.5%");
            Assert(Math.Abs(YuanbaoDropLogic.GetNormalBattleDropRate("crazy", 11) - 0.035) < 0.0001, "Crazy R11 rate must be 3.5%");
            Assert(Math.Abs(YuanbaoDropLogic.GetNormalBattleDropRate("crazy", 20) - 0.040) < 0.0001, "Crazy rate must cap at 4.0%");
            Assert(YuanbaoDropLogic.GetNormalBattleDropAmount("crazy", 3) == 1, "Crazy R3 amount must be 1");
            Assert(YuanbaoDropLogic.GetNormalBattleDropAmount("crazy", 7) == 2, "Crazy R7 amount must be 2");
            Assert(YuanbaoDropLogic.GetNormalBattleDropAmount("crazy", 11) == 3, "Crazy R11 amount must be 3");
            Assert(YuanbaoDropLogic.GetNormalBattleDropAmount("crazy", 12) == 4, "Crazy R12 amount must be 4");
            Assert(YuanbaoDropLogic.GetNormalBattleDropAmount("crazy", 25) == 4, "Crazy amount must cap at 4");

            // Zhenlongqiju difficulty bonus: vanilla (Lv/2 + 1) + 0/1/2
            Assert(YuanbaoDropLogic.ComputeZhenlongqijuYuanbao(10, "normal", true) == 6, "Zhenlong Lv10 normal = 6");
            Assert(YuanbaoDropLogic.ComputeZhenlongqijuYuanbao(10, "hard", true) == 7, "Zhenlong Lv10 hard = 7 (+1)");
            Assert(YuanbaoDropLogic.ComputeZhenlongqijuYuanbao(10, "crazy", true) == 8, "Zhenlong Lv10 crazy = 8 (+2)");
            Assert(YuanbaoDropLogic.ComputeZhenlongqijuYuanbao(10, "crazy", false) == 6, "Zhenlong bonus disabled must return vanilla 6");
        }

        private static void TestTianguanMissingAchievementMapping()
        {
            Assert(TianguanRewardLogic.GetClearAchievementNick("决战光明顶") == "决战光明顶", "Guangmingding nick mismatch");
            Assert(TianguanRewardLogic.GetClearAchievementNick("林平之的复仇") == "林平之复仇", "Lin Pingzhi nick mismatch");
            Assert(TianguanRewardLogic.GetClearAchievementNick("血战少室山") == "血战少林", "Shaoshi Mountain nick mismatch");
            Assert(TianguanRewardLogic.GetClearAchievementNick("越女剑") == "越女传奇", "Yuenvjian nick mismatch");
            Assert(TianguanRewardLogic.GetClearAchievementNick("江湖异人") == null, "Unmapped tower must return null");
        }

        private static void TestAchievementRegistryCatalog()
        {
            Assert(AchievementRegistryCatalog.HiddenTitles.Length == 9, "Must define 9 hidden titles");
            Assert(AchievementRegistryCatalog.CountRegistered(true) == 9, "All 9 registered when new sects enabled");
            Assert(AchievementRegistryCatalog.CountRegistered(false) == 7, "Only 7 vanilla registered when new sects disabled");
            HashSet<string> keys = new HashSet<string>();
            for (int i = 0; i < AchievementRegistryCatalog.HiddenTitles.Length; i++)
            {
                AchievementEntry e = AchievementRegistryCatalog.HiddenTitles[i];
                Assert(keys.Add(e.ResourceKey), "Duplicate key: " + e.ResourceKey);
                Assert(e.ResourceKey.StartsWith("nick.") && !string.IsNullOrEmpty(e.Description), "Entry must have nick. key and description");
            }
            Assert(AchievementRegistryCatalog.IsHiddenTitle("金刚伏魔圈") && !AchievementRegistryCatalog.IsHiddenTitle("独孤求败"), "IsHiddenTitle mismatch");
        }

        private static void TestTier100HeirloomBonus()
        {
            LegacyBonusPackage r100 = AchievementLegacyBonusLogic.EvaluateOpeningBonus(100, 1, 1);
            Assert(r100.ReachedAchievementTier == 100, "100 achievements must reach tier 100");
            Assert(r100.FreeStatPoints == 60, "Cumulative stat points through tier 100 must be 60");
            bool hasHeirloom = false;
            int wudaoDan = 0;
            int masterScroll = 0;
            for (int i = 0; i < r100.Items.Length; i++)
            {
                if (r100.Items[i] == AchievementLegacyBonusLogic.HeirloomItemName) hasHeirloom = true;
                if (r100.Items[i] == "武学悟道丹") wudaoDan++;
                if (r100.Items[i] == "大宗师传承录") masterScroll++;
            }
            Assert(hasHeirloom, "Tier 100 must grant 百战侠名佩");
            Assert(wudaoDan == 4, "Tier 65 (1) + Tier 100 (3) must grant 4 武学悟道丹");
            Assert(masterScroll == 3, "Tier 80 (1) + Tier 100 (2) must grant 3 大宗师传承录");
            Assert(AchievementLegacyBonusLogic.ComputeCompanionCatchUpTargetLevel(25, 1) == 23, "Companion catch-up must target heroLevel - 2");
            Assert(AchievementLegacyBonusLogic.ComputeCompanionCatchUpTargetLevel(10, 15) == 15, "Companion catch-up must never downgrade level");
            Assert(!AchievementLegacyBonusLogic.IsHeirloomEffectActive(2), "Heirloom must stay locked in R1-R2");
            Assert(AchievementLegacyBonusLogic.IsHeirloomEffectActive(3), "Heirloom must activate from R3+");
        }

        private static void TestInternalSkillExpansionLogic()
        {
            Assert(InternalSkillExpansionLogic.ZhenlongInternalMinRound == 11, "Zhenlong internal Canzhang min round must be 11");
            Assert(InternalSkillExpansionLogic.IsEligibleZhenlongHighInternalSkill("纯阳无极功", 9.0f), "纯阳无极功 (9) must be eligible");
            Assert(InternalSkillExpansionLogic.IsEligibleZhenlongHighInternalSkill("葵花宝典", 10.0f), "葵花宝典 (10) must be eligible");
            Assert(InternalSkillExpansionLogic.IsEligibleZhenlongHighInternalSkill("八荒六合唯我独尊功", 8.0f), "八荒六合 (8) must be eligible");
            Assert(!InternalSkillExpansionLogic.IsEligibleZhenlongHighInternalSkill("混元功", 7.0f), "Hard 7 must not be in high-tier pool");
            Assert(!InternalSkillExpansionLogic.IsEligibleZhenlongHighInternalSkill("黑炎心法", 12.0f), "Hidden boss 黑炎心法 must be excluded");
            Assert(!InternalSkillExpansionLogic.IsEligibleZhenlongHighInternalSkill("墨阳神功", 14.0f), "Hidden boss 墨阳神功 must be excluded");
        }

        private static void TestGuestHeroEventsLogic()
        {
            Assert(GuestHeroEventsLogic.PortraitResources.Length == 5, "Must register 5 guest portrait resource mappings");
            Assert(GuestHeroEventsLogic.IsCorrectWudangQuizAnswer(0, 1), "Q0 correct answer is 1");
            Assert(GuestHeroEventsLogic.IsCorrectWudangQuizAnswer(1, 0), "Q1 correct answer is 0");
            Assert(GuestHeroEventsLogic.IsCorrectWudangQuizAnswer(2, 2), "Q2 correct answer is 2");
            Assert(!GuestHeroEventsLogic.IsCorrectWudangQuizAnswer(0, 0), "Q0 wrong answer must return false");
        }

        private static void TestLevelBreakthroughLogic()
        {
            Assert(LevelBreakthroughLogic.ComputeMaxSkillCap(10, true, true) == 20, "R10 stays at Lv20");
            Assert(LevelBreakthroughLogic.ComputeMaxSkillCap(15, false, true) == 20, "R15 without boss clear stays at Lv20");
            Assert(LevelBreakthroughLogic.ComputeMaxSkillCap(11, true, true) == 30, "R11 with boss clear unlocks Lv30");
            Assert(LevelBreakthroughLogic.ComputeMaxSkillCap(21, true, true) == 35, "R21 with boss clear unlocks Lv35");
            Assert(LevelBreakthroughLogic.ComputeMaxSkillCap(31, true, true) == 40, "R31 with boss clear unlocks Lv40");
            Assert(LevelBreakthroughLogic.ComputeMaxSkillCap(35, true, false) == 20, "Disabled breakthrough stays at Lv20");
            Assert(Math.Abs(LevelBreakthroughLogic.GetMilestoneDamageMultiplier(20, 20) - 1.0f) < 0.001f, "Lv20 = 1.0x");
            Assert(Math.Abs(LevelBreakthroughLogic.GetMilestoneDamageMultiplier(25, 10) - 1.10f) < 0.001f, "Lv25 = 1.10x");
            Assert(Math.Abs(LevelBreakthroughLogic.GetMilestoneDamageMultiplier(10, 30) - 1.20f) < 0.001f, "Lv30 = 1.20x");
            Assert(LevelBreakthroughLogic.GetLv30MasteryTitle("纯阳无极功") == "纯阳太极", "纯阳无极功 Lv30 title mismatch");
        }

        private static void TestItemRarityLogic()
        {
            Assert(ItemRarityLogic.GetMaxAffixSlots(10, true, true) == 4, "R10 stays at 4 slots");
            Assert(ItemRarityLogic.GetMaxAffixSlots(12, false, true) == 4, "R12 without boss clear stays at 4 slots");
            Assert(ItemRarityLogic.GetMaxAffixSlots(11, true, true) == 6, "R11 with boss clear unlocks 6 slots");
            Assert(ItemRarityLogic.GetMaxAffixSlots(15, true, false) == 4, "Disabled expansion stays at 4 slots");

            Assert(!ItemRarityLogic.GetStyle(0).ShowSealStamp, "0-slot common must stay quiet without seal stamp");
            Assert(ItemRarityLogic.GetStyle(1).SealGlyph == "精", "1 slot = 精");
            Assert(ItemRarityLogic.GetStyle(2).SealGlyph == "良", "2 slots = 良");
            Assert(ItemRarityLogic.GetStyle(3).SealGlyph == "稀", "3 slots = 稀");
            Assert(ItemRarityLogic.GetStyle(4).SealGlyph == "绝", "4 slots = 绝");
            Assert(ItemRarityLogic.GetStyle(6).SealGlyph == "神" && ItemRarityLogic.GetStyle(6).UseGoldBorder, "6 slots = 神 with gold border");
            Assert(ItemRarityLogic.FormatDetailTitle("玄铁剑", 6) == "玄铁剑 +6", "Title suffix mismatch");
            Assert(ItemRarityLogic.FormatDetailSlotSummary("武器", 5, 6).Contains("神话") && ItemRarityLogic.FormatDetailSlotSummary("武器", 5, 6).Contains("5/6"), "Slot summary mismatch");
        }

        private static void TestPerRoundChecklist()
        {
            WorldMapMemoLogic.RoundChallengeItem[] items = WorldMapMemoLogic.BuildPerRoundChecklist(
                true,
                k => k == "mod_yuwenyi_wudang_win" || k == "mod_weiming_good_win");

            Assert(items.Length == 6, "Must return 6 per-round checklist entries");
            Assert(items[0].Label == "刀皇试炼" && items[0].Completed, "刀皇试炼 should be completed");
            Assert(items[1].Label == "八荒秘籍" && !items[1].Completed, "八荒秘籍 should be pending");
            Assert(items[2].Label == "宇文逸・纯阳" && items[2].Completed, "宇文逸・纯阳 should be completed");
            Assert(items[4].Label == "葵花三连战" && !items[4].Completed, "葵花三连战 should be pending");
            Assert(items[5].Label == "东方未明" && items[5].Completed, "东方未明 should be completed via good route");

            WorldMapMemoLogic.RoundChallengeItem[] sect = WorldMapMemoLogic.BuildVanillaSectChecklist(
                k => k == "original_少林.木人巷胜简单模式" || k == "original_武当.张三丰胜");
            Assert(sect.Length == 4, "Must return 4 vanilla Shaolin/Wudang checklist entries");
            Assert(sect[0].Completed && !sect[1].Completed && !sect[2].Completed && sect[3].Completed,
                "Vanilla Shaolin/Wudang normal & easy win keys must both count as completed");
        }

        private static void TestAchievementHintLogic()
        {
            Assert(AchievementHintLogic.MatchesFilter(false, AchievementFilterMode.Missing), "Missing filter matches false");
            Assert(!AchievementHintLogic.MatchesFilter(true, AchievementFilterMode.Missing), "Missing filter rejects true");
            Assert(AchievementHintLogic.MatchesFilter(true, AchievementFilterMode.Unlocked), "Unlocked filter matches true");
            Assert(AchievementHintLogic.GetActionableHint("越女传奇", "").Contains("天关"), "Tianguan hint must mention 天关");
            Assert(AchievementHintLogic.GetActionableHint("古墓弟子", "").Contains("古墓派"), "Sect hint must mention 古墓派");
            Assert(AchievementHintLogic.GetActionableHint("未知成就", "测试描述").Contains("测试描述"), "Fallback hint must show resource description");
        }

        private static void TestTongfuParseAcquiredUniqueItems()
        {
            HashSet<string> empty = TongfuMinigameLogic.ParseAcquiredUniqueItems(null);
            Assert(empty.Count == 0, "Null _tfkz must return empty set");

            HashSet<string> parsed = TongfuMinigameLogic.ParseAcquiredUniqueItems("#乌蚕衣##柳叶刀#金丝道袍# ");
            Assert(parsed.Count == 3, "Expected 3 unique acquired items");
            Assert(parsed.Contains("乌蚕衣") && parsed.Contains("柳叶刀") && parsed.Contains("金丝道袍"),
                "Parsed _tfkz set must contain all non-empty tokens");
        }

        private static void TestTongfuDodgeTiersAndProgress()
        {
            Assert(TongfuMinigameLogic.GetDodgeTierIndex(0f) == -1, "0s is below first tier");
            Assert(TongfuMinigameLogic.GetDodgeTierIndex(4.9f) == -1, "4.9s is below 5s tier");
            Assert(TongfuMinigameLogic.GetDodgeTierIndex(5f) == 0, "5s = tier 0 (5-9s)");
            Assert(TongfuMinigameLogic.GetDodgeTierIndex(10f) == 1, "10s = tier 1 (10-13s)");
            Assert(TongfuMinigameLogic.GetDodgeTierIndex(14f) == 2, "14s = tier 2 (14-16s)");
            Assert(TongfuMinigameLogic.GetDodgeTierIndex(17f) == 3, "17s = tier 3 (17-19s)");
            Assert(TongfuMinigameLogic.GetDodgeTierIndex(20f) == 4, "20s = tier 4 (20-22s)");
            Assert(TongfuMinigameLogic.GetDodgeTierIndex(23f) == 5, "23s = tier 5 (23s+)");
            Assert(TongfuMinigameLogic.GetDodgeTierIndex(99f) == 5, "99s stays at max tier 5");

            Assert(TongfuMinigameLogic.GetDodgeProgressRatio(-2f) == 0f, "Negative elapsed clamps to 0");
            Assert(Math.Abs(TongfuMinigameLogic.GetDodgeProgressRatio(11.5f) - 0.5f) < 0.001f, "11.5s / 23s = 0.5");
            Assert(TongfuMinigameLogic.GetDodgeProgressRatio(30f) == 1f, "Above 23s clamps to 1");

            string before5 = TongfuMinigameLogic.FormatDodgeTierStatus(3.2f);
            Assert(before5.Contains("未入档") && before5.Contains("1.8"), "Status before 5s must show remaining seconds to 5s tier");
            string at19 = TongfuMinigameLogic.FormatDodgeTierStatus(19.6f);
            Assert(at19.Contains("17–19秒") && at19.Contains("20–22秒") && at19.Contains("0.4"), "Status at 19.6s must show 0.4s to next tier");
            Assert(TongfuMinigameLogic.FormatDodgeTierStatus(24f).Contains("最高档"), "Status at 24s must indicate max tier");
        }

        private static void TestTongfuDodgeSummaryKeepsAcquiredNames()
        {
            DodgeRewardTier tier20 = TongfuMinigameLogic.DodgeTiers[4]; // 20-22s (unique: 乌蚕衣)
            HashSet<string> acquired = TongfuMinigameLogic.ParseAcquiredUniqueItems("#乌蚕衣");
            string summary = TongfuMinigameLogic.FormatDodgeTierItemsSummary(tier20, acquired);
            Assert(summary.Contains("乌蚕衣(已得)"), "Acquired unique item name must remain visible");
            Assert(summary.Contains("已得限定：") && !summary.Contains("未得限定："), "Fully-owned tier must label owned without unowned");
            Assert(summary.Contains("常驻：") && summary.Contains("天王保命丹"), "Consumables must stay listed");

            DodgeRewardTier tier23 = TongfuMinigameLogic.DodgeTiers[5]; // 23s+ (uniques: 凌波微步图谱, 天下轻功总决)
            HashSet<string> half = TongfuMinigameLogic.ParseAcquiredUniqueItems("#凌波微步图谱");
            string mixed = TongfuMinigameLogic.FormatDodgeTierItemsSummary(tier23, half);
            Assert(mixed.Contains("未得限定：天下轻功总决"), "Mixed tier must show unowned unique");
            Assert(mixed.Contains("凌波微步图谱(已得)"), "Mixed tier must keep owned unique name");
        }

        private static void TestTongfuWhacAMoleCountdownAndChecklist()
        {
            Assert(TongfuMinigameLogic.GetWhacAMoleRemainingRatio(0f) == 1f, "0s elapsed = full remaining ratio 1");
            Assert(Math.Abs(TongfuMinigameLogic.GetWhacAMoleRemainingRatio(15f) - 0.5f) < 0.001f, "15s elapsed = 0.5 remaining");
            Assert(TongfuMinigameLogic.GetWhacAMoleRemainingRatio(30f) == 0f, "30s elapsed = 0 remaining");
            Assert(TongfuMinigameLogic.GetWhacAMoleRemainingRatio(45f) == 0f, "Overtime clamps to 0");

            Assert(!TongfuMinigameLogic.WhacAMoleUniqueSet.Contains("血刀"), "血刀 is repeatable (not in WhacAMole unique set)");
            string checklist = TongfuMinigameLogic.FormatWhacAMoleUniqueChecklist(TongfuMinigameLogic.ParseAcquiredUniqueItems("#柳叶刀#乌蚕衣"));
            Assert(checklist.Contains("柳叶刀(已得)") && checklist.Contains("乌蚕衣(已得)"), "Owned WhacAMole uniques must show (已得)");
            Assert(checklist.Contains("金丝道袍(未得)") && checklist.Contains("黄金项链(未得)"), "Unowned WhacAMole uniques must show (未得)");
        }

        private static void TestAutoDiceBonusPool()
        {
            Random rng = new Random(12345);
            for (int trial = 0; trial < 50; trial++)
            {
                int[] deltas = AutoDiceRollerLogic.RollDeltas(rng);
                Assert(deltas.Length == AutoDiceRollerLogic.StatCount, "Must produce 10 deltas");
                int sum = 0;
                for (int i = 0; i < deltas.Length; i++)
                {
                    Assert(deltas[i] >= 0 && deltas[i] <= AutoDiceRollerLogic.TotalBonusPool, "Delta out of [0,40]");
                    sum += deltas[i];
                }
                Assert(sum == AutoDiceRollerLogic.TotalBonusPool, "Total bonus pool must always equal 40");
            }
        }

        private static void TestAutoDiceImpossibleTargets()
        {
            Assert(!AutoDiceRollerLogic.IsTargetImpossible(33, 73), "base+40 is theoretically reachable");
            Assert(AutoDiceRollerLogic.IsTargetImpossible(33, 74), "base+41 is impossible");
            Assert(!AutoDiceRollerLogic.IsTargetImpossible(33, -1), "Unset target (-1) is never impossible");
        }

        private static void TestAutoDiceSimulateTop3()
        {
            int[] baseStats = { 33, 37, 40, 41, 36, 43, 32, 25, 37, 36 };
            int[] targets = { 53, -1, 50, -1, -1, -1, -1, -1, -1, -1 }; // 悟性≥53 (+20) AND 身法≥50 (+10)
            AutoDiceSimulationResult res = AutoDiceRollerLogic.Simulate(baseStats, targets, AutoDiceMatchMode.All, 5000, new Random(42));
            Assert(res.TotalAttempts >= 1 && res.TotalAttempts <= 5000, "Attempts within bound");
            Assert(res.TopCandidates.Count >= 1 && res.TopCandidates.Count <= 3, "Kept 1..3 candidates");
            if (res.MatchedExact)
            {
                AutoDiceCandidate best = res.TopCandidates[0];
                Assert(best.ExactMatch && best.Stats[0] >= 53 && best.Stats[2] >= 50, "Exact match candidate must satisfy all targets");
            }

            int[] anyTargets = { 43, -1, 50, -1, -1, -1, -1, -1, -1, -1 };
            AutoDiceSimulationResult anyRes = AutoDiceRollerLogic.Simulate(baseStats, anyTargets, AutoDiceMatchMode.Any, 1000, new Random(7));
            Assert(anyRes.MatchedExact && (anyRes.TopCandidates[0].Stats[0] >= 43 || anyRes.TopCandidates[0].Stats[2] >= 50), "OR mode should match easily");
        }

        private static void TestTongfuWeightedPool()
        {
            string[] tier14 = TongfuMinigameLogic.DodgeTiers[2].Items; // 2 consumables + 10 uniques
            HashSet<string> none = new HashSet<string>();
            List<string> pool = TongfuMinigameLogic.BuildWeightedDodgePool(tier14, none, true, 3);
            Assert(pool.Count == 12, "10 unowned uniques with 雷震剑法秘籍 at 3x must produce pool size 12");
            Assert(!pool.Contains("生生造化丹") && !pool.Contains("冬虫夏草"), "Consumables must be excluded when unowned uniques remain");
            int leizhenCount = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] == TongfuMinigameLogic.LeizhenSwordManualName) leizhenCount++;
            }
            Assert(leizhenCount == 3, "雷震剑法秘籍 must appear exactly 3 times (3/12 = 25%)");

            HashSet<string> allUniques = new HashSet<string>(TongfuMinigameLogic.DodgeUniqueItems);
            List<string> fallback = TongfuMinigameLogic.BuildWeightedDodgePool(tier14, allUniques, true, 3);
            Assert(fallback.Count == 2 && fallback.Contains("生生造化丹") && fallback.Contains("冬虫夏草"),
                "Once all uniques are owned, pool must fall back cleanly to consumables");
        }

        private static void TestWudaoCanzhangRebalance()
        {
            Assert(WudaoTournamentLogic.ComputeRebalancedCanzhangPrice(1, "基本内功残章") == 4, "基本内功残章 = 4");
            Assert(WudaoTournamentLogic.ComputeRebalancedCanzhangPrice(4, "降龙十八掌残章") == 20, "VIP1 vanilla = 20");
            Assert(WudaoTournamentLogic.ComputeRebalancedCanzhangPrice(3, "圆月天刀残章") == 20, "圆月天刀 = 20");
            Assert(WudaoTournamentLogic.ComputeRebalancedCanzhangPrice(3, "霹雳霸刀残章") == 20, "霹雳霸刀 = 20");
            Assert(WudaoTournamentLogic.ComputeRebalancedCanzhangPrice(3, "北冥神功残章") == 12, "VIP2 vanilla = 12");
            Assert(WudaoTournamentLogic.ComputeRebalancedCanzhangPrice(2, "玄阳离火功残章") == 12, "玄阳离火功 = 12");
            Assert(WudaoTournamentLogic.ComputeRebalancedCanzhangPrice(2, "青莲掌法残章") == 8, "VIP3 NPC = 8");
            Assert(WudaoTournamentLogic.ComputeRebalancedCanzhangPrice(1, "五虎断门刀残章") == 8, "五虎断门刀 = 8");
        }

        private static void TestRefiningLogic()
        {
            Assert(RefiningLogic.IsDynamicPoolTrigger("attribute"), "attribute must be dynamic pool");
            Assert(RefiningLogic.IsDynamicPoolTrigger("powerup_aoyi"), "powerup_aoyi must be dynamic pool");
            Assert(!RefiningLogic.IsDynamicPoolTrigger("attack"), "attack is not dynamic pool");

            Assert(RefiningLogic.GetFocusCost(RefiningFocus.Normal) == 1, "Normal cost = 1");
            Assert(RefiningLogic.GetFocusCost(RefiningFocus.Growth) == 3, "Growth cost = 3");
            Assert(RefiningLogic.GetFocusCost(RefiningFocus.Martial) == 3, "Martial cost = 3");
            Assert(RefiningLogic.GetFocusCost(RefiningFocus.Combat) == 3, "Combat cost = 3");

            Assert(RefiningLogic.GetWeightMultiplier("attribute", RefiningFocus.Growth) == 3, "Growth boosts attribute 3x");
            Assert(RefiningLogic.GetWeightMultiplier("powerup_aoyi", RefiningFocus.Martial) == 3, "Martial boosts aoyi 3x");
            Assert(RefiningLogic.GetWeightMultiplier("critical", RefiningFocus.Combat) == 3, "Combat boosts critical 3x");
            Assert(RefiningLogic.GetWeightMultiplier("attribute", RefiningFocus.Normal) == 1, "Normal has 1x weight");

            Assert(RefiningLogic.AdjustLv7Weight(7, 7, "powerup_aoyi", 100) == 40, "Lv7 aoyi 100->40");
            Assert(RefiningLogic.AdjustLv7Weight(6, 7, "powerup_jianfa", 5) == 12, "Lv6-7 jianfa 5->12");

            // Distinct attribute allowed, duplicate blocked, 3rd attribute blocked by cap=2
            var names1 = new[] { "attribute" };
            var args1 = new[] { "耍刀技巧" };
            Assert(RefiningLogic.CanAddTrigger("attribute", "使剑技巧", true, names1, args1, 2), "Different attribute allowed");
            Assert(!RefiningLogic.CanAddTrigger("attribute", "耍刀技巧", true, names1, args1, 2), "Duplicate attribute blocked");

            var names2 = new[] { "attribute", "attribute" };
            var args2 = new[] { "耍刀技巧", "使剑技巧" };
            Assert(!RefiningLogic.CanAddTrigger("attribute", "臂力", true, names2, args2, 2), "3rd attribute blocked by max=2 cap");
        }
    }
}
