# CrossTML
![Icon](https://raw.githubusercontent.com/NycroV/CrossTML/master/icon.png)

[![nuget](https://badgen.net/nuget/v/CrossTML?icon=nuget)](https://www.nuget.org/packages/CrossTML)

Provides shared functionality to tModLoader mods that wouldn't fit into tML.

No extra mod references or manual library downloads required; install from NuGet and it's ready to use.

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

---

## Features

### Recommended mods

Suggests mods to the player in a menu after loading. Players can enable, download or hide each one.

```csharp
crossMod.AddRecommendedMod(Mod, "RecommendedMod", "Mods.MyMod.CrossMod.Recommendations.RecommendedMod");
```

The last argument is the localization key of a message that explains why, which is shown next to the mod. Use `null` for no message.

### Mod warnings

Warns the player about a problem with another enabled mod in a menu after loading. This is only informational, and both mods stay enabled. Players can hide each warning.

```csharp
crossMod.AddWarningMod(Mod, "OtherMod", "Mods.MyMod.CrossMod.Warnings.OtherMod", 1);
```

The third argument is the localization key of a message that explains the problem, which is shown next to the mod. A message explaining why you are warning against a mod is required.

The number is a warning code that identifies the problem, and it's shown in the menu. Use a new code for each new problem, so that players who have hidden the old warning still see the new one. Once the other mod has fixed the problem, it can use the code to remove the warning:

```csharp
crossMod.ResolveWarning(Mod, "MyMod", 1);
```

Call these while mods are loading, such as in `Load` or `PostSetupContent`. If your mod stops adding a recommendation or warning, it's no longer hidden for players who had hidden it, so it appears if you add it again.
