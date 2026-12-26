using System;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using MelonLoader;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;

[assembly: MelonInfo(typeof(StellarFuel.Mod), "StellarDrive Infinite Fuel", "0.1.0", "Hyperion33328")]
namespace StellarFuel {
 public sealed class Mod : MelonMod {
    private static uint oxygen, ethanol;
    private static bool enabled;
    private bool ready, held;
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();

    public override void OnInitializeMelon() {
        try {
            var items = Type.GetType("Items.Model.ItemsConstants, Items.Model", true);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            oxygen = (uint)items.GetField("OxygenItemId",flags).GetValue(null);
            ethanol = (uint)items.GetField("EthanolItemId",flags).GetValue(null);
            if (oxygen == 0 || ethanol == 0 || oxygen == ethanol)
                throw new InvalidOperationException("Invalid fuel identifiers");
            var container = Type.GetType("Ships.Cables.Fluids.FluidGroupServerState+PartFluidContainer, Ships", true);
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (container.GetField("_part",fields).FieldType != typeof(StatefulPart) ||
                container.GetField("_fluidItemId",fields).FieldType != typeof(uint) ||
                container.GetField("_fluidQuantity",fields).FieldType != typeof(float))
                throw new InvalidOperationException("Changed container layout");
            var commit = container.GetMethod("CommitChanges", fields, null, new Type[]{typeof(float)}, null);
            if (commit == null) throw new MissingMethodException("CommitChanges");
            HarmonyInstance.Patch(commit, prefix: new HarmonyMethod(typeof(Mod).GetMethod("Refill",flags)));
            ready = enabled = true;
            MelonLogger.Msg("Infinite Fuel ON | F8 toggles | Oxygen " + oxygen + " / Ethanol " + ethanol);
        } catch(Exception ex) {
            MelonLogger.Error("Infinite Fuel disabled: " + ex);
        }
    }
    // Harmony uses three underscores before the field's own leading underscore.
    private static void Refill(StatefulPart ____part, uint ____fluidItemId, ref float ____fluidQuantity) {
        if (!enabled || (____fluidItemId != oxygen && ____fluidItemId != ethanol) || ____part == null) return;
        var tank = ____part.State as FluidTankState;
        if (tank == null || (tank.FluidItemId != ____fluidItemId && !(____fluidQuantity > 0f))) return;
        ____fluidQuantity = tank.FluidCapacity;
    }
    public override void OnUpdate() {
        if (!ready) return;
        var window = GetActiveWindow();
        bool down = window != IntPtr.Zero && window == GetForegroundWindow() && GetAsyncKeyState(0x77) < 0;
        if (down && !held) {
            enabled = !enabled;
            MelonLogger.Msg("Infinite Fuel " + (enabled ? "ON" : "OFF"));
        }
        held = down;
    }
 }
}
