# StellarDrive Infinite Fuel

Keep oxygen and ethanol tanks at 100% while your engines run. Press **F8** to switch back to normal consumption without leaving your ship.

## Install on Windows

1. Install MelonLoader for StellarDrive Demo and close the game.
2. Download InfiniteFuel.dll from the release assets. Put it directly in `StellarDrive Demo/Mods`. Avoid the Unity Managed folder.
3. Start the game. Look for `Infinite Fuel ON` in `MelonLoader/Latest.log`.

## Fly

Start with separate tanks containing a little oxygen and ethanol. Connect your pipes as usual. The mod fills each eligible tank when the simulation updates it. An empty tank needs its first supply to identify the fluid. Valves, power and flow limits still apply.

The mod starts enabled every launch. Press F8 with the game in focus to toggle it. The log records each change. Turning it off leaves the fuel already added in place.

## Compatibility

Tested in one Windows demo installation. Intended for solo play. The effect applies to all eligible tanks in the local simulation. Multiplayer and other game builds are unverified. Back up saves before trying a new mod. To uninstall, close the game and remove InfiniteFuel.dll from Mods.

## Build from source

Use Mono's C# compiler with MelonLoader 0.7.2 (net35), HarmonyX 2.10.2 (net35) and Ships.Interface.dll from your local demo's StellarDrive_Data/Managed folder. Copy these three references into a local refs directory. Run from the repository root.

```sh
mcs -target:library -optimize+ -r:refs/MelonLoader.dll,refs/0Harmony.dll,refs/Ships.Interface.dll -out:InfiniteFuel.dll InfiniteFuel.cs
```

Only distribute the compiled InfiniteFuel.dll. Game and loader libraries are excluded. This unofficial community mod was developed with ChatGPT assistance.
