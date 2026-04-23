using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Enchantments
{
    public interface IBlightEnchantment
    {
        bool CanApplyTo(CardModel card);
    }
}
