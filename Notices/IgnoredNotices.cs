using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;

namespace CrossTML.Notices;

/// <summary>
/// The recommendations and warnings that the player has hidden.<br/>
/// Every version reads and writes the same file, so keep its format compatible.
/// </summary>
internal static class IgnoredNotices
{
	// Json.NET never forgets the types it reads and writes.
	// Using one from this DLL would keep the mod in memory after it's unloaded.
	private const string RecommendationsKey = "ignoredRecommendations";
	private const string WarningsKey = "ignoredWarnings";

	// By the name of the mod that added them.
	private static readonly Dictionary<string, HashSet<string>> ignoredRecommendations = [];
	private static readonly Dictionary<string, HashSet<string>> ignoredWarnings = [];

	private static string FilePath => Path.Combine(Main.SavePath, "CrossTML", "ignored_notices.json");

	static IgnoredNotices()
	{
		try {
			if (!File.Exists(FilePath))
				return;

			JObject saved = JObject.Parse(File.ReadAllText(FilePath));
			Read(saved, RecommendationsKey, ignoredRecommendations);
			Read(saved, WarningsKey, ignoredWarnings);
		}
		catch (Exception e) {
			CrossMod.Logger.Warn("Failed to read the ignored recommendations and warnings", e);
		}
	}

	internal static bool IsIgnored(ModRecommendation recommendation) => Contains(ignoredRecommendations, recommendation.Mod.Name, recommendation.ModName);

	internal static bool IsIgnored(ModWarning warning) => Contains(ignoredWarnings, warning.Mod.Name, WarningId(warning));

	internal static void SetIgnored(ModRecommendation recommendation, bool ignored) =>
		Set(ignoredRecommendations, recommendation.Mod.Name, recommendation.ModName, ignored);

	internal static void SetIgnored(ModWarning warning, bool ignored) => Set(ignoredWarnings, warning.Mod.Name, WarningId(warning), ignored);

	/// <summary>
	/// Forgets everything that enabled mods have stopped adding, so that it's shown if they ever add it again.<br/>
	/// Nothing is known about mods that aren't enabled, so theirs are kept.
	/// </summary>
	internal static void ForgetRemoved()
	{
		ILookup<string, string> recommendations = ModNotices.Recommendations.ToLookup(added => added.Mod.Name, added => added.ModName);
		ILookup<string, string> warnings = ModNotices.Warnings.ToLookup(added => added.Mod.Name, WarningId);

		int forgotten = ForgetRemoved(ignoredRecommendations, recommendations) + ForgetRemoved(ignoredWarnings, warnings);

		if (forgotten > 0)
			Save();
	}

	private static int ForgetRemoved(Dictionary<string, HashSet<string>> ignored, ILookup<string, string> added) =>
		ignored.Where(entry => ModNotices.IsLoaded(entry.Key))
			.Sum(entry => entry.Value.RemoveWhere(id => !added[entry.Key].Contains(id, StringComparer.OrdinalIgnoreCase)));

	private static string WarningId(ModWarning warning) => $"{warning.ModName}@{warning.Code}";

	private static bool Contains(Dictionary<string, HashSet<string>> ignored, string modName, string id) =>
		ignored.TryGetValue(modName, out var ids) && ids.Contains(id);

	private static void Set(Dictionary<string, HashSet<string>> all, string modName, string id, bool ignored)
	{
		if (!all.TryGetValue(modName, out var ids))
			all[modName] = ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		if (ignored ? ids.Add(id) : ids.Remove(id))
			Save();
	}

	private static void Read(JObject saved, string key, Dictionary<string, HashSet<string>> ignored)
	{
		foreach (var (modName, ids) in saved[key]?.ToObject<Dictionary<string, List<string>>>() ?? [])
			ignored[modName] = ids.ToHashSet(StringComparer.OrdinalIgnoreCase);
	}

	private static JObject Write(Dictionary<string, HashSet<string>> ignored) =>
		JObject.FromObject(ignored.Where(entry => entry.Value.Count > 0).ToDictionary());

	private static void Save()
	{
		JObject data = new() {
			[RecommendationsKey] = Write(ignoredRecommendations),
			[WarningsKey] = Write(ignoredWarnings),
		};

		try {
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
			File.WriteAllText(FilePath, data.ToString(Formatting.None));
		}
		catch (Exception e) {
			CrossMod.Logger.Warn("Failed to save the ignored recommendations and warnings", e);
		}
	}
}
