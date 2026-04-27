using System.Reflection;
using BlightMod.Localization;
using BlightMod.Enchantments;
using BlightMod.Relics;
using BlightMod.Rewards;
using BlightMod.Rewards.ForgeOptions;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using BlightMod.Neow.Patches;
using MegaCrit.Sts2.Core.Runs;
using NeowEvent = MegaCrit.Sts2.Core.Models.Events.Neow;

namespace BlightMod.Neow;

internal static class BlightNeowEffects
{
    private static readonly MethodInfo? UpdateRunHistoryMethod = AccessTools.Method(typeof(AncientEventModel), "UpdateRunHistory");
    private static readonly MethodInfo? SetEventFinishedMethod = AccessTools.Method(typeof(EventModel), "SetEventFinished");

    private static RelicModel CreatePreviewRelic<T>(NeowEvent neow) where T : RelicModel
    {
        RelicModel relic = ModelDb.Relic<T>().ToMutable();
        relic.Owner = neow.Owner;
        return relic;
    }

    public static BlightNeowResolvedOption CreateRareRelicForBlood(NeowEvent neow)
    {
        BlightArmorRelic relic = (BlightArmorRelic)ModelDb.Relic<BlightArmorRelic>().ToMutable();
        relic.Owner = neow.Owner;
        relic.PlatingAmount = 3;

        return new BlightNeowResolvedOption
        {
            PreviewRelic = relic,
            HoverTips = relic.HoverTipsExcludingRelic,
            ExecuteAsync = async () =>
            {
                if (!ShouldExecuteLocally(neow, "rare_relic_blood"))
                {
                    return;
                }

                decimal maxHpLoss = CalculatePercentRoundUp(neow.Owner!.Creature.MaxHp, 0.10m);
                await CreatureCmd.LoseMaxHp(new BlockingPlayerChoiceContext(), neow.Owner.Creature, maxHpLoss, isFromCard: false);
                await RelicCmd.Obtain(relic, neow.Owner);
                Finish(neow, "rare_relic_blood");
            }
        };
    }

    public static BlightNeowResolvedOption CreateRareForgeReward(NeowEvent neow)
    {
        RelicModel relic = CreatePreviewRelic<PreciseScissors>(neow);

        return new BlightNeowResolvedOption
        {
            PreviewRelic = relic,
            HoverTips = relic.HoverTipsExcludingRelic,
            ExecuteAsync = async () =>
            {
                if (!ShouldExecuteLocally(neow, "rare_forge_reward"))
                {
                    return;
                }

                bool success = await ExecuteForgeRewardSelectionAsync(neow, BlightEnchantmentRarity.Uncommon);
                if (success)
                {
                    Finish(neow, "rare_forge_reward");
                }
            }
        };
    }

    public static BlightNeowResolvedOption CreateForgeBody(NeowEvent neow)
    {
        RelicModel relic = CreatePreviewRelic<GoldenPearl>(neow);

        return new BlightNeowResolvedOption
        {
            PreviewRelic = relic,
            HoverTips = relic.HoverTipsExcludingRelic,
            ExecuteAsync = async () =>
            {
                if (!ShouldExecuteLocally(neow, "forge_body"))
                {
                    return;
                }

                decimal gain = CalculatePercentRoundUp(neow.Owner!.Creature.MaxHp, 0.10m);
                await CreatureCmd.GainMaxHp(neow.Owner.Creature, gain);
                Finish(neow, "forge_body");
            }
        };
    }

    public static BlightNeowResolvedOption CreateNeowsLament(NeowEvent neow)
    {
        BlightNeowsLamentRelic relic = (BlightNeowsLamentRelic)ModelDb.Relic<BlightNeowsLamentRelic>().ToMutable();
        relic.Owner = neow.Owner;
        relic.CombatsLeft = 3;

        return new BlightNeowResolvedOption
        {
            PreviewRelic = relic,
            HoverTips = relic.HoverTipsExcludingRelic,
            ExecuteAsync = async () =>
            {
                if (!ShouldExecuteLocally(neow, "neows_lament"))
                {
                    return;
                }

                await RelicCmd.Obtain(relic, neow.Owner!);
                Finish(neow, "neows_lament");
            }
        };
    }

    public static BlightNeowResolvedOption CreateSwapStarterForRareRelic(NeowEvent neow)
    {
        return new BlightNeowResolvedOption
        {
            PreviewRelic = null,
            HoverTips = Array.Empty<IHoverTip>(),
            ExecuteAsync = async () =>
            {
                if (!ShouldExecuteLocally(neow, "swap_starter_for_rare_relic"))
                {
                    return;
                }

                if (neow.Owner == null)
                {
                    return;
                }

                RelicModel rareRelic = RelicFactory.PullNextRelicFromFront(neow.Owner, RelicRarity.Rare).ToMutable();
                rareRelic.Owner = neow.Owner;

                RelicModel? starterRelic = neow.Owner.Relics.FirstOrDefault(relic => relic != null && relic.Rarity == RelicRarity.Starter);
                if (starterRelic != null)
                {
                    await RelicCmd.Replace(starterRelic, rareRelic);
                }
                else
                {
                    await RelicCmd.Obtain(rareRelic, neow.Owner);
                }

                Finish(neow, "swap_starter_for_rare_relic");
            }
        };
    }

    public static BlightNeowResolvedOption CreatePhialHolster(NeowEvent neow)
    {
        return CreateGrantRelicOption<PhialHolster>(neow, "phial_holster");
    }

    public static BlightNeowResolvedOption CreatePomanderUpgrade(NeowEvent neow)
    {
        return CreateGrantRelicOption<Pomander>(neow, "pomander_upgrade");
    }

    public static BlightNeowResolvedOption CreateMassiveScroll(NeowEvent neow)
    {
        return CreateGrantRelicOption<MassiveScroll>(neow, "massive_scroll");
    }

    public static BlightNeowResolvedOption CreateHeftyTablet(NeowEvent neow)
    {
        return CreateGrantRelicOption<HeftyTablet>(neow, "hefty_tablet");
    }

    public static BlightNeowResolvedOption CreateBoomingConch(NeowEvent neow)
    {
        return CreateGrantRelicOption<BoomingConch>(neow, "booming_conch");
    }

    public static BlightNeowResolvedOption CreateGoldenRot(NeowEvent neow)
    {
        RelicModel relic = CreatePreviewRelic<GoldenPearl>(neow);

        return new BlightNeowResolvedOption
        {
            PreviewRelic = relic,
            HoverTips = relic.HoverTipsExcludingRelic,
            ExecuteAsync = async () =>
            {
                if (!ShouldExecuteLocally(neow, "golden_rot"))
                {
                    return;
                }

                await PlayerCmd.GainGold(250m, neow.Owner!);
                await CardPileCmd.AddCurseToDeck<AscendersBane>(neow.Owner);
                Finish(neow, "golden_rot");
            }
        };
    }

    public static BlightNeowResolvedOption CreateTwistedGrowth(NeowEvent neow)
    {
        RelicModel relic = CreatePreviewRelic<BlightNeowTwistedGrowthRelic>(neow);

        return new BlightNeowResolvedOption
        {
            PreviewRelic = relic,
            HoverTips = relic.HoverTipsExcludingRelic,
            ExecuteAsync = async () =>
            {
                if (!ShouldExecuteLocally(neow, "twisted_growth"))
                {
                    return;
                }

                await RelicCmd.Obtain(relic, neow.Owner!);

                Finish(neow, "twisted_growth");
            }
        };
    }

    public static BlightNeowResolvedOption CreatePurgeForVitality(NeowEvent neow)
    {
        RelicModel relic = CreatePreviewRelic<BlightNeowPurgeVitalityRelic>(neow);

        return new BlightNeowResolvedOption
        {
            PreviewRelic = relic,
            HoverTips = relic.HoverTipsExcludingRelic,
            ExecuteAsync = async () =>
            {
                if (!ShouldExecuteLocally(neow, "purge_vitality"))
                {
                    return;
                }

                await RelicCmd.Obtain(relic, neow.Owner!);

                Finish(neow, "purge_vitality");
            }
        };
    }

    public static BlightNeowResolvedOption CreateCursedRelicCache(NeowEvent neow)
    {
        return new BlightNeowResolvedOption
        {
            PreviewRelic = null,
            HoverTips = Array.Empty<IHoverTip>(),
            ExecuteAsync = async () =>
            {
                if (!ShouldExecuteLocally(neow, "cursed_relic_cache"))
                {
                    return;
                }

                RelicModel relic = RelicFactory.PullNextRelicFromFront(neow.Owner!, RelicRarity.Common).ToMutable();
                relic.Owner = neow.Owner;
                await RelicCmd.Obtain(relic, neow.Owner!);

                CardModel? targetCard = PickRandomCurseEnchantableDeckCard(neow.Owner, neow.Owner.RunState.Rng.Niche, BlightEnchantmentRarity.Rare);
                if (targetCard != null)
                {
                    ApplyRandomRareCurseWithEternal(targetCard, neow.Owner.RunState.Rng.Niche);
                }

                Finish(neow, "cursed_relic_cache");
            }
        };
    }

    public static bool IsRelicAllowed<T>(NeowEvent neow) where T : RelicModel
    {
        return neow.Owner?.RunState != null && ModelDb.Relic<T>().IsAllowed(neow.Owner.RunState);
    }

    private static BlightNeowResolvedOption CreateGrantRelicOption<T>(NeowEvent neow, string optionId) where T : RelicModel
    {
        RelicModel relic = CreatePreviewRelic<T>(neow);

        return new BlightNeowResolvedOption
        {
            PreviewRelic = relic,
            HoverTips = relic.HoverTipsExcludingRelic,
            ExecuteAsync = async () =>
            {
                if (!ShouldExecuteLocally(neow, optionId))
                {
                    return;
                }

                await RelicCmd.Obtain(relic, neow.Owner!);
                Finish(neow, optionId);
            }
        };
    }

    private static bool ShouldExecuteLocally(NeowEvent neow, string optionId)
    {
        if (neow.Owner?.RunState == null)
        {
            return false;
        }

        if (RunManager.Instance?.NetService == null || RunManager.Instance.NetService.Type == NetGameType.Singleplayer)
        {
            return true;
        }

        bool isAuthoritativePlayer = RunManager.Instance.NetService.NetId == neow.Owner.NetId;
        if (!isAuthoritativePlayer)
        {
            Finish(neow, optionId, broadcastState: false);
        }

        return isAuthoritativePlayer;
    }

    private static decimal CalculatePercentRoundUp(decimal value, decimal ratio)
    {
        return Math.Max(1m, Math.Ceiling(value * ratio));
    }

    private static async Task<bool> ExecuteForgeRewardSelectionAsync(NeowEvent neow, BlightEnchantmentRarity rarity)
    {
        if (neow.Owner?.RunState == null)
        {
            return false;
        }

        Rng rng = neow.Owner.RunState.Rng.Niche;
        List<IForgeOption> optionDefs = ForgeOptionPool.RollOptions(rarity, neow.Owner, rng, 3);
        if (optionDefs.Count == 0)
        {
            return false;
        }

        List<CardModel> options = BuildForgeChoiceCards(neow, optionDefs);
        try
        {
            CardModel? selected = await ForgeLocalSelection.ChooseOneFromCards(options, canSkip: false);
            if (selected == null || !ForgeChoiceRegistry.TryGet(selected, out IForgeOption? pickedOption))
            {
                return false;
            }

            return await pickedOption.ExecuteAsync(neow.Owner, rng);
        }
        finally
        {
            foreach (CardModel card in options)
            {
                ForgeChoiceRegistry.Unregister(card);
                card.RemoveFromState();
            }

            ForgeChoiceRegistry.Clear();
        }
    }

    private static List<CardModel> BuildForgeChoiceCards(NeowEvent neow, IReadOnlyList<IForgeOption> optionDefs)
    {
        var runState = neow.Owner?.RunState ?? throw new InvalidOperationException("Neow forge reward requires an active RunState.");
        List<CardModel> deckTemplates = neow.Owner.Deck.Cards.Where(c => !c.HasBeenRemovedFromState).ToList();
        if (deckTemplates.Count == 0)
        {
            throw new InvalidOperationException("Neow forge reward requires at least one deck card to template choice cards.");
        }

        List<CardModel> result = new(optionDefs.Count);
        for (int i = 0; i < optionDefs.Count; i++)
        {
            CardModel template = deckTemplates[i % deckTemplates.Count];
            CardModel canonical = ModelDb.GetById<CardModel>(template.Id);
            CardModel choiceCard = runState.CreateCard(canonical, neow.Owner);
            choiceCard.ClearEnchantmentInternal();
            ForgeChoiceRegistry.Register(choiceCard, optionDefs[i]);
            result.Add(choiceCard);
        }

        return result;
    }

    private static CardModel? PickRandomCurseEnchantableDeckCard(MegaCrit.Sts2.Core.Entities.Players.Player player, Rng rng, BlightEnchantmentRarity rarity)
    {
        List<CardModel> deckCards = player.Deck.Cards
            .Where(card => card != null && card.IsRemovable && CanReceiveCurseEnchant(card, rng, rarity))
            .ToList();

        if (deckCards.Count == 0)
        {
            return null;
        }

        return deckCards[rng.NextInt(deckCards.Count)];
    }

    private static bool CanReceiveCurseEnchant(CardModel card, Rng rng, BlightEnchantmentRarity rarity)
    {
        IReadOnlyList<BlightEnchantmentEntry> existing = BlightEnchantmentManager.GetEntries(card);
        Rng previewRng = new(rng.Seed, rng.Counter);
        return BlightEnchantmentPool.TryCreateCurseFromRarity(card, rarity, existing, previewRng, out EnchantmentModel? curse)
            && curse != null;
    }

    private static void ApplyRandomCurseEnchantment(CardModel card, Rng rng, BlightEnchantmentRarity rarity, string source)
    {
        IReadOnlyList<BlightEnchantmentEntry> existing = BlightEnchantmentManager.GetEntries(card);
        if (BlightEnchantmentPool.TryCreateCurseFromRarity(card, rarity, existing, rng, out EnchantmentModel? curse)
            && curse != null)
        {
            int amount = Math.Max(1, decimal.ToInt32(decimal.Round(curse.Amount)));
            BlightEnchantmentManager.TryApply(card, curse, amount, rarity, isNegative: true, source: source);
        }
    }

    private static void ApplyRandomRareCurseWithEternal(CardModel card, Rng rng)
    {
        ApplyRandomCurseEnchantment(card, rng, BlightEnchantmentRarity.Rare, "BlightNeow.CursedRelicCache");

        CardCmd.ApplyKeyword(card, CardKeyword.Eternal);
    }

    private static void Finish(NeowEvent neow, string optionId, bool broadcastState = true)
    {
        try
        {
            if (broadcastState)
            {
                BlightNeowStateSync.TryBroadcastPlayerState(neow.Owner);
            }

            UpdateRunHistoryMethod?.Invoke(neow, null);
            SetEventFinishedMethod?.Invoke(neow, new object[] { BlightNeowLocalization.GetDoneDescription(optionId) });
        }
        catch (Exception ex)
        {
            Log.Error($"[Blight][Neow] Failed to finish option '{optionId}': {ex}");

            try
            {
                SetEventFinishedMethod?.Invoke(neow, new object[] { new LocString("relics", "BLIGHT_NEOW.shared.error.description") });
            }
            catch (Exception nestedEx)
            {
                Log.Error($"[Blight][Neow] Failed to apply fallback completion text: {nestedEx}");
            }
        }
    }
}