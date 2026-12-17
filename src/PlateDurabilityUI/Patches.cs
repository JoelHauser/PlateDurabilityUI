using System;
using System.Reflection;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using UnityEngine;

namespace PlateDurabilityUI
{
    /// <summary>
    /// The gauge's one postfix, on <c>GridItemView.UpdateInfo</c> (the tooltip patches its own,
    /// see <see cref="PlateTooltip.Apply"/>). Every view that draws an item icon with its
    /// numbers is a GridItemView: stash and container grids, equipment slots (SlotItemView),
    /// corpses, traders, the flea market, insurance, mail. UpdateInfo is what the game itself
    /// calls whenever an item's numbers need redrawing: when the view is made, when a child item
    /// (a plate) is added or removed, when the item is examined. Every override calls the base.
    /// </summary>
    internal static class Patches
    {
        private static bool _loggedFailure;

        internal static void Apply(Harmony harmony)
        {
            // Examined is protected. Unexamined items show "?" for their numbers in vanilla, so
            // the gauge stays off them too, or it would give away what the item is.

            MethodInfo updateInfo = AccessTools.Method(typeof(GridItemView), nameof(GridItemView.UpdateInfo))
                                    ?? throw new MissingMethodException("GridItemView", "UpdateInfo");
            new UpdateInfoPatch(updateInfo).Enable();

            // The tooltip is extra: if the game has changed under it, the gauge still works.
            try
            {
                PlateTooltip.Apply(harmony);
            }
            catch (Exception e)
            {
                PlateDurabilityPlugin.Logger.LogWarning("Detailed plate tooltip unavailable, vanilla tooltip kept: " + e.Message);
            }
        }

        private static void UpdateInfoPostfix(GridItemView __instance)
        {
            try
            {
                // IL2CPP: Harmony's ___field injection needs real fields; the interop has properties.
                bool examined = __instance.Item != null && __instance.Examined;
                PlateGauge.Refresh(__instance, __instance._infoPanel, __instance.BottomPanel, examined);
            }
            catch (Exception e)
            {
                // A broken gauge must never take the item view down with it.
                if (!_loggedFailure)
                {
                    _loggedFailure = true;
                    PlateDurabilityPlugin.Logger.LogError("Plate gauge failed (logged once): " + e);
                }
            }
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class UpdateInfoPatch : PlateDurabilityTargetPatch
        {
            internal UpdateInfoPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(GridItemView __instance) => UpdateInfoPostfix(__instance);
        }
    }
}
