using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

static class SetterAccess
{
	/// <summary>Whether the calling code can write what a lambda reads, although Markup finds no setter that it can use at run time, where the caller is unknown.</summary>
	/// <param name="path">The members that the lambda reads, from the binding context to the member that it returns.</param>
	/// <param name="callingType">The type around the call.</param>
	/// <param name="compilation">The app's compilation.</param>
	public static bool IsOnlyKnownToCompiler(IReadOnlyList<(ISymbol Member, ITypeSymbol OwnerType)> path, INamedTypeSymbol callingType, Compilation compilation)
	{
		var isOnlyKnownToCompiler = false;

		for (var index = path.Count - 1; index >= 0; index--)
		{
			var (member, ownerType) = path[index];
			if (!CanAssign(member, ownerType, callingType, compilation))
			{
				return false;
			}

			isOnlyKnownToCompiler |= member is IPropertySymbol { SetMethod: IMethodSymbol setMethod } property && !IsKnownAtRunTime(setMethod, property.GetMethod);

			// A struct owner is a copy that is written back into its own owner, so that setter counts too
			if (!ownerType.IsValueType)
			{
				break;
			}
		}

		return isOnlyKnownToCompiler;
	}

	/// <summary>Whether the code in a type, or anywhere in an assembly, can write the property or field.</summary>
	/// <param name="member">The property or field.</param>
	/// <param name="ownerType">The type of the expression that it is read from.</param>
	/// <param name="within">The type or assembly around the code.</param>
	/// <param name="compilation">The app's compilation.</param>
	internal static bool CanAssign(ISymbol member, ITypeSymbol? ownerType, ISymbol within, Compilation compilation) => member switch
	{
		IPropertySymbol { SetMethod: IMethodSymbol { IsInitOnly: false } setMethod } => compilation.IsSymbolAccessibleWithin(setMethod, within, ownerType),
		IFieldSymbol { IsReadOnly: false, IsConst: false } => compilation.IsSymbolAccessibleWithin(member, within, ownerType),
		_ => false
	};

	// The same rule as ExpressionPathHelpers.IsWritable in the library
	internal static bool IsKnownAtRunTime(IMethodSymbol setMethod, IMethodSymbol? getMethod) =>
		setMethod.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal
		|| setMethod.DeclaredAccessibility == getMethod?.DeclaredAccessibility
		|| getMethod?.DeclaredAccessibility is Accessibility.Private
		|| (getMethod?.DeclaredAccessibility is Accessibility.ProtectedAndInternal && setMethod.DeclaredAccessibility is Accessibility.Protected);
}