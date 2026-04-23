using System;

namespace BlightMod.Enchantments
{
    [Flags]
    public enum BlightEnchantmentPoolType
    {
        None = 0,
        CardReward = 1 << 0,
        Forge = 1 << 1,
        Curse = 1 << 2,
        Shared = CardReward | Forge,
    }
}