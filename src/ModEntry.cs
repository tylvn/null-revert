using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;

namespace NullRevert;

/// <summary>
/// Entry point for Null Revert.
/// Directly patches the vanilla Null card in place; no new card ID is registered
/// and no framework dependency (BaseLib / RitsuLib) is required.
/// </summary>
[ModInitializer("Initialize")]
public static class ModEntry
{
    public const string ModId = "NullRevert";

    /// <summary>Vanilla card applies 1 Weak; this mod restores 2.</summary>
    public const decimal BaseWeak = 2m;

    /// <summary>Vanilla upgrade adds +1 Weak; 2 + 1 = 3.</summary>
    public const decimal UpgradedWeak = 3m;

    internal const string NullTypeName = "MegaCrit.Sts2.Core.Models.Cards.Null";

    private const int LayerCount = 5;

    /// <summary>Resolved reflectively so a renamed namespace does not break assembly loading.</summary>
    public static Type? NullCardType { get; private set; }

    public static void Initialize()
    {
        Harmony harmony = new Harmony(ModId);
        List<string> active = new List<string>();
        List<string> failed = new List<string>();

        Apply("ResolveNullType", () =>
        {
            NullCardType = FindNullCardType()
                ?? throw new TypeLoadException("Null (CardModel) was not found in sts2.dll");
        }, active, failed);

        // Layer 1: canonical base value of the vanilla card (drives every fresh instance,
        // clones, downgrades and all localized card descriptions via the {WeakPower} var).
        Apply("CanonicalVars", () =>
        {
            MethodInfo getter = RequirePropertyGetter(NullCardType!, "CanonicalVars");
            Patch(harmony, getter, nameof(NullCardPatches.CanonicalVarsPostfix), postfix: true);
        }, active, failed);

        // Layer 2: self-healing guard on CardModel.DynamicVars, scoped strictly to Null.
        Apply("DynamicVarsGuard", () =>
        {
            MethodInfo getter = RequirePropertyGetter(typeof(CardModel), "DynamicVars");
            Patch(harmony, getter, nameof(NullCardPatches.DynamicVarsPostfix), postfix: true);
        }, active, failed);

        // Layer 3: guarantee the upgraded value after Null.OnUpgrade runs.
        Apply("OnUpgradeGuard", () =>
        {
            MethodInfo onUpgrade = RequireMethod(NullCardType!, "OnUpgrade");
            Patch(harmony, onUpgrade, nameof(NullCardPatches.OnUpgradePostfix), postfix: true);
        }, active, failed);

        // Layer 4: guarantee the value after any UpgradeInternal path (e.g. transpilers).
        Apply("UpgradeInternalGuard", () =>
        {
            MethodInfo upgradeInternal = RequireMethod(typeof(CardModel), "UpgradeInternal");
            Patch(harmony, upgradeInternal, nameof(NullCardPatches.UpgradeInternalPostfix), postfix: true);
        }, active, failed);

        // Layer 5: guarantee the exact amount at the moment the card is played.
        Apply("OnPlayGuard", () =>
        {
            MethodInfo onPlay = RequireMethod(NullCardType!, "OnPlay");
            Patch(harmony, onPlay, nameof(NullCardPatches.OnPlayPrefix), prefix: true);
        }, active, failed);

        if (failed.Count == 0)
        {
            Log.Info($"[NullRevert] Active: {active.Count}/{LayerCount} guard layers " +
                     $"({string.Join(", ", active)}). Null Weak = {BaseWeak} / {UpgradedWeak}+.", 2);
        }
        else
        {
            Log.Error($"[NullRevert] Partially active: {active.Count}/{LayerCount} layers " +
                      $"({string.Join(", ", active)}); failed: {string.Join(", ", failed)}.", 2);
        }
    }

    internal static bool IsNullCard(CardModel card)
    {
        Type? nullType = NullCardType;
        return nullType != null ? card.GetType() == nullType : card.GetType().Name == "Null";
    }

    private static void Apply(string name, Action install, List<string> active, List<string> failed)
    {
        try
        {
            install();
            active.Add(name);
        }
        catch (Exception ex)
        {
            failed.Add(name);
            Log.Error($"[NullRevert] Could not install guard layer '{name}': " +
                      $"{ex.GetType().Name}: {ex.Message}", 2);
        }
    }

    private static void Patch(Harmony harmony, MethodInfo target, string patchMethodName, bool prefix = false, bool postfix = false)
    {
        MethodInfo patch = typeof(NullCardPatches).GetMethod(
            patchMethodName, BindingFlags.Public | BindingFlags.Static)
            ?? throw new MissingMethodException($"NullCardPatches.{patchMethodName} was not found");

        harmony.Patch(
            target,
            prefix ? new HarmonyMethod(patch) : null,
            postfix ? new HarmonyMethod(patch) : null);
    }

    private static MethodInfo RequirePropertyGetter(Type type, string propertyName)
    {
        return type.GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetGetMethod(true)
            ?? throw new MissingMethodException($"{type.Name}.{propertyName} getter was not found");
    }

    private static MethodInfo RequireMethod(Type type, string methodName)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        return type.GetMethod(methodName, flags, binder: null, types: Type.EmptyTypes, modifiers: null)
               ?? type.GetMethod(methodName, flags)
            ?? throw new MissingMethodException($"{type.Name}.{methodName} was not found");
    }

    private static Type? FindNullCardType()
    {
        Assembly assembly = typeof(CardModel).Assembly;
        Type? direct = assembly.GetType(NullTypeName, throwOnError: false);
        if (direct != null && typeof(CardModel).IsAssignableFrom(direct))
        {
            return direct;
        }

        try
        {
            foreach (Type candidate in assembly.GetTypes())
            {
                if (candidate.Name == "Null" && typeof(CardModel).IsAssignableFrom(candidate))
                {
                    return candidate;
                }
            }
        }
        catch (ReflectionTypeLoadException ex)
        {
            foreach (Type? candidate in ex.Types)
            {
                if (candidate != null && candidate.Name == "Null" && typeof(CardModel).IsAssignableFrom(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }
}
