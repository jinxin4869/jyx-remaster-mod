using System;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Pure, Unity-independent item ordering logic shared by chest, inventory, and shop UIs.
    /// Orders items by category priority -> rarity descending -> name ascending -> PK ascending.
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
        public const int TypeSpecial = 6;
        public const int TypeSpeicalSkillBook = 7;
        public const int TypeTalentBook = 8;
        public const int TypeUpgrade = 9;
        public const int TypeCanzhang = 10;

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
                case TypeSpecial:
                    return 6;
                default:
                    return 7;
            }
        }

        public static int Compare(
            int typeA, int levelA, string nameA, string pkA,
            int typeB, int levelB, string nameB, string pkB)
        {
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
