namespace RnSArchipelago.Types
{
    public static class Enums
    {
        internal enum RunTypeSetting
        {
            Kingdom = 0,
            Extra = 1,
            Either = 2,
            Combined = 3
        }

        internal enum ItemSetting
        {
            None = 0,
            Itemset = 1,
            Full = 2
        }

        internal enum UpgradeSetting
        {
            None = 0,
            Simple = 1,
            Full = 2
        }

        internal enum PotionSetting
        {
            None = 0,
            Locked = 1,
            Roulette = 2
        }

        internal enum GoalSetting
        {
            Shira = 1,
            Witch = 2,
            Both = 3
        }

        internal enum ShopSetting
        {
            None = 0,
            Global = 1,
            Regional = 2
        }

        [Flags]
        internal enum KingdomFlags
        {
            None = 0b00000000,
            Kingdom_Outskirts = 0b00000001,
            Scholars_Nest = 0b00000010,
            Kings_Arsenal = 0b00000100,
            Red_Darkhouse = 0b00001000,
            Churchmouse_Streets = 0b00010000,
            Emerald_Lakeside = 0b00100000,
            The_Pale_Keep = 0b01000000,
            Moonlit_Pinnacle = 0b10000000,
            All_Base = 0b11111111,
            Crack_in_the_Geode = 0b100000000,
            Darkhouse_Depths = 0b1000000000,
            Atelier_Aurum = 0b10000000000,
            Subterra_Sanctum = 0b100000000000,
            Looping_Hallway = 0b1000000000000,
            Reflecting_Pool = 0b10000000000000,
            All_Extra = 0b11111100000000,
            All = 0b11111111111111
        }

        [Flags]
        internal enum ClassFlags
        {
            None = 0b00000000000000,
            Wizard = 0b00000000000001,
            Assassin = 0b00000000000010,
            Heavyblade = 0b00000000000100,
            Dancer = 0b00000000001000,
            Druid = 0b00000000010000,
            Spellsword = 0b00000000100000,
            Sniper = 0b00000001000000,
            Bruiser = 0b00000010000000,
            Defender = 0b00000100000000,
            Ancient = 0b00001000000000,
            Hammermaid = 0b00010000000000,
            Pyromancer = 0b00100000000000,
            Grenadier = 0b01000000000000,
            Shadow = 0b10000000000000,
            All = 0b11111111111111
        }

        [Flags]
        internal enum UpgradeFlags
        {
            None = 0,
            EmeraldGem = 0x00001,
            GarnetGem = 0x00010,
            RubyGem = 0x00100,
            SapphireGem = 0x01000,
            OpalGem = 0x10000,
        }

        internal enum LocationType
        {
            Other,
            Start,
            Battle,
            Boss,
            Chest,
            SpecialChest,
            Shop
        }

        public enum ItemType
        {
            All = 0x111,
            Progressive_Usefull = 0x011,
            Progressive = 0x001,
            None = 0x000
        }
    }
}
