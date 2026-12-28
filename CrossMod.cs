using log4net;
using MonoMod.Cil;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Terraria.ModLoader;

namespace CrossTML;

/*
To add a function, add one public virtual method or property. Never remove one or change its signature:
older copies look them up by name and parameter types.

Use only .NET, tModLoader and FNA types in signatures and generic constraints, because each mod has its own copy
of this DLL's types. Type arguments can be any type, including a mod's own. If you need custom data structures,
use tuples instead.

Apart from GetCrossMod(), static members can't be public, because older copies would use their own.
Fields can't be public for the same reason. Use virtual properties instead.

The project in analyzers/ makes the build fail if a public member breaks these rules.
*/

/// <summary>
/// Functionality shared by every enabled mod that bundles CrossTML.dll, regardless of the version each one bundles.
/// </summary>
public class CrossMod
{
	private static readonly CrossMod instance;

	private readonly string[] modsThatHaveCrossMod;

	// Reusable
	private readonly ILog logger = null!;

	/// <summary>
	/// Gets the shared CrossMod object. All mods calling <see cref="CrossMod.GetCrossMod"/> will be given the "same object instance".
	/// </summary>
	/// <remarks>
	/// In the newest copy, this is the real object. In every other copy, it's a generated subclass of that copy's own
	/// <see cref="CrossMod"/> that forwards each call to the real object.
	/// </remarks>
	public static CrossMod GetCrossMod() => instance;

	/// <summary>
	/// Gets the internal names of the enabled mods that bundle CrossTML, in alphabetical order.
	/// </summary>
	public virtual IReadOnlyList<string> CrossTMLMods() => modsThatHaveCrossMod;

	/// <summary>
	/// Doesn't run when a link is created. It can't be private, because a link is a generated subclass.
	/// </summary>
	protected CrossMod()
	{
		modsThatHaveCrossMod = [..CrossModLinker.FindCopies().Select(copy => copy.Mod)];
        logger = LogManager.GetLogger("CrossTML");
    }

	// Runs once per copy. CrossModInit triggers just before the mod's constructor. tModLoader loads every
	// mod's DLLs before it creates the first Mod object, so all copies can be found by then.
	static CrossMod()
	{
		Assembly newest = CrossModLinker.FindNewestCopy();

		if (newest != typeof(CrossMod).Assembly) {
			// This call runs the newest copy's static constructor, which creates its instance.
			object real = newest.GetType(typeof(CrossMod).FullName!, throwOnError: true)!.GetMethod(nameof(GetCrossMod))!.Invoke(null, null)!;
			instance = (CrossMod)CrossModLinker.CreateLink(typeof(CrossMod), real);
			return;
		}

		instance = new CrossMod();
		instance.OnInit();
	}

	/// <summary>
	/// Runs once per mod load, in the newest copy only, before the first CrossTML mod's constructor.
	/// <c>ModLoader.Mods</c> isn't filled in yet.
	/// </summary>
	private void OnInit()
	{
		var loadMods = typeof(ModContent).GetMethod("Load", BindingFlags.NonPublic | BindingFlags.Static);
		MonoModHooks.Modify(loadMods, (ILContext il) => {
			ILCursor c = new(il);

			if (c.TryGotoNext(MoveType.Before, i => i.MatchLdstr("tModLoader.MSPostSetupContent")) &&
				c.TryGotoNext(MoveType.After, i => i.MatchCall(typeof(ModContent), "LoadModContent")))
				c.EmitDelegate(PostSetupContent);

			else
				logger.Warn("Failed to add CrossTML's PostSetupContent hook");
		});
	}

	/// <summary>
	/// Called after all mods have finished their <see cref="Mod.PostSetupContent"/> runs.
	/// </summary>
	private static void PostSetupContent()
	{

	}
}
