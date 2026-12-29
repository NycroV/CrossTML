using System.Collections.Generic;
using System.Linq;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.UI;

namespace CrossTML.UI;

/// <summary>
/// Enables and disables mods along with the mods they depend on, like tModLoader's mod list does.
/// </summary>
internal static class ModToggler
{
	internal static void Enable(IEnumerable<LocalMod> mods, UINoticeWindow window)
	{
		HashSet<string> visited = [];
		HashSet<string> missing = [];

		foreach (LocalMod mod in mods)
			Enable(mod);

		if (missing.Count > 0)
			Interface.infoMessage.Show(Language.GetTextValue("tModLoader.ModDependencyModsNotFound", string.Join(", ", missing)), MenuID.FancyUI, window);

		void Enable(LocalMod mod)
		{
			if (!visited.Add(mod.Name))
				return;

			mod.Enabled = true;

			foreach (var reference in mod.properties.modReferences) {
				if (window.LocalMods.TryGetValue(reference.mod, out LocalMod? dependency))
					Enable(dependency);
				else
					missing.Add(reference.mod);
			}
		}
	}

	internal static void Disable(LocalMod mod, UINoticeWindow window)
	{
		mod.Enabled = false;

		foreach (LocalMod dependent in EnabledDependents(mod, window).ToList())
			Disable(dependent, window);

		// Libraries that nothing else needs
		foreach (var reference in mod.properties.modReferences) {
			if (window.LocalMods.TryGetValue(reference.mod, out LocalMod? library) && library.Enabled && library.properties.libraryMod && !EnabledDependents(library, window).Any())
				Disable(library, window);
		}
	}

	private static IEnumerable<LocalMod> EnabledDependents(LocalMod mod, UINoticeWindow window) =>
		window.LocalMods.Values.Where(other => other.Enabled && other.properties.RefNames(includeWeak: false).Contains(mod.Name));
}
