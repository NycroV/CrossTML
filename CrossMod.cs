using CrossTML.Assets;
using CrossTML.Linking;
using CrossTML.Notices;
using CrossTML.UI;
using log4net;
using MonoMod.Cil;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace CrossTML;

/*
To add a function, add one public virtual method or property.
Never remove one or change its signature, because older copies look them up by name and parameter types.

Use only .NET, tModLoader and FNA types in signatures and generic constraints, because each mod has its own copy of this DLL's types.
Type arguments can be any type, including a mod's own. If you need custom data structures, use tuples instead.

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

	// Nonpublic statics are allowed
	internal static ILog Logger => instance.logger;

	/// <summary>
	/// Gets the shared CrossMod object. All mods calling <see cref="CrossMod.GetCrossMod"/> will be given the "same object instance".
	/// </summary>
	/// <remarks>
	/// In the newest copy, this is the real object.<br/>
	/// In every other copy, it's a generated subclass of that copy's own <see cref="CrossMod"/> that forwards each call to the real object.
	/// </remarks>
	public static CrossMod GetCrossMod() => instance;

	/// <summary>
	/// Gets the internal names of the enabled mods that bundle CrossTML, in alphabetical order.
	/// </summary>
	public virtual IReadOnlyList<string> CrossTMLMods() => modsThatHaveCrossMod;

	/// <summary>
	/// Recommends a mod to the player.<br/>
	/// If it isn't enabled, a menu suggests it after mods load, unless the player has hidden it.
	/// </summary>
	/// <param name="mod">Your mod.</param>
	/// <param name="recommendedMod">The internal name of the mod to recommend.</param>
	/// <param name="messageKey">The localization key of the message that explains why, or null for no message.</param>
	public virtual void AddRecommendedMod(Mod mod, string recommendedMod, string? messageKey)
	{
		ArgumentNullException.ThrowIfNull(mod);
		ArgumentException.ThrowIfNullOrWhiteSpace(recommendedMod);
		ModNotices.Add(new ModRecommendation(mod, recommendedMod, messageKey));
	}

	/// <summary>
	/// Warns the player about a problem with another mod.<br/>
	/// If it's enabled, a menu shows the warning every time mods load, unless the player has hidden it.<br/>
	/// Only informational: both mods stay enabled.
	/// </summary>
	/// <param name="mod">Your mod.</param>
	/// <param name="warnedMod">The internal name of the mod that has a problem with yours.</param>
	/// <param name="messageKey">The localization key of the message that explains the problem.</param>
	/// <param name="warningCode">Identifies this problem. Shown in the menu, so that the other mod can fix it and call <see cref="ResolveWarning"/>.<br/>
	/// Use a new code for each new problem. Players who have hidden the old one will still see it.</param>
	public virtual void AddWarningMod(Mod mod, string warnedMod, string messageKey, int warningCode)
	{
		ArgumentNullException.ThrowIfNull(mod);
		ArgumentException.ThrowIfNullOrWhiteSpace(warnedMod);
		ArgumentException.ThrowIfNullOrWhiteSpace(messageKey);
		ModNotices.Add(new ModWarning(mod, warnedMod, messageKey, warningCode));
	}

	/// <summary>
	/// Stops another mod's warning about your mod from being shown, because your mod has fixed the problem.<br/>
	/// Can be called before or after the warning is added.
	/// </summary>
	/// <param name="mod">Your mod.</param>
	/// <param name="warningMod">The internal name of the mod that warns about yours.</param>
	/// <param name="warningCode">The code shown with the warning.</param>
	public virtual void ResolveWarning(Mod mod, string warningMod, int warningCode)
	{
		ArgumentNullException.ThrowIfNull(mod);
		ArgumentException.ThrowIfNullOrWhiteSpace(warningMod);
		ModNotices.Resolve(mod.Name, warningMod, warningCode);
	}

	/// <summary>
	/// Doesn't run when a link is created.<br/>
	/// It can't be private, because a link is a generated subclass.
	/// </summary>
	protected CrossMod()
	{
		modsThatHaveCrossMod = [..CrossModLinker.FindCopies().Select(copy => copy.Mod)];
        logger = LogManager.GetLogger("CrossTML");
    }

	// Runs once per copy. CrossModInit triggers it just before the mod's constructor.
	// tModLoader loads every mod's DLLs before it creates the first Mod object, so all copies can be found by then.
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
        OnInit();
	}

	/// <summary>
	/// Runs once per mod load, in the newest copy only, before the first CrossTML mod's constructor.<br/>
	/// <c>ModLoader.Mods</c> isn't filled in yet.
	/// </summary>
	private static void OnInit()
	{
		var loadMods = typeof(ModContent).GetMethod("Load", BindingFlags.NonPublic | BindingFlags.Static);
		MonoModHooks.Modify(loadMods, (ILContext il) => {
			ILCursor c = new(il);

			if (c.TryGotoNext(MoveType.Before, i => i.MatchLdstr("tModLoader.MSPostSetupContent")) &&
				c.TryGotoNext(MoveType.After, i => i.MatchCall(typeof(ModContent), "LoadModContent")))
				c.EmitDelegate(PostSetupContent);

			else
				Logger.Warn("Failed to add CrossTML's PostSetupContent hook");
		});

		// Servers have no menus.
		if (!Main.dedServ) {
			EmbeddedAssets.LoadText();
			NoticeMenus.Load();
		}
	}

	/// <summary>
	/// Called after all mods have finished their <see cref="Mod.PostSetupContent"/> runs.
	/// </summary>
	private static void PostSetupContent()
	{

	}
}
