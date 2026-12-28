using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CrossTML.Analyzers;

/// <summary>
/// Stops CrossTML from building if older copies couldn't forward one of CrossMod's public members.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CrossModAnalyzer : DiagnosticAnalyzer
{
	private static readonly DiagnosticDescriptor MustBeVirtual = Error(
		"CTML001",
		"Shared members must be virtual",
		"'{0}' isn't virtual; make public members virtual");

	private static readonly DiagnosticDescriptor NoOwnTypes = Error(
		"CTML002",
		"Shared members can't use CrossTML types",
		"'{0}' can't use the CrossTML type '{1}' in its signature or constraints; use a .NET, tModLoader or FNA type");

	private static readonly DiagnosticDescriptor NoPublicStatic = Error(
		"CTML003",
		"CrossMod can't have public static members",
		"'{0}' can't be both public and static; make static members internal, or make public members virtual");

	private static readonly DiagnosticDescriptor NoPublicFields = Error(
		"CTML004",
		"CrossMod can't have public fields",
		"'{0}' can't be a public field; use a public virtual property");

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(MustBeVirtual, NoOwnTypes, NoPublicStatic, NoPublicFields);

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
		context.EnableConcurrentExecution();
		context.RegisterSymbolAction(AnalyzeMember, SymbolKind.Method, SymbolKind.Property, SymbolKind.Event, SymbolKind.Field, SymbolKind.NamedType);
	}

	private static void AnalyzeMember(SymbolAnalysisContext context)
	{
		ISymbol member = context.Symbol;

		if (member.ContainingType?.ToDisplayString() != "CrossTML.CrossMod" || member.DeclaredAccessibility != Accessibility.Public)
			return;

		// Accessors are covered by their property or event
		if (member is IMethodSymbol { AssociatedSymbol: not null })
			return;

        // Mods need one static method to get the shared object
		// Otherwise static members are not allowed as they cannot be overridden
        if (member.IsStatic) {
			if (member is not IMethodSymbol { Name: "GetCrossMod" })
				context.ReportDiagnostic(Diagnostic.Create(NoPublicStatic, member.Locations[0], member.Name));

			return;
		}

		// Fields cannot be public as they are not initialized for linked instances
		// Use encapsulation instead
		if (member is IFieldSymbol) {
			context.ReportDiagnostic(Diagnostic.Create(NoPublicFields, member.Locations[0], member.Name));
			return;
		}

		// The other rules are for members that a link forwards
		if (member is INamedTypeSymbol or IMethodSymbol { MethodKind: not MethodKind.Ordinary })
			return;

		// Methods must be virtual so they can be overridden
		if (!(member.IsVirtual || member.IsOverride) || member.IsSealed)
			context.ReportDiagnostic(Diagnostic.Create(MustBeVirtual, member.Locations[0], member.Name));

		ITypeSymbol? own = SignatureTypes(member)
			.Select(type => FindOwnType(type, context.Compilation.Assembly))
			.FirstOrDefault(type => type != null);

        // Cannot use CrossTML implemented types in signatures
        // Attempting to utilize them from a linked instance results in a type error
        if (own != null)
			context.ReportDiagnostic(Diagnostic.Create(NoOwnTypes, member.Locations[0], member.Name, own.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
	}

	private static IEnumerable<ITypeSymbol> SignatureTypes(ISymbol member) => member switch {
		IMethodSymbol method => method.Parameters.Select(parameter => parameter.Type)
			.Append(method.ReturnType)
			.Concat(method.TypeParameters.SelectMany(parameter => parameter.ConstraintTypes)),
		IPropertySymbol property => property.Parameters.Select(parameter => parameter.Type).Append(property.Type),
		IEventSymbol @event => [@event.Type],
		_ => [],
	};

	/// <summary>
	/// Finds a type declared in <paramref name="library"/>, including inside types such as Warning[] and List&lt;Warning&gt;.
	/// </summary>
	private static ITypeSymbol? FindOwnType(ITypeSymbol type, IAssemblySymbol library) => type switch {
		ITypeParameterSymbol => null,
		IArrayTypeSymbol array => FindOwnType(array.ElementType, library),
		IPointerTypeSymbol pointer => FindOwnType(pointer.PointedAtType, library),
		INamedTypeSymbol named when !SymbolEqualityComparer.Default.Equals(named.ContainingAssembly, library) => named.TypeArguments.Select(argument => FindOwnType(argument, library)).FirstOrDefault(own => own != null),
		INamedTypeSymbol => type,
		_ => null,
	};

	// NotConfigurable means the error can't be suppressed. Nothing checks these rules when the game runs.
	private static DiagnosticDescriptor Error(string id, string title, string message) =>
		new(id, title, message, "CrossTML", DiagnosticSeverity.Error, isEnabledByDefault: true, customTags: WellKnownDiagnosticTags.NotConfigurable);
}
