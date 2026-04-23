using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlightMod.AI.Bestiary;

internal static class BlightBestiaryCompat
{
    private static readonly FieldInfo? MoveStateMachineField = AccessTools.Field(typeof(MonsterModel), "_moveStateMachine");

    public static MonsterMoveStateMachine GetOriginalMoveStateMachine(MonsterModel monster)
    {
        return (MonsterMoveStateMachine)(MoveStateMachineField?.GetValue(monster)
            ?? throw new MissingFieldException(typeof(MonsterModel).FullName, "_moveStateMachine"));
    }

    public static int GetRequiredIntProperty(object target, params string[] propertyNames)
    {
        if (TryGetIntProperty(target, out int value, propertyNames))
        {
            return value;
        }

        throw new MissingMemberException(target.GetType().FullName, string.Join("/", propertyNames));
    }

    public static bool TryGetIntProperty(object target, out int value, params string[] propertyNames)
    {
        for (int index = 0; index < propertyNames.Length; index++)
        {
            object? rawValue = AccessTools.Property(target.GetType(), propertyNames[index])?.GetValue(target);
            if (rawValue is int intValue)
            {
                value = intValue;
                return true;
            }
        }

        value = default;
        return false;
    }

    public static bool GetRequiredBoolProperty(object target, params string[] propertyNames)
    {
        if (TryGetBoolProperty(target, out bool value, propertyNames))
        {
            return value;
        }

        throw new MissingMemberException(target.GetType().FullName, string.Join("/", propertyNames));
    }

    public static bool TryGetBoolProperty(object target, out bool value, params string[] propertyNames)
    {
        for (int index = 0; index < propertyNames.Length; index++)
        {
            object? rawValue = AccessTools.Property(target.GetType(), propertyNames[index])?.GetValue(target);
            if (rawValue is bool boolValue)
            {
                value = boolValue;
                return true;
            }
        }

        value = default;
        return false;
    }

    public static int GetRequiredIntField(object target, params string[] fieldNames)
    {
        for (int index = 0; index < fieldNames.Length; index++)
        {
            object? rawValue = AccessTools.Field(target.GetType(), fieldNames[index])?.GetValue(target);
            if (rawValue is int intValue)
            {
                return intValue;
            }
        }

        throw new MissingFieldException(target.GetType().FullName, string.Join("/", fieldNames));
    }

    public static string ResolveRequiredMethodName(Type targetType, params string[] methodNames)
    {
        for (int index = 0; index < methodNames.Length; index++)
        {
            if (AccessTools.Method(targetType, methodNames[index]) != null)
            {
                return methodNames[index];
            }
        }

        throw new MissingMethodException(targetType.FullName, string.Join("/", methodNames));
    }

    public static Task InvokeRequiredTaskMethod(object target, IReadOnlyList<MegaCrit.Sts2.Core.Entities.Creatures.Creature> creatures, params string[] methodNames)
    {
        Type targetType = target.GetType();
        for (int index = 0; index < methodNames.Length; index++)
        {
            if (AccessTools.Method(targetType, methodNames[index])?.Invoke(target, new object[] { creatures }) is Task task)
            {
                return task;
            }
        }

        throw new MissingMethodException(targetType.FullName, string.Join("/", methodNames));
    }

    public static void InvokeRequiredNoArgMethod(object target, params string[] methodNames)
    {
        Type targetType = target.GetType();
        for (int index = 0; index < methodNames.Length; index++)
        {
            MethodInfo? method = AccessTools.Method(targetType, methodNames[index]);
            if (method != null)
            {
                method.Invoke(target, null);
                return;
            }
        }

        throw new MissingMethodException(targetType.FullName, string.Join("/", methodNames));
    }

    public static void SetRequiredProperty(object target, object? value, params string[] propertyNames)
    {
        for (int index = 0; index < propertyNames.Length; index++)
        {
            PropertyInfo? property = AccessTools.Property(target.GetType(), propertyNames[index]);
            if (property != null)
            {
                property.SetValue(target, value);
                return;
            }
        }

        throw new MissingMemberException(target.GetType().FullName, string.Join("/", propertyNames));
    }
}
