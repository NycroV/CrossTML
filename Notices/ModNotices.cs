using System;
using System.Collections.Generic;
using System.Linq;
using Terraria.ModLoader;

namespace CrossTML.Notices;

internal sealed record ModRecommendation(Mod Mod, string ModName, string? MessageKey);

internal sealed record ModWarning(Mod Mod, string ModName, string? MessageKey, int Code);

/// <summary>
/// The recommendations and warnings that mods have added.<br/>
/// Only the newest copy's lists are used.
/// </summary>
internal static class ModNotices
{
	private static readonly List<ModRecommendation> recommendations = [];
	private static readonly List<ModWarning> warnings = [];
	private static readonly List<(string ModName, string WarningMod, int Code)> resolvedWarnings = [];

	internal static IReadOnlyList<ModRecommendation> Recommendations => recommendations;

	/// <summary>
	/// Every warning, including resolved ones and ones about mods that aren't enabled.
	/// </summary>
	internal static IReadOnlyList<ModWarning> Warnings => warnings;

	/// <summary>
	/// The warnings about enabled mods that haven't been resolved.
	/// </summary>
	internal static IEnumerable<ModWarning> ActiveWarnings => warnings.Where(warning => IsLoaded(warning.ModName) && !IsResolved(warning));

	internal static void Add(ModRecommendation recommendation)
	{
		recommendations.RemoveAll(other => other.Mod == recommendation.Mod && SameName(other.ModName, recommendation.ModName));
		recommendations.Add(recommendation);
	}

	internal static void Add(ModWarning warning)
	{
		warnings.RemoveAll(other => other.Mod == warning.Mod && SameName(other.ModName, warning.ModName) && other.Code == warning.Code);
		warnings.Add(warning);
	}

	// Mods load in any order, so the warning might not have been added yet
	internal static void Resolve(string modName, string warningMod, int code) => resolvedWarnings.Add((modName, warningMod, code));

	internal static void Clear()
	{
		recommendations.Clear();
		warnings.Clear();
		resolvedWarnings.Clear();
	}

	internal static bool IsLoaded(string modName) => ModLoader.Mods.Any(mod => SameName(mod.Name, modName));

	// Mod authors type these names by hand, and the workshop ignores case too
	internal static bool SameName(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

	private static bool IsResolved(ModWarning warning) => resolvedWarnings.Any(resolved =>
		SameName(resolved.ModName, warning.ModName) && SameName(resolved.WarningMod, warning.Mod.Name) && resolved.Code == warning.Code);
}
