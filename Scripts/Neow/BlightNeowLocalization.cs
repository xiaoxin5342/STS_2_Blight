using BlightMod.Localization;
using MegaCrit.Sts2.Core.Localization;

namespace BlightMod.Neow;

internal static class BlightNeowLocalization
{
    private const string TableName = "relics";
    private const string ErrorTitleKey = "BLIGHT_NEOW.shared.error.title";
    private const string ErrorDescriptionKey = "BLIGHT_NEOW.shared.error.description";

    public static LocString GetOptionTitle(string optionId)
    {
        return GetLocString($"BLIGHT_NEOW.option.{optionId}.title", ErrorTitleKey);
    }

    public static LocString GetOptionDescription(string optionId)
    {
        return GetLocString($"BLIGHT_NEOW.option.{optionId}.description", ErrorDescriptionKey);
    }

    public static LocString GetDoneDescription(string optionId)
    {
        return GetLocString($"BLIGHT_NEOW.done.{optionId}.description", ErrorDescriptionKey);
    }

    public static string GetSafeText(string key)
    {
        return BlightLocalization.GetText(key);
    }

    private static LocString GetLocString(string preferredKey, string fallbackKey)
    {
        if (LocString.Exists(TableName, preferredKey))
        {
            return new LocString(TableName, preferredKey);
        }

        if (LocString.Exists(TableName, fallbackKey))
        {
            return new LocString(TableName, fallbackKey);
        }

        return new LocString(TableName, preferredKey);
    }
}