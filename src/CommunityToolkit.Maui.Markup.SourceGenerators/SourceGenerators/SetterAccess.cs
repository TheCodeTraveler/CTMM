using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Who can write back to what a getter reads.</summary>
enum SetterAccessibility
{
	/// <summary>The calling code can't write a member that the write-back sets.</summary>
	Inaccessible,

	/// <summary>Markup finds out at run time, without knowing the caller.</summary>
	KnownAtRunTime,

	/// <summary>The calling code can, but Markup only reads unless it is told so.</summary>
	OnlyKnownToCompiler
}

static class SetterAccess
{
	// The path runs from the binding context to the member that the getter returns
	public static SetterAccessibility Find(IReadOnlyList<(ISymbol Member, ITypeSymbol OwnerType)> path, INamedTypeSymbol callingType, Compilation compilation)
	{
		var accessibility = SetterAccessibility.KnownAtRunTime;

		for (var index = path.Count - 1; index >= 0; index--)
		{
			var (member, ownerType) = path[index];
			switch (member)
			{
				case IPropertySymbol { SetMethod: IMethodSymbol { IsInitOnly: false } setMethod } property when compilation.IsSymbolAccessibleWithin(setMethod, callingType, ownerType):
					if (!IsKnownAtRunTime(setMethod, property.GetMethod))
					{
						accessibility = SetterAccessibility.OnlyKnownToCompiler;
					}

					break;
				case IFieldSymbol { IsReadOnly: false, IsConst: false } field when compilation.IsSymbolAccessibleWithin(field, callingType, ownerType):
					break;
				default:
					return SetterAccessibility.Inaccessible;
			}

			// A struct owner is a copy that is written back into its own owner, so that setter counts too
			if (!ownerType.IsValueType)
			{
				break;
			}
		}

		return accessibility;
	}

	// The same rule as ExpressionPathHelpers.IsWritable in the library
	static bool IsKnownAtRunTime(IMethodSymbol setMethod, IMethodSymbol? getMethod) =>
		setMethod.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal
		|| setMethod.DeclaredAccessibility == getMethod?.DeclaredAccessibility;
}