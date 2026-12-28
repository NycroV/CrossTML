# CrossTML

Shared functionality for tModLoader mods. Each mod bundles its own copy, and all of them use the newest one.

## Setup

1. Install the `CrossTML` NuGet package in your mod's project.
2. Done.

Building adds `CrossTML` to `dllReferences` in your `build.txt` automatically. If you uninstall the package, remove it from there too.

## Use

```csharp
using CrossTML;

public class MyMod : Mod
{
	public override void Load()
	{
		var crossMod = CrossMod.GetCrossMod();
		IReadOnlyList<string> modsThatAreUsingCrossTML = crossMod.CrossTMLMods();
	}
}
```

You can call `GetCrossMod()` anywhere, including in your `Mod` constructor. The returned object can be cached if you plan to reuse it.

## Building in-game

> [!WARNING]
> It is not recommended to build a mod utilizing CrossTML in game, as tModLoader's in-game Build button ignores NuGet packages.

If you decide you want to use it anyways, copy two files from the package into your mod:

- `lib/net8.0/CrossTML.dll` to `lib/CrossTML.dll`
- `build/CrossModInit.cs` to anywhere in your mod's source folder

Then add `CrossTML` to `dllReferences` in `build.txt` if it isn't already there.

If you then also build from an IDE, remove the package and directly reference `lib/CrossTML.dll` in your `.csproj` instead.
