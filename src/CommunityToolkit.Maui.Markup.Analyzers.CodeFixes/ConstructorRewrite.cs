using System.Text;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Changes a constructor as text, so that everything it doesn't touch stays as the developer wrote it</summary>
sealed class ConstructorRewrite
{
	readonly SemanticModel model;
	readonly ConstructorDeclarationSyntax constructor;
	readonly ClassDeclarationSyntax declaration;
	readonly SourceChanges changes;
	readonly CancellationToken cancellationToken;
	readonly SourceText text;
	readonly string newLine;
	readonly string memberIndentation;
	readonly string indentationUnit;

	ConstructorRewrite(SemanticModel model, ConstructorDeclarationSyntax constructor, ClassDeclarationSyntax declaration, SourceChanges changes, CancellationToken cancellationToken)
	{
		this.model = model;
		this.constructor = constructor;
		this.declaration = declaration;
		this.changes = changes;
		this.cancellationToken = cancellationToken;

		text = constructor.SyntaxTree.GetText(cancellationToken);
		var firstLine = text.Lines[0];
		newLine = firstLine.EndIncludingLineBreak > firstLine.End ? text.ToString(TextSpan.FromBounds(firstLine.End, firstLine.EndIncludingLineBreak)) : "\n";

		memberIndentation = GetIndentation(constructor.SpanStart);
		var classIndentation = GetIndentation(declaration.SpanStart);
		indentationUnit = memberIndentation.Length > classIndentation.Length && memberIndentation.StartsWith(classIndentation, StringComparison.Ordinal)
			? memberIndentation.Substring(classIndentation.Length)
			: "\t";
	}

	static ConstructorRewrite? TryCreate(Compilation compilation, RebuildFailure failure, SourceChanges changes, CancellationToken cancellationToken)
	{
		if (failure.Constructor is not { Parent: ClassDeclarationSyntax declaration } constructor)
		{
			return null;
		}

#pragma warning disable RS1030 // A code fix, not an analyzer
		var model = compilation.GetSemanticModel(constructor.SyntaxTree);
#pragma warning restore RS1030

		return new(model, constructor, declaration, changes, cancellationToken);
	}

	public static bool TryKeepParameters(Compilation compilation, RebuildFailure failure, SourceChanges changes, CancellationToken cancellationToken)
	{
		if (TryCreate(compilation, failure, changes, cancellationToken) is not ConstructorRewrite rewrite
			|| failure.Symbols.Any(static value => value is not IParameterSymbol))
		{
			return false;
		}

		var parameters = failure.Symbols.OfType<IParameterSymbol>().OrderBy(static parameter => parameter.Ordinal).ToList();
		if (!rewrite.CanKeep(parameters))
		{
			return false;
		}

		var replacements = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
		foreach (var parameter in parameters)
		{
			replacements[parameter] = $"this.{Escape(parameter.Name)}";
		}

		// The local declarations that the statement needs can use the parameters too
		var replaced = GetStatements(failure).SelectMany(node => rewrite.FindReplacements(node, replacements)).ToList();

		rewrite.AddFields(parameters);
		rewrite.AddAssignments(parameters, replaced);
		return true;
	}

	public static bool TryMoveIntoMethod(Compilation compilation, RebuildFailure failure, SourceChanges changes, CancellationToken cancellationToken)
	{
		var statements = GetStatements(failure);
		var declarations = statements.Take(statements.Count - 1).ToList();
		if (TryCreate(compilation, failure, changes, cancellationToken) is not ConstructorRewrite rewrite
			|| statements.LastOrDefault() is not SyntaxNode statement
			|| declarations.Any(static declaration => declaration is not (LocalDeclarationStatementSyntax or LocalFunctionStatementSyntax))
			|| failure.Symbols.Concat(failure.KeptValues.Keys).Any(static value => value is not IParameterSymbol)
			// Moving such a line would break its #if or #region
			|| statements.Any(static node => node.GetLeadingTrivia().Any(static trivia => trivia.IsDirective)))
		{
			return false;
		}

		var parameters = failure.Symbols.OfType<IParameterSymbol>().OrderBy(static parameter => parameter.Ordinal).ToList();
		if (!rewrite.CanKeep(parameters))
		{
			return false;
		}

		var replacements = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
		foreach (var kept in failure.KeptValues)
		{
			replacements[kept.Key] = kept.Value;
		}

		foreach (var parameter in parameters)
		{
			replacements[parameter] = $"this.{Escape(parameter.Name)}";
		}

		rewrite.AddFields(parameters);
		rewrite.MoveIntoMethod(statement, declarations, parameters, replacements);
		return true;
	}

	// The declarations of fields and properties stay where they are
	static List<SyntaxNode> GetStatements(RebuildFailure failure) => [.. failure.CopiedNodes.Where(node => node.FirstAncestorOrSelf<ConstructorDeclarationSyntax>() == failure.Constructor)];

	// A field needs a free name, and one that is set at the start of the constructor would keep the old value of a parameter that changes
	bool CanKeep(List<IParameterSymbol> parameters) =>
		parameters.All(parameter => model.LookupSymbols(declaration.OpenBraceToken.Span.End, name: parameter.Name).IsEmpty && !IsWritten(parameter));

	bool IsWritten(IParameterSymbol parameter)
	{
		var dataFlow = constructor.Body is BlockSyntax body
			? model.AnalyzeDataFlow(body)
			: constructor.ExpressionBody is ArrowExpressionClauseSyntax arrow ? model.AnalyzeDataFlow(arrow.Expression) : null;

		return dataFlow is not { Succeeded: true } || dataFlow.WrittenInside.Contains(parameter, SymbolEqualityComparer.Default);
	}

	string GetFreeMethodName()
	{
		var position = constructor.Body?.CloseBraceToken.SpanStart ?? constructor.ExpressionBody?.Expression.SpanStart ?? constructor.SpanStart;
		var name = "Build";
		for (var number = 1; !model.LookupSymbols(position, name: name).IsEmpty; number++)
		{
			name = FormattableString.Invariant($"Build{number}");
		}

		return name;
	}

	void MoveIntoMethod(SyntaxNode statement, List<SyntaxNode> declarations, List<IParameterSymbol> parameters, Dictionary<ISymbol, string> replacements)
	{
		var name = GetFreeMethodName();
		var bodyIndentation = memberIndentation + indentationUnit;

		var expression = statement as ExpressionSyntax ?? (statement as ExpressionStatementSyntax)?.Expression;
		var content = expression is AssignmentExpressionSyntax assignment ? assignment.Right : null;
		var moved = content ?? statement;
		var call = content is null && statement is StatementSyntax ? $"{name}();" : $"{name}()";

		var returnType = "void";
		if (content is not null)
		{
			var typeInfo = model.GetTypeInfo(content, cancellationToken);
			var type = typeInfo.Type is { TypeKind: not TypeKind.Error, IsReferenceType: true, IsAnonymousType: false } contentType ? contentType : typeInfo.ConvertedType;
			returnType = type?.ToMinimalDisplayString(model, constructor.SpanStart, SymbolDisplayFormat.MinimallyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier)) ?? "object";
		}

		var method = new StringBuilder().Append(newLine).Append(newLine).Append(memberIndentation).Append($"{returnType} {name}()");

		if (declarations.Count is 0 && moved is ExpressionSyntax)
		{
			method.Append(" => ").Append(Move(moved, memberIndentation, replacements)).Append(';');
		}
		else
		{
			method.Append(newLine).Append(memberIndentation).Append('{').Append(newLine);
			foreach (var local in declarations)
			{
				method.Append(bodyIndentation).Append(Move(local, bodyIndentation, replacements)).Append(newLine);
			}

			method.Append(bodyIndentation);
			if (content is not null)
			{
				method.Append("return ").Append(Move(content, bodyIndentation, replacements)).Append(';');
			}
			else
			{
				method.Append(Move(statement, bodyIndentation, replacements));
				if (statement is ExpressionSyntax)
				{
					method.Append(';');
				}
			}

			method.Append(newLine).Append(memberIndentation).Append('}');
		}

		changes.Add(constructor.SyntaxTree, new TextSpan(constructor.Span.End, 0), method.ToString());

		foreach (var local in declarations)
		{
			changes.Add(local.SyntaxTree, local.FullSpan, "");
		}

		AddAssignments(parameters, [(moved.Span, call)]);
	}

	// The text of a node for its new place, with the comments above it
	string Move(SyntaxNode node, string indentation, Dictionary<ISymbol, string> replacements)
	{
		var comments = node is StatementSyntax && node.Parent == constructor.Body && node is LocalDeclarationStatementSyntax or LocalFunctionStatementSyntax
			? node.GetLeadingTrivia().ToFullString().TrimStart()
			: "";
		var start = node.SpanStart - comments.Length;
		var span = TextSpan.FromBounds(start, node.Span.End);
		var oldIndentation = GetIndentation(node.FirstAncestorOrSelf<StatementSyntax>()?.SpanStart ?? constructor.SpanStart);

		return Indent(span, FindReplacements(node, replacements), oldIndentation, indentation);
	}

	// Applies the replacements inside a span and gives its further lines the new indentation. The lines of a string keep theirs, because it is part of the text
	string Indent(TextSpan span, IEnumerable<(TextSpan Span, string Text)> replacements, string oldIndentation, string indentation)
	{
		var edits = replacements.Where(replacement => span.Contains(replacement.Span))
			.Select(static replacement => new TextChange(replacement.Span, replacement.Text))
			.ToList();

		var root = constructor.SyntaxTree.GetRoot(cancellationToken);
		foreach (var line in text.Lines.Where(line => line.Start > span.Start && line.Start < span.End))
		{
			var isInsideString = root.FindToken(line.Start).Parent?.AncestorsAndSelf()
				.Any(node => node is InterpolatedStringExpressionSyntax or LiteralExpressionSyntax && node.SpanStart < line.Start && node.Span.End > line.Start) is true;

			// A replacement can cover several lines, such as the content that a call replaces
			var isReplaced = edits.Any(edit => edit.Span.Contains(line.Start));

			if (!isInsideString && !isReplaced && text.ToString(line.Span).StartsWith(oldIndentation, StringComparison.Ordinal) && line.Span.Length > oldIndentation.Length)
			{
				edits.Add(new TextChange(new TextSpan(line.Start, oldIndentation.Length), indentation));
			}
		}

		var changed = text.WithChanges(edits.OrderBy(static edit => edit.Span.Start));
		return changed.ToString(new TextSpan(span.Start, span.Length + changed.Length - text.Length));
	}

	// The uses of the parameters. nameof keeps its text when the member has another name
	IEnumerable<(TextSpan Span, string Text)> FindReplacements(SyntaxNode node, Dictionary<ISymbol, string> replacements)
	{
		foreach (var name in node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
		{
			if (name.Parent is NameColonSyntax
				|| model.GetSymbolInfo(name, cancellationToken).Symbol is not IParameterSymbol parameter
				|| !replacements.TryGetValue(parameter, out var replacement))
			{
				continue;
			}

			if (name.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "nameof" } } nameofCall })
			{
				if (!string.Equals(replacement, $"this.{Escape(parameter.Name)}", StringComparison.Ordinal))
				{
					yield return (nameofCall.Span, SyntaxFactory.Literal(parameter.Name).Text);
				}

				continue;
			}

			yield return (name.Span, replacement);
		}
	}

	void AddFields(List<IParameterSymbol> parameters)
	{
		var fields = parameters
			.Select(parameter => (Name: Escape(parameter.Name), Type: constructor.ParameterList.Parameters.First(syntax => string.Equals(syntax.Identifier.ValueText, parameter.Name, StringComparison.Ordinal)).Type))
			.Select(field => $"{memberIndentation}readonly {field.Type} {field.Name};")
			.ToList();

		if (fields.Count is 0)
		{
			return;
		}

		var block = string.Join(newLine, fields);
		if (declaration.Members.OfType<FieldDeclarationSyntax>().LastOrDefault() is FieldDeclarationSyntax lastField)
		{
			changes.Add(declaration.SyntaxTree, new TextSpan(lastField.Span.End, 0), newLine + block);
		}
		else
		{
			changes.Add(declaration.SyntaxTree, new TextSpan(declaration.OpenBraceToken.Span.End, 0), newLine + block + newLine);
		}
	}

	// Stores the parameters at the start of the constructor, and applies the replacements to its body
	void AddAssignments(List<IParameterSymbol> parameters, List<(TextSpan Span, string Text)> replacements)
	{
		var assignments = parameters.Select(static parameter => $"this.{Escape(parameter.Name)} = {Escape(parameter.Name)};").ToList();
		var bodyIndentation = memberIndentation + indentationUnit;

		if (assignments.Count > 0 && constructor.ExpressionBody is ArrowExpressionClauseSyntax arrow)
		{
			// An expression body holds one expression, so it becomes a block
			var expression = Indent(arrow.Expression.Span, replacements, memberIndentation, bodyIndentation);
			var header = constructor.ParameterList.Span.End;
			if (constructor.Initializer is ConstructorInitializerSyntax initializer)
			{
				header = initializer.Span.End;
			}

			var block = new StringBuilder().Append(newLine).Append(memberIndentation).Append('{').Append(newLine);
			foreach (var line in assignments.Append($"{expression};"))
			{
				block.Append(bodyIndentation).Append(line).Append(newLine);
			}

			block.Append(memberIndentation).Append('}');
			changes.Add(constructor.SyntaxTree, TextSpan.FromBounds(header, constructor.SemicolonToken.Span.End), block.ToString());
			return;
		}

		foreach (var replacement in replacements)
		{
			changes.Add(constructor.SyntaxTree, replacement.Span, replacement.Text);
		}

		if (assignments.Count > 0 && constructor.Body is BlockSyntax body)
		{
			var isOneLine = body.Statements.Count > 0 && text.Lines.GetLineFromPosition(body.OpenBraceToken.SpanStart).LineNumber == text.Lines.GetLineFromPosition(body.Statements[0].SpanStart).LineNumber;
			var separator = isOneLine ? " " : newLine + bodyIndentation;

			changes.Add(constructor.SyntaxTree, new TextSpan(body.OpenBraceToken.Span.End, 0), string.Concat(assignments.Select(assignment => separator + assignment)));
		}
	}

	string GetIndentation(int position)
	{
		var line = text.Lines.GetLineFromPosition(position);
		var start = text.ToString(line.Span);

		return start.Substring(0, start.Length - start.TrimStart().Length);
	}

	static string Escape(string name) => SyntaxFacts.GetKeywordKind(name) is SyntaxKind.None ? name : $"@{name}";
}
