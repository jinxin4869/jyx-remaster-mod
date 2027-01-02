namespace JyxRemasterMod.Logic
{
    public enum ItemSubFilter
    {
        All = 0,
        // Zhuangbei (装备)
        Weapon = 1,
        Armor = 2,
        Accessory = 3,
        // Miji (秘籍)
        Internal = 4,
        Fist = 5,
        Sword = 6,
        Blade = 7,
        Qimen = 8,
        SpecialOrTalent = 9,
        Canzhang = 10,
        // Costa (消耗品)
        CostaHp = 11,
        CostaMp = 12,
        CostaUtil = 13,
        // Special (特殊)
        Upgrade = 14,
        SpecialOther = 15
    }

    public struct ItemSubFilterOption
    {
        public readonly ItemSubFilter Filter;
        public readonly string Label;

        public ItemSubFilterOption(ItemSubFilter filter, string label)
        {
            Filter = filter;
            Label = label;
        }
    }

    /// <summary>
    /// Pure helper for ItemMenu Plan 2 top sub-filter pill bars across all tabs.
    /// Kept Unity-free for straightforward unit testing.
    /// </summary>
    public static class ItemSubFilterLogic
    {
        private static readonly ItemSubFilterOption[] EmptyOptions = new ItemSubFilterOption[0];

        private static readonly ItemSubFilterOption[] ZhuangbeiOptions = new[]
        {
            new ItemSubFilterOption(ItemSubFilter.All, "全部"),
            new ItemSubFilterOption(ItemSubFilter.Weapon, "武器"),
            new ItemSubFilterOption(ItemSubFilter.Armor, "防具"),
            new ItemSubFilterOption(ItemSubFilter.Accessory, "饰品")
        };

        private static readonly ItemSubFilterOption[] MijiOptions = new[]
        {
            new ItemSubFilterOption(ItemSubFilter.All, "全部"),
            new ItemSubFilterOption(ItemSubFilter.Internal, "内功"),
            new ItemSubFilterOption(ItemSubFilter.Fist, "拳掌"),
            new ItemSubFilterOption(ItemSubFilter.Sword, "剑法"),
            new ItemSubFilterOption(ItemSubFilter.Blade, "刀法"),
            new ItemSubFilterOption(ItemSubFilter.Qimen, "奇门"),
            new ItemSubFilterOption(ItemSubFilter.SpecialOrTalent, "绝技/天赋"),
            new ItemSubFilterOption(ItemSubFilter.Canzhang, "残章")
        };

        private static readonly ItemSubFilterOption[] CostaOptions = new[]
        {
            new ItemSubFilterOption(ItemSubFilter.All, "全部"),
            new ItemSubFilterOption(ItemSubFilter.CostaHp, "气血"),
            new ItemSubFilterOption(ItemSubFilter.CostaMp, "内力"),
            new ItemSubFilterOption(ItemSubFilter.CostaUtil, "解毒/增益")
        };

        private static readonly ItemSubFilterOption[] SpecialOptions = new[]
        {
            new ItemSubFilterOption(ItemSubFilter.All, "全部"),
            new ItemSubFilterOption(ItemSubFilter.Canzhang, "残章"),
            new ItemSubFilterOption(ItemSubFilter.Upgrade, "洗练/强化"),
            new ItemSubFilterOption(ItemSubFilter.SpecialOther, "任务/其他")
        };

        // ItemFilter int values (JyGame.ItemFilter)
        public const int FilterAll = 0;
        public const int FilterZhuangbei = 1;
        public const int FilterMiji = 2;
        public const int FilterCosta = 3;
        public const int FilterSpecial = 4;

        // ItemType int values (JyGame.ItemType)
        public const int TypeCosta = 0;
        public const int TypeWeapon = 1;
        public const int TypeArmor = 2;
        public const int TypeAccessories = 3;
        public const int TypeBook = 4;
        public const int TypeMission = 5;
        public const int TypeSpecialSkillBook = 6;
        public const int TypeTalentBook = 7;
        public const int TypeUpgrade = 8;
        public const int TypeSpecial = 9;
        public const int TypeCanzhang = 10;

        public static ItemSubFilterOption[] GetOptionsForTab(int itemFilter)
        {
            switch (itemFilter)
            {
                case FilterZhuangbei: return ZhuangbeiOptions;
                case FilterMiji: return MijiOptions;
                case FilterCosta: return CostaOptions;
                case FilterSpecial: return SpecialOptions;
                default: return EmptyOptions;
            }
        }

        public static bool IsValidForTab(int itemFilter, ItemSubFilter subFilter)
        {
            ItemSubFilterOption[] opts = GetOptionsForTab(itemFilter);
            for (int i = 0; i < opts.Length; i++)
            {
                if (opts[i].Filter == subFilter) return true;
            }
            return subFilter == ItemSubFilter.All;
        }

        public static bool Matches(
            int itemFilter,
            ItemSubFilter subFilter,
            int itemType,
            bool isInternalBook,
            int skillType,
            bool hasHpTrigger,
            bool hasMpTrigger,
            bool hasUtilTrigger)
        {
            // Base tab filter (also allows Canzhang to show inside Miji -> 残章)
            if (itemFilter == FilterCosta && itemType != TypeCosta) return false;
            if (itemFilter == FilterZhuangbei
                && itemType != TypeWeapon && itemType != TypeArmor && itemType != TypeAccessories) return false;
            if (itemFilter == FilterMiji)
            {
                bool isMijiBase = itemType == TypeBook || itemType == TypeSpecialSkillBook || itemType == TypeTalentBook;
                bool isMijiCanzhang = subFilter == ItemSubFilter.Canzhang && itemType == TypeCanzhang;
                if (!isMijiBase && !isMijiCanzhang) return false;
            }
            if (itemFilter == FilterSpecial
                && itemType != TypeSpecial && itemType != TypeUpgrade && itemType != TypeCanzhang && itemType != TypeMission) return false;

            if (subFilter == ItemSubFilter.All) return true;

            switch (subFilter)
            {
                case ItemSubFilter.Weapon: return itemType == TypeWeapon;
                case ItemSubFilter.Armor: return itemType == TypeArmor;
                case ItemSubFilter.Accessory: return itemType == TypeAccessories;

                case ItemSubFilter.Internal: return itemType == TypeBook && isInternalBook;
                case ItemSubFilter.Fist: return itemType == TypeBook && !isInternalBook && skillType == 0;
                case ItemSubFilter.Sword: return itemType == TypeBook && !isInternalBook && skillType == 1;
                case ItemSubFilter.Blade: return itemType == TypeBook && !isInternalBook && skillType == 2;
                case ItemSubFilter.Qimen: return itemType == TypeBook && !isInternalBook && skillType == 3;
                case ItemSubFilter.SpecialOrTalent: return itemType == TypeSpecialSkillBook || itemType == TypeTalentBook;
                case ItemSubFilter.Canzhang: return itemType == TypeCanzhang;

                case ItemSubFilter.CostaHp: return itemType == TypeCosta && hasHpTrigger;
                case ItemSubFilter.CostaMp: return itemType == TypeCosta && hasMpTrigger;
                case ItemSubFilter.CostaUtil: return itemType == TypeCosta && hasUtilTrigger;

                case ItemSubFilter.Upgrade: return itemType == TypeUpgrade;
                case ItemSubFilter.SpecialOther: return itemType == TypeSpecial || itemType == TypeMission;
                default: return true;
            }
        }
    }
}
