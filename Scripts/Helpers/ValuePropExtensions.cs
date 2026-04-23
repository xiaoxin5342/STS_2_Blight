using MegaCrit.Sts2.Core.ValueProps;

namespace MegaCrit.Sts2.Core.ValueProps
{
    public static class ValuePropExtensions
    {
        public static bool IsPoweredAttack(this ValueProp props)
        {
            if (props.HasFlag(ValueProp.Move))
            {
                return !props.HasFlag(ValueProp.Unpowered);
            }
            return false;
        }
    }
}
