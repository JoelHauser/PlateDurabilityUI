using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace PlateDurabilityUI
{
    /// <summary>
    /// A fuller version of the game's own armor plate tooltip.
    ///
    /// Vanilla already has one: hovering the durability numbers on an armor icon shows the
    /// MultiLineTooltip with a header and one row per filled plate and insert ("class icon, slot
    /// name, durability/max"). This keeps that window, its header, rows and separator lines, and
    /// only rewrites the rows: every slot including empty ones, plates in front/back/left/right
    /// order and soft inserts after them, each with its durability in the gauge's colour, a
    /// percentage, broken and repair wear called out, and a "plates fitted" summary. Hovering
    /// the gauge itself opens the same window.
    ///
    /// SPT 5 (EFT 1.3.5) names these types, so they are used directly: MultiLineTooltip.Show takes a
    /// MultiLineInfo whose Lines are SingleLineInfo rows, and MultiLineInfo(CompoundItem, bool) is
    /// the constructor vanilla builds the armor rows with.
    /// </summary>
    internal static class PlateTooltip
    {
        private const string Grey = "#9A978A";
        private const string EmptyColour = "#C4C0AE";
        private const string BrokenColour = "#E5553D";
        private const string WearColour = "#A0705F";

        private static bool _applied;
        private static bool _loggedFailure;

        private static readonly ArmorReading Reading = new ArmorReading();

        /// <summary>The armor item the pointer is over, if any, and its view. Set on hover, cleared on leave.</summary>
        private static Item _subject;
        private static GridItemView _subjectView;

        internal static void Apply(Harmony harmony)
        {
            // DeclaredMethod: Tooltip (the base class) has its own Show, and AccessTools.Method searches
            // both, which is an ambiguous match on 1.3.5.
            new ShowPatch(AccessTools.DeclaredMethod(typeof(MultiLineTooltip), nameof(MultiLineTooltip.Show))
                          ?? throw new MissingMethodException("MultiLineTooltip", "Show")).Enable();
            new EnterPatch(AccessTools.Method(typeof(GridItemView), nameof(GridItemView.OnPointerEnter))).Enable();
            new ExitPatch(AccessTools.Method(typeof(GridItemView), nameof(GridItemView.OnPointerExit))).Enable();
            _applied = true;
        }

        internal static bool CanOpenFromGauge => _applied;

        // ---- hover tracking --------------------------------------------------------------

        private static void EnterPrefix(GridItemView __instance)
        {
            _subject = __instance.Item;
            _subjectView = __instance;
        }

        private static void ExitPostfix(GridItemView __instance)
        {
            if (_subjectView == __instance)
            {
                _subject = null;
                _subjectView = null;
            }
        }

        /// <summary>
        /// The hovered item, while its view is still on screen showing it. A view closed, pooled
        /// or moved under the pointer never gets its exit, so the subject alone can be stale.
        /// </summary>
        private static Item Hovered()
        {
            if (_subject == null || _subjectView == null || !_subjectView.isActiveAndEnabled || _subjectView.Item != _subject)
            {
                _subject = null;
                _subjectView = null;
            }
            return _subject;
        }

        /// <summary>From the gauge: open the plate tooltip the way hovering the numbers does.</summary>
        internal static void OpenFor(GridItemView view, Item item)
        {
            ItemUiContext context = ItemUiContext.Instance;
            if (!_applied || context == null || context.MultiLineTooltip == null || !(item?.TryCast<CompoundItem>() is CompoundItem compound))
            {
                return;
            }
            try
            {
                _subject = item;
                _subjectView = view;
                var info = new MultiLineInfo(compound, false);
                if (context.Tooltip != null)
                {
                    context.Tooltip.Close();
                }
                context.MultiLineTooltip.Show(info);
            }
            catch (Exception e)
            {
                LogOnce(e);
            }
        }

        internal static void Close()
        {
            ItemUiContext context = ItemUiContext.Instance;
            if (context != null && context.MultiLineTooltip != null && context.MultiLineTooltip.Displayed)
            {
                context.MultiLineTooltip.Close();
            }
        }

        // ---- rewriting the rows ----------------------------------------------------------

        private static void ShowPrefix(MultiLineInfo __0)
        {
            try
            {
                // Its own setting: the gauge's on/off switch does not turn it off.
                if (__0 == null || !PlateDurabilityPlugin.DetailedTooltip.Value)
                {
                    return;
                }
                Item subject = Hovered();
                Il2CppReferenceArray<SingleLineInfo> vanilla = __0.Lines;
                if (!(subject?.TryCast<CompoundItem>() is CompoundItem compound) || vanilla == null || vanilla.Length == 0)
                {
                    return;
                }
                SingleLineInfo header = vanilla[0];
                if (!IsArmorTooltip(header, compound))
                {
                    // Another tooltip in the same window (a trader price, unsellable parts, the
                    // flea's removable plates) that opened over armor: left as it is.
                    return;
                }
                if (!PlateReader.TryRead(subject, Reading, log: false))
                {
                    // Not armor we draw a gauge for (a soft vest, a helmet): vanilla rows stay.
                    return;
                }
                __0.Lines = Build(header);
            }
            catch (Exception e)
            {
                LogOnce(e);
            }
        }

        /// <summary>
        /// Whether <paramref name="header"/> is the first row of the game's armor plate tooltip:
        /// the same label the game's own (CompoundItem, false) constructor starts it with.
        /// </summary>
        private static bool IsArmorTooltip(SingleLineInfo header, CompoundItem item)
        {
            if (header == null)
            {
                return false;
            }
            Il2CppReferenceArray<SingleLineInfo> lines = new MultiLineInfo(item, false).Lines;
            if (lines == null || lines.Length == 0 || lines[0] == null)
            {
                return false;
            }
            return string.Equals(header.Label, lines[0].Label, StringComparison.Ordinal);
        }

        private static Il2CppReferenceArray<SingleLineInfo> Build(SingleLineInfo vanillaHeader)
        {
            List<SingleLineInfo> rows = new List<SingleLineInfo> { vanillaHeader, null };

            int fitted = 0;
            foreach (PlateReading plate in Reading.Plates)
            {
                rows.Add(Row(plate));
                if (plate.State != PlateState.Empty)
                {
                    fitted++;
                }
            }

            if (Reading.Softs.Count > 0)
            {
                rows.Add(null);
                foreach (PlateReading soft in Reading.Softs)
                {
                    rows.Add(Row(soft));
                }
            }

            rows.Add(null);
            int slots = Reading.Plates.Count;
            string count = fitted + "/" + slots;
            rows.Add(Line(Text.PlatesFitted, fitted < slots ? Colour(count, BrokenColour) : count));

            var array = new Il2CppReferenceArray<SingleLineInfo>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                array[i] = rows[i];
            }
            return array;
        }

        private static SingleLineInfo Row(PlateReading plate)
        {
            string name = SlotName(plate.Slot);
            if (plate.State == PlateState.Empty || plate.Armor == null)
            {
                return Line(name, Colour(Text.Empty, EmptyColour));
            }

            string icon = ArmorPlatesFormatter.FormatArmorClassIcon(plate.Armor.ArmorClass);
            string label = string.IsNullOrEmpty(icon) ? name : icon + " " + name;

            RepairableComponent repairable = plate.Armor.Repairable;
            float full = PlateDurabilityPlugin.Scale.Value == DurabilityScale.OriginalMaximum
                ? UMath.Max(repairable.TemplateDurability, repairable.MaxDurability)
                : repairable.MaxDurability;
            string numbers = Number(repairable.Durability) + Colour("/" + Number(full), Grey);

            if (plate.State == PlateState.Broken)
            {
                return Line(label, Colour(Text.Broken, BrokenColour) + "  " + numbers);
            }

            string hex = "#" + ColorUtility.ToHtmlStringRGB(Sprites.Ramp(plate.Fraction));
            string value = Colour(numbers, hex) + "  " + Colour(UMath.RoundToInt(plate.Fraction * 100f) + "%", hex);
            if (plate.Wear > 0.005f && PlateDurabilityPlugin.ShowWear.Value)
            {
                value += "  " + Colour(Text.Max + " " + Number(repairable.MaxDurability), WearColour);
            }
            return Line(label, value);
        }

        private static SingleLineInfo Line(string label, string value)
        {
            // Third argument: the label is already localised text, not a locale key.
            return new SingleLineInfo(label, value, false);
        }

        private static string SlotName(Slot slot)
        {
            string name = slot.LocalizedName();
            return string.IsNullOrEmpty(name) ? slot.ID : name;
        }

        private static string Number(float value)
        {
            return Math.Round(value, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string Colour(string text, string hex)
        {
            return "<color=" + hex + ">" + text + "</color>";
        }

        private static void LogOnce(Exception e)
        {
            if (!_loggedFailure)
            {
                _loggedFailure = true;
                PlateDurabilityPlugin.Logger.LogError("Plate tooltip failed (logged once), vanilla rows kept: " + e);
            }
        }

        /// <summary>English only for now; the slot names themselves come from the game's locale.</summary>
        private static class Text
        {
            internal const string Empty = "Empty";
            internal const string Broken = "Broken";
            internal const string Max = "max";
            internal const string PlatesFitted = "Plates fitted";
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class ShowPatch : PlateDurabilityTargetPatch
        {
            internal ShowPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPrefix]
            private static void Prefix(MultiLineInfo __0) => ShowPrefix(__0);
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class EnterPatch : PlateDurabilityTargetPatch
        {
            internal EnterPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPrefix]
            private static void Prefix(GridItemView __instance) => EnterPrefix(__instance);
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class ExitPatch : PlateDurabilityTargetPatch
        {
            internal ExitPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(GridItemView __instance) => ExitPostfix(__instance);
        }
    }
}
