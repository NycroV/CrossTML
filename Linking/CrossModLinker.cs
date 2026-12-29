using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Terraria.ModLoader.Core;

namespace CrossTML.Linking;

internal static class CrossModLinker
{
	private const BindingFlags SharedMembers = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

	/// <summary>
	/// Finds every loaded copy of this DLL and the mod it belongs to, sorted by mod name.
	/// </summary>
	internal static List<(string Mod, Assembly Copy)> FindCopies()
	{
		string? libraryName = typeof(CrossModLinker).Assembly.GetName().Name;
		return AssemblyManager.loadedModContexts
			.SelectMany(mod => mod.Value.Assemblies, (mod, assembly) => (Mod: mod.Key, Copy: assembly))
			.Where(entry => entry.Copy.GetName().Name == libraryName)
			.OrderBy(entry => entry.Mod, StringComparer.Ordinal)
			.ToList();
	}

	/// <summary>
	/// Finds the copy that every mod should use: highest version, then first mod name alphabetically.
	/// </summary>
	internal static Assembly FindNewestCopy() =>
		FindCopies().OrderByDescending(entry => entry.Copy.GetName().Version).First().Copy;

	/// <summary>
	/// Generates a subclass of <paramref name="local"/> that overrides every public method with a direct call to the same method on <paramref name="real"/>,
	/// then creates one.
	/// </summary>
	internal static object CreateLink(Type local, object real)
	{
		// Property and event accessors are methods too
		MethodInfo[] shared = local.GetMethods(SharedMembers);

		// Collectible, so that tModLoader can still unload the mod
		ModuleBuilder module = AssemblyBuilder
			.DefineDynamicAssembly(new AssemblyName(local.Assembly.GetName().Name + ".Link"), AssemblyBuilderAccess.RunAndCollect)
			.DefineDynamicModule("Link");

		TypeBuilder link = module.DefineType("CrossModLink", TypeAttributes.Public | TypeAttributes.Sealed, local);

		// Typed as object because this copy can't name the newest copy's type. Also keeps that copy loaded.
		FieldBuilder target = link.DefineField("target", typeof(object), FieldAttributes.Public);
		FieldBuilder resolve = link.DefineField("resolve", typeof(Func<int, Type[], nint>), FieldAttributes.Public);

		MethodInfo[] matches = shared.Select(method => FindMatch(real.GetType(), method)).ToArray();

		for (int i = 0; i < shared.Length; i++)
			DefineForward(module, link, target, resolve, shared[i], matches[i], i);

        // Skips the constructor, because a link only forwards calls and never uses its own fields
        Type type = link.CreateType();
		object instance = RuntimeHelpers.GetUninitializedObject(type);

		type.GetField(target.Name)!.SetValue(instance, real);
		type.GetField(resolve.Name)!.SetValue(instance, (Func<int, Type[], nint>)((index, typeArguments) =>
			matches[index].MakeGenericMethod(typeArguments).MethodHandle.GetFunctionPointer()));

		return instance;
	}

	// Forwarded calls go directly to the method's address.
	// A normal call instruction would name the newest copy's type, and .NET would look that name up in this mod and find this mod's copy instead.
	private static void DefineForward(ModuleBuilder module, TypeBuilder link, FieldInfo target, FieldInfo resolve, MethodInfo method, MethodInfo match, int index)
	{
		MethodBuilder forward = link.DefineMethod(
			method.Name,
			MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig,
			CallingConventions.HasThis);

		Type[] typeParameters = method.IsGenericMethod ? DefineTypeParameters(forward, method) : [];
		ParameterInfo[] parameters = method.GetParameters();
		Type[] types = parameters.Select(parameter => Substitute(parameter.ParameterType, typeParameters)).ToArray();
		Type returnType = Substitute(method.ReturnType, typeParameters);

		// The modifiers matter for `in` parameters and `ref readonly` returns, where C# makes them part of the signature
		forward.SetSignature(
			returnType,
			method.ReturnParameter.GetRequiredCustomModifiers(),
			method.ReturnParameter.GetOptionalCustomModifiers(),
			types,
			parameters.Select(parameter => parameter.GetRequiredCustomModifiers()).ToArray(),
			parameters.Select(parameter => parameter.GetOptionalCustomModifiers()).ToArray());

		ILGenerator il = forward.GetILGenerator();
		LocalBuilder address = il.DeclareLocal(typeof(nint));

		if (method.IsGenericMethod) {
			EmitGenericAddress(module, il, address, resolve, typeParameters, index);
		}
		else {
			// nint address = (nint)0x7FFA12345678; (the real address of target.Method)
			il.Emit(OpCodes.Ldc_I8, (long)match.MethodHandle.GetFunctionPointer());
			il.Emit(OpCodes.Conv_I);
			il.Emit(OpCodes.Stloc, address);
		}

		// return target.Method(arg1, arg2, ...);
		il.Emit(OpCodes.Ldarg_0);
		il.Emit(OpCodes.Ldfld, target);

		for (int i = 0; i < types.Length; i++)
			il.Emit(OpCodes.Ldarg, (short)(i + 1));

		il.Emit(OpCodes.Ldloc, address);
		il.EmitCalli(OpCodes.Calli, CallingConventions.HasThis, returnType, types, null);
		il.Emit(OpCodes.Ret);

		link.DefineMethodOverride(forward, method);
	}

	// A generic method has a different address for each set of type arguments, so each one is looked up on its first call
	private static void EmitGenericAddress(ModuleBuilder module, ILGenerator il, LocalBuilder address, FieldInfo resolve, Type[] typeParameters, int index)
	{
		// .NET keeps separate static fields for each Address<T>, which makes this a fast per-type cache.
		TypeBuilder cache = module.DefineType($"Address{index}", TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed);
		cache.DefineGenericParameters(typeParameters.Select(type => type.Name).ToArray());
		FieldBuilder value = cache.DefineField("Value", typeof(nint), FieldAttributes.Public | FieldAttributes.Static);
		cache.CreateType();

		FieldInfo cached = TypeBuilder.GetField(cache.MakeGenericType(typeParameters), value);
		Label found = il.DefineLabel();

		// nint address = Address<T>.Value;
		il.Emit(OpCodes.Ldsfld, cached);
		il.Emit(OpCodes.Stloc, address);

		// if (address == 0) {
		il.Emit(OpCodes.Ldloc, address);
		il.Emit(OpCodes.Brtrue, found);

		// address = resolve(index, typeArguments);
		il.Emit(OpCodes.Ldarg_0);
		il.Emit(OpCodes.Ldfld, resolve);
		il.Emit(OpCodes.Ldc_I4, index);

		// Type[] typeArguments = new Type[typeParameters.Length];
		il.Emit(OpCodes.Ldc_I4, typeParameters.Length);
		il.Emit(OpCodes.Newarr, typeof(Type));

		for (int i = 0; i < typeParameters.Length; i++) {
			// typeArguments[i] = typeof(T);
			il.Emit(OpCodes.Dup);
			il.Emit(OpCodes.Ldc_I4, i);
			il.Emit(OpCodes.Ldtoken, typeParameters[i]);
			il.Emit(OpCodes.Call, typeof(Type).GetMethod(nameof(Type.GetTypeFromHandle))!);
			il.Emit(OpCodes.Stelem_Ref);
		}

		// address = resolve(index, typeArguments);
		il.Emit(OpCodes.Callvirt, resolve.FieldType.GetMethod("Invoke")!);
		il.Emit(OpCodes.Stloc, address);

		// Address<T>.Value = address;
		il.Emit(OpCodes.Ldloc, address);
		il.Emit(OpCodes.Stsfld, cached);

		// }
		il.MarkLabel(found);
	}

	/// <summary>
	/// Copies the type parameters of <paramref name="method"/>, with their constraints, to its override.
	/// </summary>
	private static Type[] DefineTypeParameters(MethodBuilder forward, MethodInfo method)
	{
		Type[] originals = method.GetGenericArguments();
		GenericTypeParameterBuilder[] copies = forward.DefineGenericParameters(originals.Select(type => type.Name).ToArray());

		for (int i = 0; i < originals.Length; i++) {
			copies[i].SetGenericParameterAttributes(originals[i].GenericParameterAttributes);

			ILookup<bool, Type> constraints = originals[i].GetGenericParameterConstraints()
				.ToLookup(type => type.IsInterface, type => Substitute(type, copies));

			if (constraints[false].FirstOrDefault() is Type baseType)
				copies[i].SetBaseTypeConstraint(baseType);

			copies[i].SetInterfaceConstraints(constraints[true].ToArray());
		}

		return copies;
	}

	private static MethodInfo FindMatch(Type newest, MethodInfo method) =>
		newest.GetMethods(SharedMembers).FirstOrDefault(candidate => SameSignature(candidate, method))
			?? throw new MissingMethodException($"CrossTML {newest.Assembly.GetName().Version} has no '{method}', which version {method.Module.Assembly.GetName().Version} needs.");

	private static bool SameSignature(MethodInfo a, MethodInfo b)
	{
		return a.Name == b.Name
			&& SameTypes([a.ReturnType, .. a.GetParameters().Select(parameter => parameter.ParameterType)],
				[b.ReturnType, .. b.GetParameters().Select(parameter => parameter.ParameterType)])
			&& a.GetGenericArguments().Length == b.GetGenericArguments().Length
			&& a.GetGenericArguments().Zip(b.GetGenericArguments()).All(pair =>
				pair.First.GenericParameterAttributes == pair.Second.GenericParameterAttributes
			&& SameTypes(pair.First.GetGenericParameterConstraints(), pair.Second.GetGenericParameterConstraints()));
	}

	private static bool SameTypes(Type[] a, Type[] b) =>
		a.Length == b.Length && a.Zip(b).All(pair => SameType(pair.First, pair.Second));

	private static bool SameType(Type a, Type b)
	{
		if (a.IsGenericMethodParameter && b.IsGenericMethodParameter)
			return a.GenericParameterPosition == b.GenericParameterPosition;

		if (a.HasElementType && b.HasElementType)
			return a.IsByRef == b.IsByRef && a.IsPointer == b.IsPointer && a.IsSZArray == b.IsSZArray
				&& (!a.IsArray || a.GetArrayRank() == b.GetArrayRank())
				&& SameType(a.GetElementType()!, b.GetElementType()!);

		if (a.IsConstructedGenericType && b.IsConstructedGenericType)
			return a.GetGenericTypeDefinition() == b.GetGenericTypeDefinition()
				&& SameTypes(a.GetGenericArguments(), b.GetGenericArguments());

		return a == b;
	}

	/// <summary>
	/// Replaces a method's own type parameters, wherever they appear in <paramref name="type"/>.
	/// </summary>
	private static Type Substitute(Type type, Type[] typeParameters)
	{
		if (!type.ContainsGenericParameters)
			return type;

		if (type.IsGenericMethodParameter)
			return typeParameters[type.GenericParameterPosition];

		if (!type.HasElementType)
			return type.GetGenericTypeDefinition().MakeGenericType(
				type.GetGenericArguments().Select(argument => Substitute(argument, typeParameters)).ToArray());

		Type element = Substitute(type.GetElementType()!, typeParameters);

		if (type.IsByRef)
			return element.MakeByRefType();

		if (type.IsPointer)
			return element.MakePointerType();

		return type.IsSZArray ? element.MakeArrayType() : element.MakeArrayType(type.GetArrayRank());
	}
}
