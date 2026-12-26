using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Finds the statements that build the UI: those that set or change Content, and everything they need, until nothing is missing</summary>
/// <remarks>The question for every statement: would the page look and behave as if it had been opened again?</remarks>
sealed class UiStatements
{
	readonly IReadOnlyList<StatementFacts> statements;
	readonly CodeSymbols symbols;
	readonly ObjectReferenceFinder references;
	readonly KeptValues keptValues;
	readonly ImmutableArray<string> placesOfBaseClass;

	readonly HashSet<StatementFacts> copied = [];
	readonly HashSet<ISymbol> usedValues = new(SymbolEqualityComparer.Default);
	readonly HashSet<string> readPlaces = [];

	// Everything that the copy creates again, and the views among it
	readonly HashSet<string> copiedPlaces = [ObjectReference.Content];
	readonly HashSet<string> copiedViews = [ObjectReference.Content];

	/// <param name="statements">What runs when the page is created, in this order</param>
	/// <param name="placesOfBaseClass">The members that the rebuild of the base class creates again</param>
	public UiStatements(IReadOnlyList<StatementFacts> statements, ImmutableArray<string> placesOfBaseClass, CodeSymbols symbols, ObjectReferenceFinder references, KeptValues keptValues)
	{
		this.statements = statements;
		this.symbols = symbols;
		this.references = references;
		this.keptValues = keptValues;
		this.placesOfBaseClass = placesOfBaseClass;
		copiedPlaces.UnionWith(placesOfBaseClass);
		copiedViews.UnionWith(copiedPlaces);

		FindStatements();
	}

	public IEnumerable<StatementFacts> Copied => statements.Where(copied.Contains);

	public IEnumerable<StatementFacts> NotCopied => statements.Where(statement => !copied.Contains(statement));

	/// <summary>Content, and the fields and properties that hold another object after the copy ran. A number or text that it assigns again is still the same</summary>
	public IEnumerable<string> ReplacedMembers => Copied.SelectMany(static statement => statement.Assignments)
		.Where(HoldsNewObject)
		.Select(static assignment => assignment.Place)
		.Where(static place => place.StartsWith($"{ObjectReference.Page}.", StringComparison.Ordinal))
		.Concat(placesOfBaseClass)
		.Append(ObjectReference.Content);

	/// <summary>Whether the copy creates the object again, or an object that it is reached through</summary>
	public bool IsCopied(ObjectReference reference) => reference.Places.Any(copiedPlaces.Contains);

	public bool IsCopiedView(ObjectReference reference) => reference.Places.Any(copiedViews.Contains);

	/// <summary>The first local view of the copy that the lambda uses. After a rebuild it would still use the old view</summary>
	public (ISymbol Local, IdentifierNameSyntax Use)? FindCopiedLocalView(LaterCode code)
	{
		var uses = code.Locals.Where(local => local.Key is ILocalSymbol view && HoldsCopiedView(view)).OrderBy(static local => local.Value.SpanStart).ToList();

		return uses.Count is 0 ? null : (uses[0].Key, uses[0].Value);
	}

	// var list = _list; is another name for a view that the copy creates again
	bool HoldsCopiedView(ILocalSymbol local) => copiedViews.Contains(references.GetPlace(local)) || (symbols.GetKind(local) is ValueKind.View && IsCopiedView(references.Find(local)));

	/// <summary>Whether the old handler only changes old views, so that it does no harm next to the new one</summary>
	public bool OnlyChangesCopiedObjects(LaterCode code) => code.Changes.All(change => change.Target.IsNew || change.Kind is ChangeKind.CallsForResult || IsCopied(change.Target));

	/// <summary>Whether the copy can't declare the local again, because other code uses the same object</summary>
	public bool NeedsMember(ILocalSymbol local) => !IsDeclaredByCopy(local) || IsSharedState(local);

	void FindStatements()
	{
		bool hasNewStatement;
		do
		{
			hasNewStatement = false;
			foreach (var statement in statements)
			{
				if (!copied.Contains(statement) && MustRunAgain(statement))
				{
					copied.Add(statement);
					hasNewStatement = true;
				}

				if (copied.Contains(statement))
				{
					// A later statement can turn a view that this one uses into a copied view
					hasNewStatement |= AddWhatItCreates(statement);
				}
			}
		}
		while (hasNewStatement || CopyStateThatOnlyTheUiUses());
	}

	bool MustRunAgain(StatementFacts statement) =>
		statement.SetsContent
		|| DeclaresUsedLocal(statement)
		|| ChangesCopiedObject(statement)
		|| CreatesMemberThatUiReads(statement)
		|| GivesCopiedViewAway(statement)
		|| UpdatesCopiedViewLater(statement)
		|| CanEndConstructorBeforeUi(statement);

	bool AddWhatItCreates(StatementFacts statement)
	{
		var count = copiedPlaces.Count + copiedViews.Count + usedValues.Count + readPlaces.Count;
		usedValues.UnionWith(statement.UsedValues.Keys);
		readPlaces.UnionWith(statement.ReadPlaces);

		// var binding = new Binding(nameof(Slider.Value), source: slider); belongs to the slider
		var holdsCopiedView = GivesCopiedViewAway(statement);
		foreach (var local in statement.DeclaredLocals.OfType<ILocalSymbol>())
		{
			AddPlace(references.GetPlace(local), symbols.GetKind(local), holdsCopiedView);
		}

		foreach (var assignment in statement.Assignments.Where(assignment => IsCreatedByCopy(assignment, statement)))
		{
			AddPlace(assignment.Place, assignment.Kind, holdsCopiedView: false);
		}

		return copiedPlaces.Count + copiedViews.Count + usedValues.Count + readPlaces.Count != count;
	}

	void AddPlace(string place, ValueKind kind, bool holdsCopiedView)
	{
		copiedPlaces.Add(place);
		if (kind is ValueKind.View || (holdsCopiedView && kind is not ValueKind.Value))
		{
			copiedViews.Add(place);
		}
	}

	bool DeclaresUsedLocal(StatementFacts statement) => statement.DeclaredLocals.Any(local => usedValues.Contains(local) && CanBeDeclaredAgain(local));

	bool CanBeDeclaredAgain(ISymbol local) => local is not ILocalSymbol state || !IsState(state);

	// A view model, or a number that a handler counts up
	bool IsState(ILocalSymbol local) => symbols.GetKind(local) switch
	{
		ValueKind.State => !references.IsOtherName(local),
		ValueKind.Value => keptValues.IsChangedLater(local),
		_ => false
	};

	bool ChangesCopiedObject(StatementFacts statement) =>
		statement.Changes.Any(change => IsCopied(change.Target))
		|| statement.Assignments.Any(assignment => assignment.Target is ILocalSymbol && copiedPlaces.Contains(assignment.Place));

	bool CreatesMemberThatUiReads(StatementFacts statement) => statement.Assignments.Any(assignment => readPlaces.Contains(assignment.Place) && IsCreatedByCopy(assignment, statement));

	bool HoldsNewObject(Assignment assignment) => assignment.Kind switch
	{
		ValueKind.View or ValueKind.Template => assignment.Value is null || !IsNullOrGivenToPage(assignment.Value),
		// A method that builds the UI can also create the collection that OnAppearing fills
		ValueKind.State => assignment.Value is ExpressionSyntax value && StatementReader.CreatesObject(value),
		_ => false
	};

	bool IsCreatedByCopy(Assignment assignment, StatementFacts statement) => assignment.Kind switch
	{
		ValueKind.View or ValueKind.Template => HoldsNewObject(assignment),
		// An edit can change readonly double spacing = 10;
		ValueKind.Value => statement.Constructor is null && assignment is { Target: IFieldSymbol { IsReadOnly: true }, Value: ExpressionSyntax value } && IsSameEachTime(value),
		_ => false
	};

	// A view that the page gets from other code stays the same view
	bool IsNullOrGivenToPage(ExpressionSyntax value) => ObjectReferenceFinder.GetInnerExpression(value) switch
	{
		BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.CoalesceExpression) && binary.Right is ThrowExpressionSyntax => IsNullOrGivenToPage(binary.Left),
		SimpleNameSyntax or MemberAccessExpressionSyntax => symbols.GetSymbol(ObjectReferenceFinder.GetInnerExpression(value)) is { IsStatic: true } or IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } },
		var inner => inner.IsKind(SyntaxKind.NullLiteralExpression)
	};

	bool IsSameEachTime(ExpressionSyntax value) => value.DescendantNodesAndSelf(static node => node is not AnonymousFunctionExpressionSyntax)
		.All(node => node is not InvocationExpressionSyntax && (node is not IdentifierNameSyntax || symbols.GetSymbol(node) is not (IParameterSymbol or ILocalSymbol)));

	bool GivesCopiedViewAway(StatementFacts statement) => statement.GivenValues.Any(value =>
		(value.Kind is ValueKind.View && IsCopied(value.Reference))
		|| (value.Reference.Places is [var place, ..] && copiedViews.Contains(place)));

	// SizeChanged += (_, _) => grid.IsVisible = Width > 300;  vm.ShowStatus = text => label.Text = text;
	bool UpdatesCopiedViewLater(StatementFacts statement) => statement.Changes.Any(change =>
		change is { Handler: LaterCode handler, Kind: ChangeKind.Subscribes or ChangeKind.SetsValue }
		&& FindCopiedLocalView(handler) is not null
		&& (change.Kind is ChangeKind.SetsValue || OnlyChangesCopiedObjects(handler)));

	bool CanEndConstructorBeforeUi(StatementFacts statement) =>
		statement.HasReturn && statements.SkipWhile(other => other != statement).Any(later => later.Constructor == statement.Constructor && copied.Contains(later));

	bool CopyStateThatOnlyTheUiUses()
	{
		var declaration = NotCopied.FirstOrDefault(statement => statement.DeclaredLocals.OfType<ILocalSymbol>()
			.Any(local => usedValues.Contains(local) && keptValues.FindMember(local) is null && !IsSharedState(local)));

		return declaration is not null && copied.Add(declaration);
	}

	bool IsDeclaredByCopy(ILocalSymbol local) => symbols.GetDeclarations<SyntaxNode>([local])
		.Any(declaration => copied.Any(statement => statement.Node.SyntaxTree == declaration.SyntaxTree && statement.Node.Span.Contains(declaration.Span)));

	bool IsSharedState(ILocalSymbol local) => IsState(local) && NotCopied.Any(statement => UsesOutsideUi(statement, local));

	// items.Add("a"); belongs to items, wherever items goes
	bool UsesOutsideUi(StatementFacts statement, ILocalSymbol state)
	{
		var place = references.GetPlace(state);

		return statement.UsedValues.ContainsKey(state)
			&& !statement.DeclaredLocals.Contains(state)
			&& (statement.Changes.Count is 0
				|| !statement.Changes.All(change => change.Target.IsNew || change.Target.Places.Contains(place))
				|| statement.GivenValues.Any(value => value.Reference.Places.Contains(place))
				|| statement.LaterCode.Any(code => code.Locals.ContainsKey(state)));
	}
}