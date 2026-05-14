using System;
using System.Collections.Generic;
using System.Reflection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Compat;

internal static class BetaCompat
{
    private static readonly Type? MapLocationType = typeof(RunManager).Assembly.GetType("MegaCrit.Sts2.Core.Runs.MapLocation");
    private static readonly MethodInfo? TalkPlayMethod = ResolveTalkPlayMethod();
    private static readonly MethodInfo? GetCurrentBodyMethod = typeof(NCreatureVisuals).GetMethod("GetCurrentBody", BindingFlags.Instance | BindingFlags.Public);
    private static readonly object? TalkDurationCustom = ResolveTalkDurationCustom();

    public static bool SupportsMapLocation => MapLocationType != null;

    public static object ReadLocation(object reader)
    {
        Type locationType = MapLocationType ?? typeof(RunLocation);
        MethodInfo method = reader.GetType().GetMethod("Read", Type.EmptyTypes)!.MakeGenericMethod(locationType);
        return method.Invoke(reader, null)!;
    }

    public static void WriteLocation(object writer, object location)
    {
        MethodInfo method = writer.GetType().GetMethod("Write", new[] { location.GetType() })
            ?? throw new MissingMethodException(writer.GetType().FullName, $"Write({location.GetType().Name})");
        method.Invoke(writer, new[] { location });
    }

    public static object GetBufferCurrentLocation(object buffer)
    {
        PropertyInfo? property = buffer.GetType().GetProperty("CurrentLocation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (property != null)
        {
            return property.GetValue(buffer)!;
        }

        RunState? state = RunManager.Instance?.DebugOnlyGetState();
        if (state?.CurrentMapCoord == null)
        {
            throw new InvalidOperationException("Unable to resolve current map location.");
        }

        if (MapLocationType != null)
        {
            return Activator.CreateInstance(MapLocationType, (MapCoord?)state.CurrentMapCoord.Value, state.CurrentActIndex)!;
        }

        return CreateRunLocation(state.CurrentActIndex, state.CurrentMapCoord.Value);
    }

    public static void PlayTalk(LocString line, Creature speaker)
    {
        if (TalkPlayMethod == null)
        {
            throw new MissingMethodException(typeof(TalkCmd).FullName, nameof(TalkCmd.Play));
        }

        ParameterInfo[] parameters = TalkPlayMethod.GetParameters();
        object?[] args = new object?[parameters.Length];
        args[0] = line;
        args[1] = speaker;

        if (parameters.Length >= 3)
        {
            args[2] = VfxColor.White;
        }

        if (parameters.Length >= 4)
        {
            args[3] = TalkDurationCustom;
        }

        TalkPlayMethod.Invoke(null, args);
    }

    public static Godot.Node GetCurrentVisualBody(NCreatureVisuals visuals)
    {
        if (GetCurrentBodyMethod != null)
        {
            return (Godot.Node)GetCurrentBodyMethod.Invoke(visuals, null)!;
        }

        PropertyInfo? bodyProperty = typeof(NCreatureVisuals).GetProperty("Body", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (bodyProperty?.GetValue(visuals) is Godot.Node node)
        {
            return node;
        }

        throw new MissingMemberException(typeof(NCreatureVisuals).FullName, "GetCurrentBody/Body");
    }

    private static MethodInfo? ResolveTalkPlayMethod()
    {
        foreach (MethodInfo method in typeof(TalkCmd).GetMethods(BindingFlags.Static | BindingFlags.Public))
        {
            if (method.Name != nameof(TalkCmd.Play))
            {
                continue;
            }

            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length >= 2 && parameters[0].ParameterType == typeof(LocString) && parameters[1].ParameterType == typeof(Creature))
            {
                return method;
            }
        }

        return null;
    }

    public static Task EnterMapPointInternalCompat(RunManager runManager, int actFloor, MapPointType pointType, MapCoord? coord, object? preFinishedRoom, bool saveGame)
    {
        MethodInfo? methodWithCoord = typeof(RunManager).GetMethod(
            "EnterMapPointInternal",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null,
            [typeof(int), typeof(MapPointType), typeof(MapCoord?), preFinishedRoom?.GetType() ?? typeof(object), typeof(bool)],
            null);

        if (methodWithCoord != null)
        {
            return (Task)methodWithCoord.Invoke(runManager, [actFloor, pointType, coord, preFinishedRoom, saveGame])!;
        }

        foreach (MethodInfo method in typeof(RunManager).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (method.Name != "EnterMapPointInternal")
            {
                continue;
            }

            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length == 5 && parameters[2].ParameterType == typeof(MapCoord?))
            {
                return (Task)method.Invoke(runManager, [actFloor, pointType, coord, preFinishedRoom, saveGame])!;
            }

            if (parameters.Length == 4)
            {
                return (Task)method.Invoke(runManager, [actFloor, pointType, preFinishedRoom, saveGame])!;
            }
        }

        throw new MissingMethodException(typeof(RunManager).FullName, "EnterMapPointInternal");
    }

    public static Task<T?> ApplyPower<T>(Creature target, decimal amount, Creature? applier, CardModel? cardSource, bool silent = false) where T : PowerModel
    {
        #if STS2_BETA105
        return PowerCmd.Apply<T>(new BlockingPlayerChoiceContext(), target, amount, applier, cardSource, silent);
        #else
        return PowerCmd.Apply<T>(target, amount, applier, cardSource, silent);
        #endif
    }

    public static Task<IReadOnlyList<T>> ApplyPower<T>(IEnumerable<Creature> targets, decimal amount, Creature? applier, CardModel? cardSource, bool silent = false) where T : PowerModel
    {
        #if STS2_BETA105
        return PowerCmd.Apply<T>(new BlockingPlayerChoiceContext(), targets, amount, applier, cardSource, silent);
        #else
        return PowerCmd.Apply<T>(targets, amount, applier, cardSource, silent);
        #endif
    }

    public static Task<int> ModifyPowerAmount(PowerModel power, decimal offset, Creature? applier, CardModel? cardSource, bool silent = false)
    {
        #if STS2_BETA105
        return PowerCmd.ModifyAmount(new BlockingPlayerChoiceContext(), power, offset, applier, cardSource, silent);
        #else
        return PowerCmd.ModifyAmount(power, offset, applier, cardSource, silent);
        #endif
    }

    public static Task<CardPileAddResult> AddGeneratedCardToCombatCompat(CardModel card, PileType newPileType, bool addedByPlayer, CardPilePosition position = CardPilePosition.Bottom)
    {
        #if STS2_BETA105
        Player? creator = addedByPlayer ? card.Owner : null;
        return CardPileCmd.AddGeneratedCardToCombat(card, newPileType, creator, position);
        #else
        return CardPileCmd.AddGeneratedCardToCombat(card, newPileType, addedByPlayer, position);
        #endif
    }

    public static Task AddToCombatAndPreviewCompat<T>(IEnumerable<Creature> targets, PileType pileType, int count, bool addedByPlayer, CardPilePosition position = CardPilePosition.Bottom) where T : CardModel
    {
        #if STS2_BETA105
        Player? creator = null;
        return CardPileCmd.AddToCombatAndPreview<T>(targets, pileType, count, creator, position);
        #else
        return CardPileCmd.AddToCombatAndPreview<T>(targets, pileType, count, addedByPlayer, position);
        #endif
    }

    public static Task AddToCombatAndPreviewCompat<T>(Creature target, PileType pileType, int count, bool addedByPlayer, CardPilePosition position = CardPilePosition.Bottom) where T : CardModel
    {
        #if STS2_BETA105
        Player? creator = null;
        return CardPileCmd.AddToCombatAndPreview<T>(target, pileType, count, creator, position);
        #else
        return CardPileCmd.AddToCombatAndPreview<T>(target, pileType, count, addedByPlayer, position);
        #endif
    }

    private static object CreateRunLocation(int actIndex, MapCoord coord)
    {
        ConstructorInfo? threeArgCtor = typeof(RunLocation).GetConstructor([typeof(int), typeof(MapCoord?), typeof(int?)]);
        if (threeArgCtor != null)
        {
            return threeArgCtor.Invoke([actIndex, (MapCoord?)coord, null]);
        }

        ConstructorInfo? twoArgCtor = typeof(RunLocation).GetConstructor([typeof(int), typeof(MapCoord)]);
        if (twoArgCtor != null)
        {
            return twoArgCtor.Invoke([actIndex, coord]);
        }

        throw new MissingMethodException(typeof(RunLocation).FullName, ".ctor");
    }

    private static object? ResolveTalkDurationCustom()
    {
        ParameterInfo[]? parameters = TalkPlayMethod?.GetParameters();
        if (parameters == null || parameters.Length < 4)
        {
            return null;
        }

        Type durationType = parameters[3].ParameterType;
        if (!durationType.IsEnum)
        {
            return null;
        }

        if (Enum.IsDefined(durationType, "Custom"))
        {
            return Enum.Parse(durationType, "Custom");
        }

        Array values = Enum.GetValues(durationType);
        return values.Length > 0 ? values.GetValue(0) : null;
    }
}
