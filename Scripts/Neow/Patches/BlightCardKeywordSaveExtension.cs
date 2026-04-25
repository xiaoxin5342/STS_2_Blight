using System;
using System.Collections.Generic;
using System.Linq;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BlightMod.Neow.Patches;

internal sealed class BlightCardKeywordSaveExtension : IBlightSaveLoadExtension
{
    private const string KeywordPropertyName = nameof(BlightKeywordCardState.KeywordData);

    public int Priority => -90;

    public void OnCardSerializing(CardModel card, SerializableCard save)
    {
        if (card == null || save == null)
        {
            return;
        }

        List<CardKeyword> extraKeywords = GetNonCanonicalKeywords(card);
        if (extraKeywords.Count == 0)
        {
            RemoveSavedString(save.Props, KeywordPropertyName);
            return;
        }

        save.Props ??= new SavedProperties();
        save.Props.strings ??= new List<SavedProperties.SavedProperty<string>>();
        RemoveSavedString(save.Props, KeywordPropertyName);

        string payload = string.Join(",", extraKeywords.Select(keyword => keyword.ToString()));
        save.Props.strings.Add(new SavedProperties.SavedProperty<string>(KeywordPropertyName, payload));
    }

public void OnCardDeserialized(SerializableCard save, CardModel card)
{
    if (save == null || card == null)
    {
        return;
    }

    if (!TryGetSavedString(save.Props, KeywordPropertyName, out string payload) || string.IsNullOrWhiteSpace(payload))
    {
        return;
    }

    foreach (string token in payload.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        if (!Enum.TryParse(token, out CardKeyword keyword))
        {
            continue;
        }

        if (!card.Keywords.Contains(keyword))
        {
            card.AddKeyword(keyword);
        }
    }

    RemoveSavedString(save.Props, KeywordPropertyName);
}
    // public void OnCardDeserialized(SerializableCard save, CardModel card)
    // {
    //     if (save == null || card == null)
    //     {
    //         return;
    //     }

    //     if (!TryGetSavedString(save.Props, KeywordPropertyName, out string payload) || string.IsNullOrWhiteSpace(payload))
    //     {
    //         return;
    //     }

    //     HashSet<CardKeyword> targetKeywords = new(GetCanonicalKeywords(card));
    //     foreach (string token in payload.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    //     {
    //         if (Enum.TryParse(token, out CardKeyword keyword))
    //         {
    //             targetKeywords.Add(keyword);
    //         }
    //     }

    //     foreach (CardKeyword existingKeyword in card.Keywords.ToList())
    //     {
    //         if (!targetKeywords.Contains(existingKeyword))
    //         {
    //             card.RemoveKeyword(existingKeyword);
    //         }
    //     }

    //     foreach (CardKeyword keyword in targetKeywords)
    //     {
    //         if (!card.Keywords.Contains(keyword))
    //         {
    //             card.AddKeyword(keyword);
    //         }
    //     }

    //     RemoveSavedString(save.Props, KeywordPropertyName);
    // }

    private static List<CardKeyword> GetNonCanonicalKeywords(CardModel card)
    {
        HashSet<CardKeyword> canonicalKeywords = new(GetCanonicalKeywords(card));
        return card.Keywords.Where(keyword => !canonicalKeywords.Contains(keyword)).ToList();
    }

    private static IEnumerable<CardKeyword> GetCanonicalKeywords(CardModel card)
    {
        CardModel canonical = ModelDb.GetById<CardModel>(card.Id);
        return canonical.CanonicalKeywords ?? Array.Empty<CardKeyword>();
    }

    private static bool TryGetSavedString(SavedProperties? props, string key, out string value)
    {
        value = string.Empty;
        if (props?.strings == null)
        {
            return false;
        }

        foreach (SavedProperties.SavedProperty<string> item in props.strings)
        {
            if (!string.Equals(item.name, key, StringComparison.Ordinal))
            {
                continue;
            }

            value = item.value ?? string.Empty;
            return true;
        }

        return false;
    }

    private static void RemoveSavedString(SavedProperties? props, string key)
    {
        if (props?.strings == null)
        {
            return;
        }

        props.strings.RemoveAll(item => string.Equals(item.name, key, StringComparison.Ordinal));
    }

    private sealed class BlightKeywordCardState : AbstractModel
    {
        public override bool ShouldReceiveCombatHooks => false;

        [SavedProperty]
        public string KeywordData { get; set; } = string.Empty;
    }
}