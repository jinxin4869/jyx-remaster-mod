using System.IO;
using BepInEx.Configuration;

namespace JyxRemasterMod.Core
{
    public sealed class OverrideConfig
    {
        // Asset & XML overrides
        public ConfigEntry<bool> EnableGraphicOverrides { get; }
        public ConfigEntry<bool> EnableHdBattleSprites { get; }
        public ConfigEntry<int> LargeTextureCacheCapacity { get; }
        public ConfigEntry<bool> EnableXmlOverrides { get; }
        public ConfigEntry<bool> ForceLocalXmlBundle { get; }
        public ConfigEntry<bool> VerboseLogging { get; }
        public ConfigEntry<string> ModFolderName { get; }

        // Bug Fixes - Group A (clear defects, default ON)
        public ConfigEntry<bool> FixZuoyouHuboTypo { get; }
        public ConfigEntry<bool> FixBuffProbabilityIntegerDivision { get; }
        public ConfigEntry<bool> FixSpecialBuffDurationRefresh { get; }
        public ConfigEntry<bool> FixCombatPopupAndDialogTypos { get; }
        public ConfigEntry<bool> FixDefenderYishirenTalent { get; }
        public ConfigEntry<bool> FixNeishangReverseHeal { get; }
        public ConfigEntry<bool> FixMpDrainDingliDivision { get; }
        public ConfigEntry<bool> FixDeadSkillTriggers { get; }
        public ConfigEntry<bool> FixCanzhangInventoryUse { get; }
        public ConfigEntry<bool> FixAchievementMaxLevelDisplay { get; }
        public ConfigEntry<bool> ShowEffectiveCapInMaxLevelDialog { get; }
        public ConfigEntry<bool> PreventZhoumuDoubleCount { get; }
        public ConfigEntry<bool> FixSaveAtomicity { get; }
        public ConfigEntry<bool> FixXilianAndItemBugs { get; }
        public ConfigEntry<bool> FixNullInternalSkillGuards { get; }
        public ConfigEntry<bool> FixTalentSkillNameMismatches { get; }
        public ConfigEntry<bool> FixWeightedMoveRange { get; }

        // Aoyi enhancements (default ON)
        public ConfigEntry<bool> FixEmptyBuffAoyis { get; }
        public ConfigEntry<bool> EnableAoyiPriorityAndPin { get; }
        public ConfigEntry<bool> ShowAoyiDetailsInSkillPanel { get; }

        // Bug Fixes - Group B (benign or balance-shifting bugs, default OFF)
        public ConfigEntry<bool> FixBuffDoubleApply { get; }
        public ConfigEntry<bool> FixPoisonDingliReduction { get; }
        public ConfigEntry<bool> FixHanbingZhenqiRate { get; }
        public ConfigEntry<float> HanbingZhenqiRatePerLevel { get; }
        public ConfigEntry<bool> FixYufengIntegerDivision { get; }

        // Content restoration (default ON)
        public ConfigEntry<bool> EnableTiexueContentRestore { get; }
        public ConfigEntry<bool> EnableLudingjiExpansion { get; }
        public ConfigEntry<bool> EnableOfflineWudaoTournament { get; }
        public ConfigEntry<bool> AllowWudaoInNormalMode { get; }
        public ConfigEntry<bool> WudaoLockCharactersOneUse { get; }
        public ConfigEntry<bool> WudaoLockAcrossAllTiers { get; }
        public ConfigEntry<int> WudaoDanCrazyRound { get; }
        public ConfigEntry<int> WudaoDanNormalRound { get; }
        public ConfigEntry<int> MasterScrollCrazyRound { get; }
        public ConfigEntry<int> MasterScrollNormalRound { get; }
        public ConfigEntry<bool> EnableNpcSkillExpansion { get; }
        public ConfigEntry<bool> EnableHiddenBossEvents { get; }
        public ConfigEntry<int> MojunShadowBaseHp { get; }
        public ConfigEntry<int> HeiyanBossBaseHp { get; }
        public ConfigEntry<bool> EnableSaberExpansion { get; }
        public ConfigEntry<bool> EnableNewSaberSects { get; }
        public ConfigEntry<bool> EnableUnderperformerSkillRebalance { get; }

        // Quality of Life / v1.0.0.6 parity (default ON)
        public ConfigEntry<bool> EnableBattleSpeedBoost { get; }
        public ConfigEntry<float> BattleSpeedUpScale { get; }
        public ConfigEntry<bool> EnableNormalModeCanzhangDrop { get; }
        public ConfigEntry<float> NormalModeCanzhangDropRate { get; }
        public ConfigEntry<int> XiangziBonusSlots { get; }
        public ConfigEntry<bool> EnableChestSortAndFastTransfer { get; }
        public ConfigEntry<bool> EnableNgPlusExpBoost { get; }
        public ConfigEntry<float> NgPlusExpBonusPerRound { get; }
        public ConfigEntry<float> NgPlusExpMaxMultiplier { get; }
        public ConfigEntry<int> ZhoumuPerMaxLevelBonus { get; }
        public ConfigEntry<bool> EnableVolumeSliders { get; }
        public ConfigEntry<bool> EnableWorldAUiRedesign { get; }
        public ConfigEntry<bool> EnableGlobalTextScale { get; }
        public ConfigEntry<bool> EnableCustomUiSkins { get; }
        public ConfigEntry<bool> EnableBatchStatAllocation { get; }
        public ConfigEntry<bool> EnableBattleHudEnhancements { get; }
        public ConfigEntry<bool> EnableWorldMapMemoHud { get; }
        public ConfigEntry<bool> EnableUnifiedEscapeClose { get; }
        public ConfigEntry<bool> EnableTianguanGuaranteedToken { get; }
        public ConfigEntry<bool> TianguanGrantAllUnownedTokens { get; }
        public ConfigEntry<bool> EnableCumulativeTrialRoleRewards { get; }
        public ConfigEntry<int> SaveSlotCount { get; }
        public ConfigEntry<bool> EnablePortableGlobalDataBackup { get; }
        public ConfigEntry<bool> EnableV1005BugFixes { get; }
        public ConfigEntry<bool> EnableAchievementLegacyBonus { get; }
        public ConfigEntry<bool> EnableDifficultyYuanbaoScaling { get; }
        public ConfigEntry<bool> EnableZhenlongDifficultyYuanbaoBonus { get; }
        public ConfigEntry<bool> FixTianguanMissingAchievements { get; }
        public ConfigEntry<bool> RegisterHiddenTitleAchievements { get; }
        public ConfigEntry<bool> EnableClickableAchievementDetails { get; }
        public ConfigEntry<bool> EnableBahuangManualEvent { get; }
        public ConfigEntry<bool> EnableZhenlongHighInternalCanzhang { get; }
        public ConfigEntry<bool> EnableGuestHeroAndBreakthroughEvents { get; }
        public ConfigEntry<bool> EnableLevelBreakthrough { get; }
        public ConfigEntry<bool> EnableImpeccableRarityUi { get; }
        public ConfigEntry<bool> EnableEquipmentSixSlots { get; }
        public ConfigEntry<bool> EnableTongfuMinigameUi { get; }
        public ConfigEntry<bool> EnableAutoDiceRoller { get; }
        public ConfigEntry<bool> EnableTongfuUniquePriority { get; }
        public ConfigEntry<int> LeizhenSwordDropWeight { get; }
        public ConfigEntry<bool> EnableWudaoCanzhangRebalance { get; }
        public ConfigEntry<int> WudaoCanzhangPerRoundLimit { get; }

        public string ModRootPath { get; }

        public OverrideConfig(ConfigFile config, string gameRootPath)
        {
            EnableGraphicOverrides = config.Bind(
                "Graphics",
                "EnableGraphicOverrides",
                true,
                "Load replacement PNG/JPG sprites from the Mod folder when present, falling back to original assets otherwise.");

            EnableHdBattleSprites = config.Bind(
                "Graphics",
                "EnableHdBattleSprites",
                true,
                "Swap 2D battle character SpriteAtlasTextures with upscaled PNGs from Mod/BattleSprites/ at runtime (LRU cached).");

            LargeTextureCacheCapacity = config.Bind(
                "Graphics",
                "LargeTextureCacheCapacity",
                12,
                "Maximum number of high-resolution background textures (Maps/BattleBg/CGs) kept simultaneously in 32-bit memory (LRU eviction).");

            EnableXmlOverrides = config.Bind(
                "Data",
                "EnableXmlOverrides",
                true,
                "Load replacement UTF-8 XML files from Mod/Scripts when present.");

            ForceLocalXmlBundle = config.Bind(
                "Data",
                "ForceLocalXmlBundle",
                true,
                "Load the base xml AssetBundle from local StreamingAssets/xml instead of a remote HTTP URL.");

            VerboseLogging = config.Bind(
                "Diagnostics",
                "VerboseLogging",
                true,
                "Log asset overrides and applied patches to BepInEx/LogOutput.log.");

            ModFolderName = config.Bind(
                "Paths",
                "ModFolderName",
                "Mod",
                "Folder name relative to the game executable directory containing override assets.");

            // Group A: Clear bug fixes (default ON)
            FixZuoyouHuboTypo = config.Bind(
                "BugFixes",
                "FixZuoyouHuboTypo",
                true,
                "[A1] Fix character typo preventing the Zuoyou Hubo buff from triggering multi-attacks.");

            FixBuffProbabilityIntegerDivision = config.Bind(
                "BugFixes",
                "FixBuffProbabilityIntegerDivision",
                true,
                "[A2/A3] Fix integer division (Property/100 and fuyuan/300) that forced 1-99% skill buffs and default self-buffs to 0%.");

            FixSpecialBuffDurationRefresh = config.Bind(
                "BugFixes",
                "FixSpecialBuffDurationRefresh",
                true,
                "[A4] Fix special skills and Xixing Dafa failing to extend remaining rounds when reapplying an existing buff.");

            FixCombatPopupAndDialogTypos = config.Bind(
                "BugFixes",
                "FixCombatPopupAndDialogTypos",
                true,
                "[A5] Fix MP/Rage popup text condition typos and case-sensitive 'DIALog' story action typo.");

            FixDefenderYishirenTalent = config.Bind(
                "BugFixes",
                "FixDefenderYishirenTalent",
                true,
                "[B5-safe] Fix defender Yishiren HP threshold mistakenly checking the attacker's Caotou Baixing talent.");

            FixNeishangReverseHeal = config.Bind(
                "BugFixes",
                "FixNeishangReverseHeal",
                true,
                "[B1-safe] Prevent Internal Injury (Neishang) from healing MP when Dingli exceeds 150.");

            FixMpDrainDingliDivision = config.Bind(
                "BugFixes",
                "FixMpDrainDingliDivision",
                true,
                "[A6] Fix integer division (2 - dingli/100) in Beiming/Kunyue/Huagong/Xixing MP drain that dropped to 0 at Dingli>=200 and healed enemy MP at Dingli>=300.");

            FixDeadSkillTriggers = config.Bind(
                "BugFixes",
                "FixDeadSkillTriggers",
                true,
                "[A7] Repair 8 dead skill/internal-skill passive triggers with misspelled target names or wrong trigger types (Songfeng/Cuixin/Qingcheng/Hunyuan).");

            FixCanzhangInventoryUse = config.Bind(
                "BugFixes",
                "FixCanzhangInventoryUse",
                true,
                "[Progression] Fix Canzhang scrolls used from inventory failing to call AddSkillMaxLevel.");

            FixAchievementMaxLevelDisplay = config.Bind(
                "BugFixes",
                "FixAchievementMaxLevelDisplay",
                true,
                "[Progression] Display effective skill MaxLevel (including Zhoumu bonus) in the Achievements Wuxue list.");

            FixSaveAtomicity = config.Bind(
                "BugFixes",
                "FixSaveAtomicity",
                true,
                "[H1] Write saves atomically via temp file + 1-generation .bak backup and guard corrupted save decoding.");

            FixXilianAndItemBugs = config.Bind(
                "BugFixes",
                "FixXilianAndItemBugs",
                true,
                "[H2/H3/M2] Prevent xilian dictionary key corruption, GenerateRandomTrigger infinite loop freeze, and ItemInstance.HasTalent parameter shadowing.");

            FixNullInternalSkillGuards = config.Bind(
                "BugFixes",
                "FixNullInternalSkillGuards",
                true,
                "[H4] Guard RolePanelUI, Role.Attack, and Role.Defence against NullReferenceException when no internal skill is equipped.");

            FixTalentSkillNameMismatches = config.Bind(
                "BugFixes",
                "FixTalentSkillNameMismatches",
                true,
                "[M1] Repair talent skill-name typos so 易经伐髓 boosts 如来千手法 and 射雕英雄/玲珑璇玑 boost 九阴神功/九阴白骨爪.");

            FixWeightedMoveRange = config.Bind(
                "BugFixes",
                "FixWeightedMoveRange",
                true,
                "[M3] Use weighted Dijkstra in BattleAI.GetMoveRange so cost-2 enemy ZOC tiles never prematurely block cheaper cost-1 paths.");

            ShowEffectiveCapInMaxLevelDialog = config.Bind(
                "QualityOfLife",
                "ShowEffectiveCapInMaxLevelDialog",
                true,
                "[Progression] Append the effective NG+ skill cap in parentheses on story MAXLEVEL unlock dialogs when higher than the stored cap.");

            FixEmptyBuffAoyis = config.Bind(
                "Aoyi",
                "FixEmptyBuffAoyis",
                true,
                "[Aoyi] Buffless Aoyis inherit their parent skill's buffs and gain +15% power instead of stripping parent buffs.");

            EnableAoyiPriorityAndPin = config.Bind(
                "Aoyi",
                "EnableAoyiPriorityAndPin",
                true,
                "[Aoyi] Prioritize higher-tier / stricter Aoyis automatically and allow pinning a specific Aoyi per skill from the Skill Detail panel.");

            ShowAoyiDetailsInSkillPanel = config.Bind(
                "Aoyi",
                "ShowAoyiDetailsInSkillPanel",
                true,
                "[Aoyi] Display derived Aoyis, live (√)/(×) condition checks, and current effective trigger probability inside the Skill Detail UI.");

            PreventZhoumuDoubleCount = config.Bind(
                "BugFixes.Balance",
                "PreventZhoumuDoubleCount",
                false,
                "[Progression-strict] Prevent AddSkillMaxLevel from double-counting Round/2 on first story unlock. Default false preserves the classic NG+ story-unlock bonus (Round 2: 11+2, Round 4: 12+3).");

            // Group B: Benign / balance-shifting fixes (default OFF, user toggleable)
            FixBuffDoubleApply = config.Bind(
                "BugFixes.Balance",
                "FixBuffDoubleApply",
                false,
                "[B1-strict] Fix Recovery/Neishang/Jiqi being applied twice per tick (default false preserves benign 2x Recovery/Jiqi).");

            FixPoisonDingliReduction = config.Bind(
                "BugFixes.Balance",
                "FixPoisonDingliReduction",
                false,
                "[B2] Fix integer division in poison Dingli resistance (num3/200 -> floating point). Enabling makes poison weaker against high-Dingli enemies.");

            FixHanbingZhenqiRate = config.Bind(
                "BugFixes.Balance",
                "FixHanbingZhenqiRate",
                false,
                "[B4] Fix Hanbing Zhenqi paralyze rate (Level * 0.5 -> configurable rate per level). Default false preserves original 100% paralyze.");

            HanbingZhenqiRatePerLevel = config.Bind(
                "BugFixes.Balance",
                "HanbingZhenqiRatePerLevel",
                0.015f,
                "[B4] Paralyze probability added per level when FixHanbingZhenqiRate is enabled (0.015 = 45% at Lv30).");

            FixYufengIntegerDivision = config.Bind(
                "BugFixes.Balance",
                "FixYufengIntegerDivision",
                false,
                "[B5-strict] Fix integer division in Yufeng crit-reduction (Level/30 -> floating point).");

            // Content restoration (default ON)
            EnableTiexueContentRestore = config.Bind(
                "ContentRestore",
                "EnableTiexueContentRestore",
                true,
                "Restore missing Tiejianmen content: add unimplemented Aoyi '铁剑门绝学.银河落九天' and place '铁血大旗功秘籍 / 真本' + MaxLevel unlocks on both Good and Evil Bixuejian story routes.");

            EnableLudingjiExpansion = config.Bind(
                "ContentRestore",
                "EnableLudingjiExpansion",
                true,
                "Restore all 39 stories of the bundled Ludingji expansion storyline from the local XML bundle.");

            EnableOfflineWudaoTournament = config.Bind(
                "ContentRestore",
                "EnableOfflineWudaoTournament",
                true,
                "Enable the 5-tier x 3-battle no-mid-save Offline Wudao Tournament (3v3 & 5v5), all-unlocked VIP1-5 shop selector, and endgame training elixirs.");

            AllowWudaoInNormalMode = config.Bind(
                "ContentRestore",
                "AllowWudaoInNormalMode",
                true,
                "Allow Round 1 Normal difficulty saves to enter the Offline Wudao Tournament.");

            WudaoLockCharactersOneUse = config.Bind(
                "ContentRestore",
                "WudaoLockCharactersOneUse",
                true,
                "Restrict each character to a single battle during a Wudao promotion gauntlet so one character cannot sweep all stages.");

            WudaoLockAcrossAllTiers = config.Bind(
                "ContentRestore",
                "WudaoLockAcrossAllTiers",
                false,
                "When true, characters used in Wudao promotion tiers stay locked across ALL 5 tiers (15 battles) for the Round; when false (default), lock resets per 3-battle tier gauntlet.");

            WudaoDanCrazyRound = config.Bind(
                "ContentRestore",
                "WudaoDanCrazyRound",
                2,
                "Minimum Round to unlock Wudao Enlightenment Pill (武学悟道丹) in Crazy mode or after clearing Crazy mode once.");

            WudaoDanNormalRound = config.Bind(
                "ContentRestore",
                "WudaoDanNormalRound",
                3,
                "Minimum Round to unlock Wudao Enlightenment Pill (武学悟道丹) in Hard/Normal mode without a prior Crazy clear.");

            MasterScrollCrazyRound = config.Bind(
                "ContentRestore",
                "MasterScrollCrazyRound",
                4,
                "Minimum Round to unlock Grandmaster Heritage Scroll (大宗师传承录) in Crazy mode or after clearing Crazy mode once.");

            MasterScrollNormalRound = config.Bind(
                "ContentRestore",
                "MasterScrollNormalRound",
                6,
                "Minimum Round to unlock Grandmaster Heritage Scroll (大宗师传承录) in Hard/Normal mode without a prior Crazy clear.");

            EnableNpcSkillExpansion = config.Bind(
                "ContentRestore",
                "EnableNpcSkillExpansion",
                true,
                "Add obtainable manuals/true manuals and Wudao VIP Canzhang scrolls for 17 previously unobtainable NPC skills and revive 8 dead vanilla Aoyis.");

            EnableHiddenBossEvents = config.Bind(
                "ContentRestore",
                "EnableHiddenBossEvents",
                true,
                "Enable the 2 hidden endgame bosses (Wudao Rank 1 Mojun Shadow & Round 2+ Heimuya Secret Cave Heiyan Envoy) awarding 7 exclusive Mojia/Heiyan manuals or Canzhang once per Round.");

            MojunShadowBaseHp = config.Bind(
                "ContentRestore",
                "MojunShadowBaseHp",
                35000,
                "Base MaxHP of the Wudao Rank 1 hidden boss Mojun Shadow before NG+ round/mode scaling (range 5000..200000).");

            HeiyanBossBaseHp = config.Bind(
                "ContentRestore",
                "HeiyanBossBaseHp",
                20000,
                "Base MaxHP of the Heimuya Secret Cave hidden boss Heiyan Envoy before NG+ round/mode scaling (range 5000..200000).");

            // Group C: v1.0.0.6 parity & QoL (default ON)
            EnableBattleSpeedBoost = config.Bind(
                "QualityOfLife",
                "EnableBattleSpeedBoost",
                true,
                "[C1] Boost fast-forward / auto-battle Time.timeScale beyond the original 3.0x cap.");

            BattleSpeedUpScale = config.Bind(
                "QualityOfLife",
                "BattleSpeedUpScale",
                4.5f,
                "[C1] Battle Time.timeScale when SpeedUp toggle is enabled (original = 3.0).");

            EnableNormalModeCanzhangDrop = config.Bind(
                "QualityOfLife",
                "EnableNormalModeCanzhangDrop",
                true,
                "[C2] Allow skill Canzhang (level cap scrolls) to drop in Normal difficulty (v1.0.0.6 feature).");

            NormalModeCanzhangDropRate = config.Bind(
                "QualityOfLife",
                "NormalModeCanzhangDropRate",
                0.008f,
                "[C2] Base Canzhang drop chance per enemy in Normal difficulty (Hard = 0.015).");

            XiangziBonusSlots = config.Bind(
                "QualityOfLife",
                "XiangziBonusSlots",
                16,
                "[C3] Bonus storage slots added to the Squirrel Inn chest (Round 1 default 14 + 16 = 30).");

            EnableChestSortAndFastTransfer = config.Bind(
                "QualityOfLife",
                "EnableChestSortAndFastTransfer",
                true,
                "[C5] Sort Squirrel Inn chest items by type & rarity, enable 1-click toggle transfer, and add a Withdraw All button.");

            EnableNgPlusExpBoost = config.Bind(
                "QualityOfLife",
                "EnableNgPlusExpBoost",
                true,
                "[C4] Scale character EXP and skill/internal-skill EXP gain on NG+ (Round 2+) to reduce repetitive grinding.");

            NgPlusExpBonusPerRound = config.Bind(
                "QualityOfLife",
                "NgPlusExpBonusPerRound",
                0.5f,
                "[C4] Extra EXP multiplier added per round after Round 1 (0.5 = 1.5x in Round 2, 2.0x in Round 3, etc.).");

            NgPlusExpMaxMultiplier = config.Bind(
                "QualityOfLife",
                "NgPlusExpMaxMultiplier",
                3.0f,
                "[C4] Maximum NG+ EXP multiplier cap.");

            ZhoumuPerMaxLevelBonus = config.Bind(
                "QualityOfLife",
                "ZhoumuPerMaxLevelBonus",
                2,
                "[Progression] Rounds required per +1 global skill max level bonus (2 = official 1.0.0.4+ every 2 rounds; set 1 for +1 every round).");

            EnableVolumeSliders = config.Bind(
                "QualityOfLife",
                "EnableVolumeSliders",
                true,
                "[Audio] Add BGM and SFX volume slider bars directly beside the Music and Sound Effect toggles on the Options screen.");

            EnableWorldAUiRedesign = config.Bind(
                "UI",
                "EnableWorldAUiRedesign",
                true,
                "[UI] Apply World A (Song-Edition Xuan Paper & Ink) redesign with in-game MOD settings on the Options screen.");

            EnableGlobalTextScale = config.Bind(
                "UI",
                "EnableGlobalTextScale",
                true,
                "[UI] Apply the user-selected global text scale (标准 / 较大 / 超大) across dialogue, detail panels, and Options.");

            EnableCustomUiSkins = config.Bind(
                "UI",
                "EnableCustomUiSkins",
                true,
                "[UI] Load optional custom UI skin PNGs from Mod/UI/Skins/ (panel backgrounds, dialog frames, role tabs, equipment slots).");

            EnableBatchStatAllocation = config.Bind(
                "QualityOfLife",
                "EnableBatchStatAllocation",
                true,
                "[QoL] Add +1 / +5 / +10 batch stat allocation selector (and Shift=+5 / Ctrl=+10 shortcuts) to RolePanelUI and LeftPointPanelUI.");

            EnableBattleHudEnhancements = config.Bind(
                "UI",
                "EnableBattleHudEnhancements",
                true,
                "[UI] Add Battle HUD Plan 1 enhancements: 2-boost speed pill (1.8x -> 3.0x -> 4.5x), non-hover compact overhead buff/debuff pills with remaining turns, and hover tooltip remaining turns.");

            EnableWorldMapMemoHud = config.Bind(
                "UI",
                "EnableWorldMapMemoHud",
                true,
                "[UI] Add collapsible top-left World Map '江湖备忘' memo HUD tracking major storylines, Wudao Tournament rank, and current-round Hidden Boss rewards.");

            EnableUnifiedEscapeClose = config.Bind(
                "QualityOfLife",
                "EnableUnifiedEscapeClose",
                true,
                "[QoL] Allow pressing Esc to safely close Battle sub-modals (ItemDetail/RoleList/Log) and ShopUI/Chest overlays.");

            EnableTianguanGuaranteedToken = config.Bind(
                "QualityOfLife",
                "EnableTianguanGuaranteedToken",
                true,
                "[Tianguan] Guarantee an unowned Tianguan certificate/token on clearing all 5 stages of 江湖异人 while keeping all original probability drops intact.");

            TianguanGrantAllUnownedTokens = config.Bind(
                "QualityOfLife",
                "TianguanGrantAllUnownedTokens",
                false,
                "[Tianguan] When false (default), clearing 江湖异人 awards 1 unowned Tianguan token per clear; when true, awards all missing tokens at once.");

            EnableCumulativeTrialRoleRewards = config.Bind(
                "QualityOfLife",
                "EnableCumulativeTrialRoleRewards",
                true,
                "[Progression] Fix vanilla NextZhoumuClear() wiping TrialRoles and make Pilitang TrialRoles opening rewards (3/6/9/12/15/20+) cumulative across all reached tiers.");

            EnableSaberExpansion = config.Bind(
                "Content",
                "EnableSaberExpansion",
                true,
                "[Saber] Add 4 new Saber martial arts (五虎断门刀/玄火刀法/圆月天刀/霹雳霸刀), 1 Saber internal art (玄阳离火功), 5 new equipment items, dedicated 冷月宝刀 icon, and dispersed acquisition routes.");

            EnableNewSaberSects = config.Bind(
                "Content",
                "EnableNewSaberSects",
                true,
                "[Sects] Add 玄火教 (Yang Saber) and 六扇门 (Yin Saber) as full playable sects in menpai.xml with exclusive graduate titles/talents and 3v3 non-sect raid (踢馆) encounters.");

            EnableUnderperformerSkillRebalance = config.Bind(
                "BugFixes.Balance",
                "EnableUnderperformerSkillRebalance",
                true,
                "[Balance] Gently tune 7 audited severe underperformer vanilla skills (南山刀法, 雁行刀, 燃木刀法+绝技, 鸳鸯刀法+奥义, 如来千手法, 天山剑法, 药王神掌).");

            SaveSlotCount = config.Bind(
                "QualityOfLife",
                "SaveSlotCount",
                24,
                "[Save] Number of manual save slots shown in Save/Load UI (range 6..50; vanilla = 6).");

            EnablePortableGlobalDataBackup = config.Bind(
                "QualityOfLife",
                "EnablePortableGlobalDataBackup",
                true,
                "[Save] Automatically mirror GlobalData (achievements, skill max levels, stats) to Save/global_backup.xml and auto-merge on startup for effortless cross-PC migration.");

            EnableV1005BugFixes = config.Bind(
                "BugFixes",
                "EnableV1005BugFixes",
                true,
                "[Parity] Port official v1.0.0.5 fixes into v1.0.0.4: Role.InitBind RefreshUniquSkills() and BigMap sprite refresh.");

            EnableAchievementLegacyBonus = config.Bind(
                "Progression",
                "EnableAchievementLegacyBonus",
                true,
                "[Progression] Grant cumulative Achievement Legacy rewards (10/25/45/65/80 nicks), Veteran Catch-Up EXP boost (1.25x..2.0x below historical max_round), and Round Milestone opening supplies.");

            EnableDifficultyYuanbaoScaling = config.Bind(
                "QualityOfLife",
                "EnableDifficultyYuanbaoScaling",
                true,
                "[Progression] Scale normal-battle Yuanbao drop rate and quantity by battle difficulty and Round (Plan A Balanced: Normal 0.5%x1 / Hard 1.0%x1-2 / Crazy 1.5%-4.0%x1-4).");

            EnableZhenlongDifficultyYuanbaoBonus = config.Bind(
                "QualityOfLife",
                "EnableZhenlongDifficultyYuanbaoBonus",
                true,
                "[Progression] Add difficulty bonus Yuanbao on Zhenlongqiju victory (Hard +1 / Crazy +2 on top of vanilla Level/2+1).");

            FixTianguanMissingAchievements = config.Bind(
                "BugFixes",
                "FixTianguanMissingAchievements",
                true,
                "[BugFix] Award the 4 vanilla Tianguan clear achievements (决战光明顶 / 林平之复仇 / 血战少林 / 越女传奇) whose <nick> tags were omitted in towers.xml.");

            RegisterHiddenTitleAchievements = config.Bind(
                "BugFixes",
                "RegisterHiddenTitleAchievements",
                true,
                "[BugFix] Register 9 titles granted by story NICK actions but missing from resource.xml (7 vanilla + 2 new-sect graduate titles) so they show on the Achievement panel and count toward completion.");

            EnableClickableAchievementDetails = config.Bind(
                "UI",
                "EnableClickableAchievementDetails",
                true,
                "[UI] Upgrade the Achievement panel's 我的成就 tab into a filterable clickable list showing unlock conditions and route hints on click.");

            EnableBahuangManualEvent = config.Bind(
                "Content",
                "EnableBahuangManualEvent",
                true,
                "[Progression] Add 八荒六合唯我独尊功秘籍 (manual ONLY, zero MaxLevel unlock) via a once-per-round mid-game event at 灵鹫宫.");

            EnableZhenlongHighInternalCanzhang = config.Bind(
                "Progression",
                "EnableZhenlongHighInternalCanzhang",
                true,
                "[Progression] Unlock hard 8..10 InternalSkill Canzhang drops in 珍珑棋局 starting from Round 11+ (excludes hidden-boss-exclusive internal arts).");

            EnableGuestHeroAndBreakthroughEvents = config.Bind(
                "Content",
                "EnableGuestHeroAndBreakthroughEvents",
                true,
                "[Content] Add 宇文逸 (纯阳无极问答/武当大比/招募/宗师战), 黑木崖 葵花参悟 3-battle gauntlet, and 东方未明 (杭州 正/邪/宗师战) events.");

            EnableLevelBreakthrough = config.Bind(
                "Progression",
                "EnableLevelBreakthrough",
                true,
                "[Progression] Enable NG+ Level Breakthrough (R11+: Lv30, R21+: Lv35, R31+: Lv40) after clearing 1 hidden boss, synced for both player and enemies with Lv25/Lv30 damage milestones.");

            EnableImpeccableRarityUi = config.Bind(
                "UI",
                "EnableImpeccableRarityUi",
                true,
                "[UI] World A woodblock seal rarity stamps (精/良/稀/绝/神) on equipment icons, quiet 0-slot commons, and high-contrast Xuan-paper detail titles.");

            EnableEquipmentSixSlots = config.Bind(
                "Progression",
                "EnableEquipmentSixSlots",
                true,
                "[Progression] Expand maximum random equipment affix slots (AdditionTriggers) from 4 to 6 during R11+ breakthrough.");

            EnableTongfuMinigameUi = config.Bind(
                "UI",
                "EnableTongfuMinigameUi",
                true,
                "[UI] Unified World A stopwatch, segmented reward scale bar, and _tfkz unique-item checklist for 同福客栈 minigames (佟湘玉 轻功 & 白展堂 葵花点穴手).");

            EnableAutoDiceRoller = config.Bind(
                "UI",
                "EnableAutoDiceRoller",
                true,
                "[UI] Add a World A Auto-Dice Roller pill next to the RollRoleUI dice button with 10-stat theoretical min/max ranges, AND/OR targets, and Top 3 kept candidates.");

            EnableTongfuUniquePriority = config.Bind(
                "QualityOfLife",
                "EnableTongfuUniquePriority",
                true,
                "[Tongfu] Prioritize unowned _tfkz unique items over consumables inside DodgeUI reward rolls.");

            LeizhenSwordDropWeight = config.Bind(
                "QualityOfLife",
                "LeizhenSwordDropWeight",
                3,
                "[Tongfu] Drop weight multiplier for 雷震剑法秘籍 in the 14-16s DodgeUI tier (range 1..10; vanilla=1, default=3 -> 25% among 10 unowned uniques).");

            EnableWudaoCanzhangRebalance = config.Bind(
                "Progression",
                "EnableWudaoCanzhangRebalance",
                true,
                "[Wudao] Raise Canzhang scroll Yuanbao prices (Plan B: 20/12/8/4) and enforce per-round stock limits in Wudao VIP shops.");

            WudaoCanzhangPerRoundLimit = config.Bind(
                "Progression",
                "WudaoCanzhangPerRoundLimit",
                2,
                "[Wudao] Maximum purchases allowed per Canzhang scroll per Round in Wudao VIP shops (range 1..10; default=2).");

            ModRootPath = Path.Combine(gameRootPath, ModFolderName.Value);
        }
    }
}
