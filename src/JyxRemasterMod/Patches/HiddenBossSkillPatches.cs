using System;
using System.Collections.Generic;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Implements the 2 endgame hidden boss encounters &amp; 7 exclusive Mojia/Heiyan super arts:
    /// - 武道大会 Rank 1 hidden boss 魔君残影 (5v3, Base HP 35,000) -> choose 1 of 5 Mojia manuals OR Canzhang per Round.
    /// - 黑木崖密洞 (Round 2+) hidden boss 黑炎神秘使者 (5v3, Base HP 20,000) -> choose 1 of 2 Heiyan manuals OR Canzhang per Round.
    /// - None of the 7 manuals or their Canzhang scrolls are sold in VIP shops.
    /// - Enforces Male=墨阳神功, Female=墨阴神功, Neutral (天赋【阉人】)=Both on ItemInstance.CanEquip &amp; EquipCase.
    /// - Defeat never causes Game Over.
    /// </summary>
    [HarmonyPatch]
    internal static class HiddenBossSkillPatches
    {
        public const string MojunBattleStory = "mod_hidden_mojun_start";
        public const string HeiyanBattleStory = "mod_hidden_heiyan_start";

        public static string GetGlobalRoundClaimKey(BossSkillGroup group, int round)
        {
            return HiddenBossSkillLogic.GetRewardClaimKey(group) + "_r" + Math.Max(1, round);
        }

        public static bool HasClaimedGroupThisRound(BossSkillGroup group)
        {
            if (RuntimeData.Instance == null)
            {
                return false;
            }
            string kvKey = HiddenBossSkillLogic.GetRewardClaimKey(group);
            if (RuntimeData.Instance.KeyValues != null && RuntimeData.Instance.KeyValues.ContainsKey(kvKey))
            {
                return true;
            }
            // Strict per-round GlobalData lock (hidden bosses ONLY; never touches vanilla story events)
            string gKey = GetGlobalRoundClaimKey(group, RuntimeData.Instance.Round);
            return GlobalData.GetParam(gKey) > 0;
        }

        private static void MarkGroupClaimedThisRound(BossSkillGroup group)
        {
            if (RuntimeData.Instance == null) return;
            string kvKey = HiddenBossSkillLogic.GetRewardClaimKey(group);
            if (RuntimeData.Instance.KeyValues != null)
            {
                RuntimeData.Instance.KeyValues[kvKey] = "1";
            }
            string gKey = GetGlobalRoundClaimKey(group, RuntimeData.Instance.Round);
            GlobalData.SetParam(gKey, 1);
            GlobalData.Save();
        }

        // 1. Gender / Neutral (阉人) rule on ItemInstance.CanEquip(Role)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemInstance), nameof(ItemInstance.CanEquip), new[] { typeof(Role) })]
        private static void CanEquipHiddenManualPostfix(ItemInstance __instance, Role r, ref bool __result)
        {
            if (!__result || !Plugin.OverrideConfig.EnableHiddenBossEvents.Value || __instance == null || r == null)
            {
                return;
            }

            if (!HiddenBossSkillLogic.CanRoleEquipManual(__instance.Name, r.Female, r.HasTalent(HiddenBossSkillLogic.EunuchTalentName)))
            {
                __result = false;
            }
        }

        // 2. Append gender/eunuch requirement to ItemInstance.EquipCase (shown in ItemDetail & error MessageBox)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemInstance), nameof(ItemInstance.EquipCase), MethodType.Getter)]
        private static void EquipCaseHiddenManualPostfix(ItemInstance __instance, ref string __result)
        {
            if (!Plugin.OverrideConfig.EnableHiddenBossEvents.Value || __instance == null)
            {
                return;
            }

            string genderReq = HiddenBossSkillLogic.GetGenderRequirementText(__instance.Name);
            if (string.IsNullOrEmpty(genderReq))
            {
                return;
            }

            if (string.IsNullOrEmpty(__result))
            {
                __result = genderReq;
            }
            else if (__result.IndexOf(genderReq, StringComparison.Ordinal) < 0)
            {
                __result = __result + " " + genderReq;
            }
        }

        // 3. XML injections: items, roles, battles, storys, maps (intentionally NOT shops.xml!)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void GetXmlHiddenBossPostfix(string url, ref string __result)
        {
            if (!Plugin.OverrideConfig.EnableHiddenBossEvents.Value || string.IsNullOrEmpty(__result))
            {
                return;
            }

            if (string.Equals(url, "items", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchItemsXml(__result);
            }
            else if (string.Equals(url, "roles", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchRolesXml(__result);
            }
            else if (string.Equals(url, "battles", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchBattlesXml(__result);
            }
            else if (string.Equals(url, "storys", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchStorysXml(__result);
            }
            else if (string.Equals(url, "maps", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchMapsXml(__result);
            }
            else if (string.Equals(url, "internal_skills", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchHeiyanInternalSkillXml(__result);
            }
            else if (string.Equals(url, "skills", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchHeiyanSwordSkillXml(__result);
            }
            else if (string.Equals(url, "aoyis", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchHeiyanAoyiXml(__result);
            }
        }

        // 4. Custom StoryAction: MOD_HIDDEN_REWARD ("mojia" / "heiyan")
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapUI), "ExecuteAction")]
        private static bool ExecuteHiddenRewardActionPrefix(MapUI __instance, StoryAction action, CommonSettings.VoidCallBack callback)
        {
            if (!Plugin.OverrideConfig.EnableHiddenBossEvents.Value || __instance == null || action == null)
            {
                return true;
            }

            if (string.Equals(action.type, "MOD_HIDDEN_REWARD", StringComparison.Ordinal))
            {
                BossSkillGroup group = string.Equals(action.value, "heiyan", StringComparison.OrdinalIgnoreCase)
                    ? BossSkillGroup.Heiyan
                    : BossSkillGroup.Mojia;
                string returnMap = group == BossSkillGroup.Heiyan ? "黑木崖密洞" : "武道大会";
                string speaker = group == BossSkillGroup.Heiyan ? "神秘使者" : "魔君";

                ShowHiddenBossRewardFlow(__instance, group, returnMap, speaker);
                return false;
            }

            return true;
        }

        private static void ShowHiddenBossRewardFlow(MapUI mapUi, BossSkillGroup group, string returnMap, string speaker)
        {
            if (HasClaimedGroupThisRound(group))
            {
                int bonusYuanbao = group == BossSkillGroup.Mojia ? 3 : 2;
                int bonusSilver = group == BossSkillGroup.Mojia ? 8000 : 5000;
                RuntimeData.Instance.Yuanbao += bonusYuanbao;
                RuntimeData.Instance.Money += bonusSilver;
                AudioManager.Instance.PlayEffect("音效.升级");

                string groupTitle = group == BossSkillGroup.Mojia ? "墨家绝学" : "黑炎绝学";
                mapUi.ShowDialog(
                    speaker,
                    string.Format(
                        "好身手！不过本轮周目的【{0}】武学奖赏已领取完毕（下周目重置后可再次领取）。权且奉上元宝+{1}、银两+{2}以敬强者！",
                        groupTitle,
                        bonusYuanbao,
                        bonusSilver),
                    delegate { mapUi.LoadMap(returnMap); });
                return;
            }

            HiddenBossSkillSpec[] specs = HiddenBossSkillLogic.GetSpecsByGroup(group);
            List<string> labels = new List<string>();
            for (int i = 0; i < specs.Length; i++)
            {
                HiddenBossSkillSpec s = specs[i];
                int curCap = GlobalData.GetSkillMaxLevel(s.SkillName);
                string genderNote = s.GenderRule == BossGenderRule.MaleOrNeutral
                    ? "・男/阉"
                    : (s.GenderRule == BossGenderRule.FemaleOrNeutral ? "・女/阉" : string.Empty);
                labels.Add(string.Format(
                    "[[yellow:{0}]]（{1}{2}｜当前全档上限Lv.{3}）",
                    s.SkillName,
                    s.IsInternalSkill ? "内功" : "外功",
                    genderNote,
                    curCap));
            }

            string prompt = group == BossSkillGroup.Mojia
                ? "魔君残影消散之际留下一卷墨玉秘匣：每周目限选1项【墨家绝学】秘本或残章！"
                : "黑炎使者退入暗影，留下一枚幽炎秘匣：每周目限选1项【黑炎绝学】秘本或残章！";

            mapUi.LoadSelection(prompt, labels, delegate(int skillIdx)
            {
                if (skillIdx < 0 || skillIdx >= specs.Length)
                {
                    mapUi.LoadMap(returnMap);
                    return;
                }
                ShowManualOrCanzhangChoice(mapUi, group, specs[skillIdx], returnMap, speaker);
            }, speaker);
        }

        private static void ShowManualOrCanzhangChoice(
            MapUI mapUi,
            BossSkillGroup group,
            HiddenBossSkillSpec spec,
            string returnMap,
            string speaker)
        {
            int curCap = GlobalData.GetSkillMaxLevel(spec.SkillName);
            List<string> formLabels = new List<string>
            {
                string.Format("[[yellow:【秘本】{0} ×1]]（未修习角色可装备修至Lv.{1}）", spec.ManualItemName, spec.TeachMaxLevel),
                string.Format("[[yellow:【残章】{0} ×1]]（永久解锁等级上限+1，当前Lv.{1}/20）", spec.CanzhangItemName, curCap),
                "返回重新选择武学"
            };

            string header = string.Format("已选择【{0}】，请决定本轮周目领取形式（每周目仅1次）：", spec.SkillName);
            mapUi.LoadSelection(header, formLabels, delegate(int formIdx)
            {
                if (formIdx == 0 || formIdx == 1)
                {
                    string rewardItemName = formIdx == 0 ? spec.ManualItemName : spec.CanzhangItemName;
                    Item item = Item.GetItem(rewardItemName);
                    if (item == null)
                    {
                        Plugin.Log.LogError("[HiddenBoss] Failed to resolve reward item: " + rewardItemName);
                        mapUi.LoadMap(returnMap);
                        return;
                    }

                    RuntimeData.Instance.addItem(item, 1);
                    MarkGroupClaimedThisRound(group);
                    AudioManager.Instance.PlayEffect("音效.升级");

                    mapUi.ShowDialog(
                        "主角",
                        string.Format("获得隐藏强敌限定珍宝：【{0}】×1！（本轮周目该系列奖赏已领取，下周目可再度挑战领取）", rewardItemName),
                        delegate { mapUi.LoadMap(returnMap); });
                }
                else
                {
                    ShowHiddenBossRewardFlow(mapUi, group, returnMap, speaker);
                }
            }, speaker);
        }

        private static string PatchItemsXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                int added = 0;
                for (int i = 0; i < HiddenBossSkillLogic.AllSpecs.Length; i++)
                {
                    HiddenBossSkillSpec spec = HiddenBossSkillLogic.AllSpecs[i];
                    if (root.SelectSingleNode("item[@name='" + spec.ManualItemName + "']") != null)
                    {
                        continue;
                    }

                    XmlElement item = doc.CreateElement("item");
                    item.SetAttribute("name", spec.ManualItemName);
                    item.SetAttribute("desc", spec.Description);
                    item.SetAttribute("pic", spec.PicKey);
                    item.SetAttribute("type", "4");
                    item.SetAttribute("level", spec.RarityLevel.ToString());
                    item.SetAttribute("price", "-1");
                    item.SetAttribute("cd", "0");
                    item.SetAttribute("drop", "false");
                    item.SetAttribute("talent", string.Empty);

                    XmlElement trig = doc.CreateElement("trigger");
                    trig.SetAttribute("name", spec.IsInternalSkill ? "internalskill" : "skill");
                    trig.SetAttribute("argvs", spec.SkillName + "," + spec.TeachMaxLevel);
                    item.AppendChild(trig);

                    for (int r = 0; r < spec.RequireSpecs.Length; r++)
                    {
                        string[] kv = spec.RequireSpecs[r].Split(':');
                        if (kv.Length == 2)
                        {
                            XmlElement req = doc.CreateElement("require");
                            req.SetAttribute("name", kv[0]);
                            req.SetAttribute("argvs", kv[1]);
                            item.AppendChild(req);
                        }
                    }

                    root.AppendChild(item);
                    added++;
                }

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[HiddenBoss] Injected exclusive Mojia/Heiyan manuals into items.xml: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[HiddenBoss] Failed to patch items.xml: " + ex);
            }
            return xml;
        }

        private static string PatchRolesXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                int added = 0;

                // Boss 1: 魔君残影 (default Base HP 35,000, configurable)
                if (root.SelectSingleNode("role[@key='mod_boss_mojun']") == null)
                {
                    int mojunHp = HiddenBossSkillLogic.ClampBossHp(
                        Plugin.OverrideConfig.MojunShadowBaseHp.Value,
                        HiddenBossSkillLogic.DefaultMojunShadowBaseHp);

                    XmlElement mojun = CreateBossRoleElement(
                        doc,
                        "mod_boss_mojun",
                        "魔君残影",
                        "头像.魔君2",
                        "mojun",
                        mojunHp,
                        50000,
                        140,
                        175,
                        "死生茫茫#清心#孤独求败#墨家传人#乾坤大挪移#铁拳无双");

                    AppendRoleInternal(doc, mojun, "墨阳神功", 15, true);
                    AppendRoleInternal(doc, mojun, "墨阴神功", 15, false);
                    AppendRoleSkill(doc, mojun, "墨拳", 15);
                    AppendRoleSkill(doc, mojun, "墨剑", 15);
                    AppendRoleSkill(doc, mojun, "缚星锁", 15);
                    root.AppendChild(mojun);
                    added++;
                }

                // Boss 2: 黑炎神秘使者 (default Base HP 20,000, configurable)
                if (root.SelectSingleNode("role[@key='mod_boss_heiyan']") == null)
                {
                    int heiyanHp = HiddenBossSkillLogic.ClampBossHp(
                        Plugin.OverrideConfig.HeiyanBossBaseHp.Value,
                        HiddenBossSkillLogic.DefaultHeiyanBossBaseHp);

                    XmlElement heiyan = CreateBossRoleElement(
                        doc,
                        "mod_boss_heiyan",
                        "黑炎神秘使者",
                        "头像.神秘人",
                        "heiyiren",
                        heiyanHp,
                        30000,
                        120,
                        150,
                        "死生茫茫#黑天死炎#轻功大师#乾坤大挪移#清心#破甲");

                    AppendRoleInternal(doc, heiyan, "黑炎心法", 15, true);
                    AppendRoleSkill(doc, heiyan, "烈焰黑剑", 15);
                    AppendRoleSkill(doc, heiyan, "烈焰黑枪", 15);
                    root.AppendChild(heiyan);
                    added++;
                }

                if (added > 0)
                {
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[HiddenBoss] Failed to patch roles.xml: " + ex);
            }
            return xml;
        }

        private static XmlElement CreateBossRoleElement(
            XmlDocument doc,
            string key,
            string name,
            string head,
            string animation,
            int maxHp,
            int maxMp,
            int baseAttr,
            int weaponAttr,
            string talents)
        {
            XmlElement role = doc.CreateElement("role");
            role.SetAttribute("key", key);
            role.SetAttribute("name", name);
            role.SetAttribute("head", head);
            role.SetAttribute("animation", animation);
            role.SetAttribute("arena", "no");
            role.SetAttribute("female", "0");
            role.SetAttribute("level", "30");
            role.SetAttribute("maxhp", maxHp.ToString());
            role.SetAttribute("maxmp", maxMp.ToString());
            role.SetAttribute("bili", baseAttr.ToString());
            role.SetAttribute("shenfa", baseAttr.ToString());
            role.SetAttribute("dingli", baseAttr.ToString());
            role.SetAttribute("gengu", baseAttr.ToString());
            role.SetAttribute("fuyuan", baseAttr.ToString());
            role.SetAttribute("wuxing", baseAttr.ToString());
            role.SetAttribute("quanzhang", weaponAttr.ToString());
            role.SetAttribute("jianfa", weaponAttr.ToString());
            role.SetAttribute("daofa", weaponAttr.ToString());
            role.SetAttribute("qimen", weaponAttr.ToString());
            role.SetAttribute("wuxue", "-1");
            role.SetAttribute("grow_template", string.Empty);
            role.SetAttribute("talent", talents);

            role.AppendChild(doc.CreateElement("special_skills"));
            role.AppendChild(doc.CreateElement("internal_skills"));
            role.AppendChild(doc.CreateElement("items"));
            role.AppendChild(doc.CreateElement("skills"));
            return role;
        }

        private static void AppendRoleInternal(XmlDocument doc, XmlElement role, string name, int lv, bool equipped)
        {
            XmlNode container = role.SelectSingleNode("internal_skills");
            if (container == null) return;
            XmlElement el = doc.CreateElement("internal_skill");
            el.SetAttribute("name", name);
            el.SetAttribute("level", lv.ToString());
            el.SetAttribute("maxlevel", lv.ToString());
            el.SetAttribute("equipped", equipped ? "1" : "0");
            container.AppendChild(el);
        }

        private static void AppendRoleSkill(XmlDocument doc, XmlElement role, string name, int lv)
        {
            XmlNode container = role.SelectSingleNode("skills");
            if (container == null) return;
            XmlElement el = doc.CreateElement("skill");
            el.SetAttribute("name", name);
            el.SetAttribute("level", lv.ToString());
            el.SetAttribute("maxlevel", lv.ToString());
            container.AppendChild(el);
        }

        private static string PatchBattlesXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                int added = 0;
                added += EnsureHiddenBossBattle(doc, root, "mod_hidden_mojun", "mojiao", "音乐.武林至尊", new[] { "mod_boss_mojun", "神秘使者", "神秘使者" });
                added += EnsureHiddenBossBattle(doc, root, "mod_hidden_heiyan", "heiyijiao", "音乐.紧张感", new[] { "mod_boss_heiyan", "神秘刺史", "神秘刺史" });

                if (added > 0)
                {
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[HiddenBoss] Failed to patch battles.xml: " + ex);
            }
            return xml;
        }

        private static int EnsureHiddenBossBattle(
            XmlDocument doc,
            XmlElement root,
            string battleKey,
            string mapKey,
            string music,
            string[] enemyKeys)
        {
            if (root.SelectSingleNode("battle[@key='" + battleKey + "']") != null) return 0;

            XmlElement battle = doc.CreateElement("battle");
            battle.SetAttribute("key", battleKey);
            battle.SetAttribute("mapkey", mapKey);
            battle.SetAttribute("music", music);
            battle.SetAttribute("must", string.Empty);

            XmlElement rolesNode = doc.CreateElement("roles");

            // Up to 5 player slots (1..5 flexible deployment)
            int[,] allyCoords = { { 2, 0 }, { 2, 1 }, { 2, 2 }, { 2, 3 }, { 1, 2 } };
            for (int i = 0; i < 5; i++)
            {
                XmlElement slot = doc.CreateElement("role");
                slot.SetAttribute("team", "1");
                slot.SetAttribute("key", string.Empty);
                slot.SetAttribute("index", i.ToString());
                slot.SetAttribute("x", allyCoords[i, 0].ToString());
                slot.SetAttribute("y", allyCoords[i, 1].ToString());
                slot.SetAttribute("face", "1");
                rolesNode.AppendChild(slot);
            }

            // 1 Boss + 2 Escorts
            int[,] enemyCoords = { { 8, 2 }, { 8, 1 }, { 8, 3 } };
            for (int i = 0; i < enemyKeys.Length && i < 3; i++)
            {
                XmlElement slot = doc.CreateElement("role");
                slot.SetAttribute("team", "2");
                slot.SetAttribute("key", enemyKeys[i]);
                slot.SetAttribute("index", string.Empty);
                slot.SetAttribute("x", enemyCoords[i, 0].ToString());
                slot.SetAttribute("y", enemyCoords[i, 1].ToString());
                slot.SetAttribute("face", "0");
                rolesNode.AppendChild(slot);
            }

            battle.AppendChild(rolesNode);
            battle.AppendChild(doc.CreateElement("random"));
            root.AppendChild(battle);
            return 1;
        }

        private static string PatchStorysXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                // 1. Mojun Shadow (武道大会 Rank 1 -> 墨家5種)
                if (root.SelectSingleNode("story[@name='" + MojunBattleStory + "']") == null)
                {
                    XmlElement st = doc.CreateElement("story");
                    st.SetAttribute("name", MojunBattleStory);
                    AppendAction(doc, st, "DIALOG", "魔君#哼……竟有人能登顶武道大会天下第一。既如此，便接下本座一缕残影与墨家五绝的考验吧！");
                    AppendAction(doc, st, "BATTLE", "mod_hidden_mojun");
                    AppendResult(doc, st, "story", "mod_hidden_mojun_win", "win");
                    AppendResult(doc, st, "story", "mod_hidden_mojun_lose", "lose");
                    root.AppendChild(st);
                }

                if (root.SelectSingleNode("story[@name='mod_hidden_mojun_win']") == null)
                {
                    XmlElement sw = doc.CreateElement("story");
                    sw.SetAttribute("name", "mod_hidden_mojun_win");
                    AppendAction(doc, sw, "MOD_HIDDEN_REWARD", "mojia");
                    root.AppendChild(sw);
                }

                if (root.SelectSingleNode("story[@name='mod_hidden_mojun_lose']") == null)
                {
                    XmlElement sl = doc.CreateElement("story");
                    sl.SetAttribute("name", "mod_hidden_mojun_lose");
                    AppendAction(doc, sl, "DIALOG", "魔君#实力尚欠火候……整顿武备之后，随时可再来领教墨家绝学！（挑战失败不结束游戏）");
                    AppendResult(doc, sl, "map", "武道大会", "0");
                    root.AppendChild(sl);
                }

                // 2. Heiyan Envoy (黑木崖密洞 Round 2+ -> 黒炎2種)
                if (root.SelectSingleNode("story[@name='" + HeiyanBattleStory + "']") == null)
                {
                    XmlElement st = doc.CreateElement("story");
                    st.SetAttribute("name", HeiyanBattleStory);
                    AppendAction(doc, st, "DIALOG", "神秘使者#二周目以上的异世来客……居然能寻到此处的黑炎密坛。若能胜过我与护法，便准你取走一卷黑炎秘传！");
                    AppendAction(doc, st, "SELECT", "主角#是否迎战【黑炎神秘使者】？（5v3・每周目限领1项黑炎绝学・败北不结束游戏）#迎战黑炎使者#暂且退去");
                    AppendResult(doc, st, "story", "mod_hidden_heiyan_battle", "0");
                    root.AppendChild(st);
                }

                if (root.SelectSingleNode("story[@name='mod_hidden_heiyan_battle']") == null)
                {
                    XmlElement sb = doc.CreateElement("story");
                    sb.SetAttribute("name", "mod_hidden_heiyan_battle");
                    AppendAction(doc, sb, "BATTLE", "mod_hidden_heiyan");
                    AppendResult(doc, sb, "story", "mod_hidden_heiyan_win", "win");
                    AppendResult(doc, sb, "story", "mod_hidden_heiyan_lose", "lose");
                    root.AppendChild(sb);
                }

                if (root.SelectSingleNode("story[@name='mod_hidden_heiyan_win']") == null)
                {
                    XmlElement sw = doc.CreateElement("story");
                    sw.SetAttribute("name", "mod_hidden_heiyan_win");
                    AppendAction(doc, sw, "MOD_HIDDEN_REWARD", "heiyan");
                    root.AppendChild(sw);
                }

                if (root.SelectSingleNode("story[@name='mod_hidden_heiyan_lose']") == null)
                {
                    XmlElement sl = doc.CreateElement("story");
                    sl.SetAttribute("name", "mod_hidden_heiyan_lose");
                    AppendAction(doc, sl, "DIALOG", "神秘使者#黑炎之威岂是等闲？待你功力再进一层，再来黑木崖密洞相见吧！（挑战失败不结束游戏）");
                    AppendResult(doc, sl, "map", "黑木崖密洞", "0");
                    root.AppendChild(sl);
                }

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[HiddenBoss] Failed to patch storys.xml: " + ex);
            }
            return xml;
        }

        private static string PatchMapsXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                XmlElement cave = root.SelectSingleNode("map[@name='黑木崖密洞']") as XmlElement;
                if (cave != null && cave.SelectSingleNode("mapunit[@name='黑炎密坛']") == null)
                {
                    XmlElement unit = doc.CreateElement("mapunit");
                    unit.SetAttribute("name", "黑炎密坛");
                    unit.SetAttribute("description", "二周目以后方才显现的幽暗石坛，隐隐翻涌着漆黑烈焰（隐藏强敌・黑炎绝学）");
                    unit.SetAttribute("pic", "头像.杀手黑");
                    unit.SetAttribute("x", "-1");
                    unit.SetAttribute("y", "-1");

                    XmlElement ev = doc.CreateElement("event");
                    ev.SetAttribute("type", "story");
                    ev.SetAttribute("value", HeiyanBattleStory);
                    ev.SetAttribute("probability", "100");
                    ev.SetAttribute("repeat", string.Empty);
                    ev.SetAttribute("image", "头像.杀手黑");
                    ev.SetAttribute("description", string.Empty);

                    XmlElement cond = doc.CreateElement("condition");
                    cond.SetAttribute("type", "zhoumu_greater_than");
                    cond.SetAttribute("value", "2");
                    ev.AppendChild(cond);

                    unit.AppendChild(ev);
                    cave.AppendChild(unit);
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[HiddenBoss] Failed to patch maps.xml: " + ex);
            }
            return xml;
        }

        private static void AppendAction(XmlDocument doc, XmlElement story, string type, string value)
        {
            XmlElement act = doc.CreateElement("action");
            act.SetAttribute("type", type);
            act.SetAttribute("value", value);
            story.AppendChild(act);
        }

        private static void AppendResult(XmlDocument doc, XmlElement story, string type, string value, string ret)
        {
            XmlElement res = doc.CreateElement("result");
            res.SetAttribute("type", type);
            res.SetAttribute("value", value);
            res.SetAttribute("ret", ret);
            story.AppendChild(res);
        }

        private static string PatchHeiyanInternalSkillXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement sk = doc.SelectSingleNode("//internal_skill[@name='黑炎心法']") as XmlElement;
                if (sk == null) return xml;

                XmlNodeList oldTriggers = sk.SelectNodes("trigger");
                if (oldTriggers != null)
                {
                    for (int i = oldTriggers.Count - 1; i >= 0; i--)
                    {
                        sk.RemoveChild(oldTriggers[i]);
                    }
                }

                sk.SetAttribute("info", "神秘的黑暗武学。Lv5根骨+15；Lv10装备获【魔神降临】且烈焰黑剑+30%；Lv12集气+0.25；Lv15常驻【魔神降临】；Lv18暴击+10%；Lv20奥义【焚天幽垠】强化。");
                AppendTrigger(doc, sk, "5", "attribute", "根骨,15");
                AppendTrigger(doc, sk, "10", "eq_talent", "魔神降临");
                AppendTrigger(doc, sk, "10", "powerup_skill", "烈焰黑剑,30");
                AppendTrigger(doc, sk, "12", "sp", "0.25");
                AppendTrigger(doc, sk, "15", "talent", "魔神降临");
                AppendTrigger(doc, sk, "18", "critical", "10");
                AppendTrigger(doc, sk, "20", "powerup_aoyi", "黑炎绝学.焚天幽垠,20,10");
                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError("[HiddenBoss] Failed to buff 黑炎心法: " + ex.Message);
                return xml;
            }
        }

        private static string PatchHeiyanSwordSkillXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement sk = doc.SelectSingleNode("//skill[@name='烈焰黑剑']") as XmlElement;
                if (sk == null) return xml;

                sk.SetAttribute("buff", "中毒.4#缓速.4#内伤.4#伤害加深.3");
                sk.SetAttribute("info", "神秘的黑暗剑道绝学。Lv10使剑技巧+20；Lv12暴击+15%；Lv15剑法+20；Lv18奥义【焚天幽垠】强化。");

                EnsureSkillTrigger(doc, sk, "12", "critical", "15");
                EnsureSkillTrigger(doc, sk, "15", "attribute", "剑法,20");
                EnsureSkillTrigger(doc, sk, "18", "powerup_aoyi", "黑炎绝学.焚天幽垠,15,5");

                XmlElement uq = sk.SelectSingleNode("unique[@name='烈焰黑剑.幽垠']") as XmlElement;
                if (uq != null)
                {
                    uq.SetAttribute("buff", "内伤.4.3.100#伤害加深.4.3.100#重伤.3.3.100");
                }
                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError("[HiddenBoss] Failed to buff 烈焰黑剑: " + ex.Message);
                return xml;
            }
        }

        private static string PatchHeiyanAoyiXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null || root.SelectSingleNode("aoyi[@name='黑炎绝学.焚天幽垠']") != null)
                {
                    return xml;
                }

                XmlElement a1 = doc.CreateElement("aoyi");
                a1.SetAttribute("name", "黑炎绝学.焚天幽垠");
                a1.SetAttribute("start", "烈焰黑剑");
                a1.SetAttribute("level", "10");
                a1.SetAttribute("probability", "0.35");
                a1.SetAttribute("animation", "heixue");
                a1.SetAttribute("buff", "伤害加深.4.3.100#内伤.5.3.100#重伤.4.3.100#魔神降临.1.2.100");
                XmlElement c1 = doc.CreateElement("condition");
                c1.SetAttribute("type", "internal_skill");
                c1.SetAttribute("value", "黑炎心法");
                c1.SetAttribute("level", "10");
                a1.AppendChild(c1);
                root.AppendChild(a1);

                XmlElement a2 = doc.CreateElement("aoyi");
                a2.SetAttribute("name", "黑炎绝学.焚天幽垠");
                a2.SetAttribute("start", "烈焰黑剑");
                a2.SetAttribute("level", "10");
                a2.SetAttribute("probability", "0.25");
                a2.SetAttribute("animation", "heixue");
                a2.SetAttribute("buff", "伤害加深.4.3.100#内伤.5.3.100#重伤.4.3.100#魔神降临.1.2.100");
                XmlElement c2 = doc.CreateElement("condition");
                c2.SetAttribute("type", "talent");
                c2.SetAttribute("value", "魔神降临");
                a2.AppendChild(c2);
                root.AppendChild(a2);

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError("[HiddenBoss] Failed to inject 黑炎绝学.焚天幽垠: " + ex.Message);
                return xml;
            }
        }

        private static void AppendTrigger(XmlDocument doc, XmlElement parent, string lv, string name, string argvs)
        {
            XmlElement t = doc.CreateElement("trigger");
            t.SetAttribute("lv", lv);
            t.SetAttribute("name", name);
            t.SetAttribute("argvs", argvs);
            parent.AppendChild(t);
        }

        private static void EnsureSkillTrigger(XmlDocument doc, XmlElement parent, string lv, string name, string argvs)
        {
            if (parent.SelectSingleNode("trigger[@lv='" + lv + "' and @name='" + name + "']") != null)
            {
                return;
            }
            AppendTrigger(doc, parent, lv, name, argvs);
        }
    }
}
