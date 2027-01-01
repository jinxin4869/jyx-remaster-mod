using System;

namespace JyxRemasterMod.Logic
{
    public enum ItemSortMode
    {
        CategoryThenRarity = 0,
        RarityDesc = 1,
        NameAsc = 2
    }

    /// <summary>
    /// Pure, Unity-independent item ordering logic shared by chest, inventory, and shop UIs.
    /// Supports cycling between Category->Rarity, Rarity descending, and Name ascending.
    /// </summary>
    public static class ItemSortKey
    {
        // Mirrors JyGame.ItemType enum integer values so this class remains Unity/game-assembly independent.
        public const int TypeCosta = 0;
        public const int TypeWeapon = 1;
        public const int TypeArmor = 2;
        public const int TypeAccessories = 3;
        public const int TypeBook = 4;
        public const int TypeMission = 5;
        public const int TypeSpeicalSkillBook = 6;
        public const int TypeTalentBook = 7;
        public const int TypeUpgrade = 8;
        public const int TypeSpecial = 9;
        public const int TypeCanzhang = 10;

        public static ItemSortMode NormalizeMode(int mode)
        {
            if (mode == (int)ItemSortMode.RarityDesc)
            {
                return ItemSortMode.RarityDesc;
            }
            if (mode == (int)ItemSortMode.NameAsc)
            {
                return ItemSortMode.NameAsc;
            }
            return ItemSortMode.CategoryThenRarity;
        }

        public static ItemSortMode NextMode(ItemSortMode current)
        {
            switch (current)
            {
                case ItemSortMode.CategoryThenRarity:
                    return ItemSortMode.RarityDesc;
                case ItemSortMode.RarityDesc:
                    return ItemSortMode.NameAsc;
                default:
                    return ItemSortMode.CategoryThenRarity;
            }
        }

        public static string GetModeLabel(ItemSortMode mode)
        {
            switch (mode)
            {
                case ItemSortMode.RarityDesc:
                    return "排序：稀有度";
                case ItemSortMode.NameAsc:
                    return "排序：名称";
                default:
                    return "排序：品类·稀有";
            }
        }

        public static int GetCategoryRank(int itemType)
        {
            switch (itemType)
            {
                case TypeBook:
                case TypeSpeicalSkillBook:
                    return 0;
                case TypeTalentBook:
                    return 1;
                case TypeWeapon:
                    return 2;
                case TypeArmor:
                    return 3;
                case TypeAccessories:
                    return 4;
                case TypeCosta:
                    return 5;
                case TypeUpgrade:
                case TypeSpecial:
                case TypeCanzhang:
                    return 6;
                default:
                    return 7;
            }
        }

        public static int Compare(
            int typeA, int levelA, string nameA, string pkA,
            int typeB, int levelB, string nameB, string pkB,
            ItemSortMode mode = ItemSortMode.CategoryThenRarity)
        {
            if (mode == ItemSortMode.RarityDesc)
            {
                int rCmp = levelB.CompareTo(levelA);
                if (rCmp != 0)
                {
                    return rCmp;
                }
                int tCmp = GetCategoryRank(typeA).CompareTo(GetCategoryRank(typeB));
                if (tCmp != 0)
                {
                    return tCmp;
                }
                int nCmp = string.CompareOrdinal(nameA ?? string.Empty, nameB ?? string.Empty);
                return nCmp != 0 ? nCmp : string.CompareOrdinal(pkA ?? string.Empty, pkB ?? string.Empty);
            }

            if (mode == ItemSortMode.NameAsc)
            {
                int nCmp = string.CompareOrdinal(nameA ?? string.Empty, nameB ?? string.Empty);
                if (nCmp != 0)
                {
                    return nCmp;
                }
                int rCmp = levelB.CompareTo(levelA);
                return rCmp != 0 ? rCmp : string.CompareOrdinal(pkA ?? string.Empty, pkB ?? string.Empty);
            }

            // Default: CategoryThenRarity
            int typeCmp = GetCategoryRank(typeA).CompareTo(GetCategoryRank(typeB));
            if (typeCmp != 0)
            {
                return typeCmp;
            }

            int rarityCmp = levelB.CompareTo(levelA);
            if (rarityCmp != 0)
            {
                return rarityCmp;
            }

            int nameCmp = string.CompareOrdinal(nameA ?? string.Empty, nameB ?? string.Empty);
            if (nameCmp != 0)
            {
                return nameCmp;
            }

            return string.CompareOrdinal(pkA ?? string.Empty, pkB ?? string.Empty);
        }
    }
}
