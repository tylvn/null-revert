using System.Collections.Generic;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace NullRevert;

/// <summary>
/// Harmony patches that change the vanilla Null card's WeakPower dynamic variable
/// from 1 (2 upgraded) to 2 (3 upgraded) without replacing or duplicating the card.
/// </summary>
internal static class NullCardPatches
{
    private const string WeakVarName = "WeakPower";
    private static bool _canonicalVarMissingLogged;
    private static bool _runtimeVerifiedLogged;
    private static bool _selfHealLogged;

    /// <summary>
    /// Layer 1: Null.CanonicalVars getter.
    /// The vanilla implementation creates new PowerVar&lt;WeakPower&gt;(1m) instances on each call,
    /// so changing BaseValue here affects every fresh card, clone, downgrade and localization string.
    /// </summary>
    public static void CanonicalVarsPostfix(IEnumerable<DynamicVar>? __result)
    {
        if (__result == null)
        {
            return;
        }

        bool found = false;
        foreach (DynamicVar? var in __result)
        {
            if (var == null || !IsWeakVar(var))
            {
                continue;
            }

            found = true;
            if (var.BaseValue != ModEntry.BaseWeak)
            {
                var.BaseValue = ModEntry.BaseWeak;
            }
        }

        if (!found && !_canonicalVarMissingLogged)
        {
            _canonicalVarMissingLogged = true;
            Log.Warn("[NullRevert] CanonicalVars has no WeakPower var (game changed?); " +
                     "relying on the DynamicVars guard.", 2);
        }
    }

    /// <summary>
    /// Layer 2: CardModel.DynamicVars getter, scoped strictly to Null.
    /// Self-heals if another mod or an unexpected upgrade path leaves the old value behind.
    /// </summary>
    public static void DynamicVarsPostfix(CardModel? __instance, DynamicVarSet? __result)
    {
        if (__instance == null || __result == null || !ModEntry.IsNullCard(__instance))
        {
            return;
        }

        decimal target = ExpectedWeak(__instance);
        if (EnforceWeak(__result, target) && !_selfHealLogged)
        {
            _selfHealLogged = true;
            Log.Warn($"[NullRevert] Self-heal: Null WeakPower var was corrected to {target}.", 2);
        }

        if (!_runtimeVerifiedLogged &&
            __result.TryGetValue(WeakVarName, out DynamicVar? weak) &&
            weak != null && weak.BaseValue == target)
        {
            _runtimeVerifiedLogged = true;
            Log.Info($"[NullRevert] Runtime check passed: Null.WeakPower = {weak.IntValue} " +
                     $"(upgraded = {ModEntry.UpgradedWeak}).", 2);
        }
    }

    /// <summary>
    /// Layer 3: Null.OnUpgrade postfix. Vanilla adds +1 Weak, so 2 becomes 3 automatically;
    /// this guard still pins the final value if another mod changes the upgrade step.
    /// </summary>
    public static void OnUpgradePostfix(CardModel? __instance)
    {
        if (__instance == null || !ModEntry.IsNullCard(__instance))
        {
            return;
        }

        EnforceWeak(__instance.DynamicVars, ModEntry.UpgradedWeak);
    }

    /// <summary>
    /// Layer 4: CardModel.UpgradeInternal postfix, scoped strictly to Null.
    /// </summary>
    public static void UpgradeInternalPostfix(CardModel? __instance)
    {
        if (__instance == null || !ModEntry.IsNullCard(__instance))
        {
            return;
        }

        EnforceWeak(__instance.DynamicVars, ExpectedWeak(__instance));
    }

    /// <summary>
    /// Layer 5: Null.OnPlay prefix. Guarantees the exact Weak amount used by PowerCmd.Apply,
    /// even if something mutated the vars just before the card was played.
    /// </summary>
    public static void OnPlayPrefix(CardModel? __instance)
    {
        if (__instance == null || !ModEntry.IsNullCard(__instance))
        {
            return;
        }

        EnforceWeak(__instance.DynamicVars, ExpectedWeak(__instance));
    }

    private static bool IsWeakVar(DynamicVar var)
    {
        return var.Name == WeakVarName || var is PowerVar<WeakPower>;
    }

    private static decimal ExpectedWeak(CardModel card)
    {
        return card.CurrentUpgradeLevel > 0 ? ModEntry.UpgradedWeak : ModEntry.BaseWeak;
    }

    private static bool EnforceWeak(DynamicVarSet vars, decimal target)
    {
        DynamicVar? weak = null;
        if (vars.TryGetValue(WeakVarName, out DynamicVar? found) && found != null)
        {
            weak = found;
        }
        else
        {
            foreach (DynamicVar? candidate in vars.Values)
            {
                if (candidate != null && IsWeakVar(candidate))
                {
                    weak = candidate;
                    break;
                }
            }
        }

        if (weak == null || weak.BaseValue == target)
        {
            return false;
        }

        weak.BaseValue = target;
        return true;
    }
}
