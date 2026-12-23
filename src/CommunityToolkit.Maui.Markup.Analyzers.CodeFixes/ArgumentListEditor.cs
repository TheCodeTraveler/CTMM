using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Adds, changes and removes one argument, and keeps the comments and line breaks of the others.</summary>
static class ArgumentListEditor
{
	public static ArgumentListSyntax Replace(ArgumentListSyntax argumentList, ArgumentSyntax argument, ExpressionSyntax expression)
		=> argumentList.ReplaceNode(argument, argument.WithExpression(expression.WithTriviaFrom(argument.Expression)));

	/// <summary>Adds a named argument after the given one, or at the end.</summary>
	public static ArgumentListSyntax Insert(ArgumentListSyntax argumentList, ArgumentSyntax? after, string parameterName, ExpressionSyntax expression)
	{
		var arguments = argumentList.Arguments.ToList();
		var separators = argumentList.Arguments.GetSeparators().ToList();
		var index = after is null ? arguments.Count : arguments.IndexOf(after) + 1;
		// Parsed nodes have no elastic trivia, so the editor's formatter leaves the line's indentation as it is.
		var newArgument = SyntaxFactory.ParseArgumentList($"({parameterName}: {expression})").Arguments[0];

		var previous = arguments[index - 1];
		var tokenBeforePrevious = previous.GetFirstToken().GetPreviousToken();
		var isOnOwnLine = tokenBeforePrevious.TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia);

		var lineBreak = argumentList.SyntaxTree.GetRoot().DescendantTrivia().FirstOrDefault(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));
		if (lineBreak == default)
		{
			lineBreak = SyntaxFactory.LineFeed;
		}

		if (index < arguments.Count)
		{
			// The existing separator stays behind the previous argument, with its comment and line break.
			var startsLine = separators[index - 1].TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia);
			if (startsLine)
			{
				newArgument = newArgument.WithLeadingTrivia(GetIndentation(arguments[index]));
			}

			arguments.Insert(index, newArgument);
			separators.Insert(index, SyntaxFactory.Token(default, SyntaxKind.CommaToken, SyntaxFactory.TriviaList(startsLine ? lineBreak : SyntaxFactory.Space)));
		}
		else
		{
			// A comment after the last argument has to stay before the line break, and after the new comma.
			var trailing = previous.GetTrailingTrivia();
			var endsLine = trailing.Any(SyntaxKind.EndOfLineTrivia);
			var hasComment = HasComment(trailing);
			if (isOnOwnLine)
			{
				newArgument = newArgument.WithLeadingTrivia(GetIndentation(previous));
			}

			var commaTrivia = hasComment ? trailing : SyntaxFactory.TriviaList();
			if (isOnOwnLine && !commaTrivia.Any(SyntaxKind.EndOfLineTrivia))
			{
				commaTrivia = commaTrivia.Add(lineBreak);
			}
			else if (!commaTrivia.Any(SyntaxKind.EndOfLineTrivia) && (commaTrivia.Count is 0 || commaTrivia.Last().IsKind(SyntaxKind.MultiLineCommentTrivia)))
			{
				commaTrivia = commaTrivia.Add(SyntaxFactory.Space);
			}

			arguments[index - 1] = previous.WithTrailingTrivia();
			separators.Add(SyntaxFactory.Token(default, SyntaxKind.CommaToken, commaTrivia));
			arguments.Add(endsLine ? newArgument.WithTrailingTrivia(lineBreak) : newArgument);
		}

		return argumentList.WithArguments(SyntaxFactory.SeparatedList(arguments, separators));
	}

	/// <summary>Removes the argument, or passes null in its place when removing it would move other arguments or lose a comment.</summary>
	public static ArgumentListSyntax Remove(ArgumentListSyntax argumentList, ArgumentSyntax argument)
	{
		var arguments = argumentList.Arguments.ToList();
		var separators = argumentList.Arguments.GetSeparators().ToList();
		var index = arguments.IndexOf(argument);

		var isFollowedByPositionalArgument = arguments.Skip(index + 1).Any(static later => later.NameColon is null);
		var losesComment = HasComment(argument.DescendantTrivia())
			|| (index > 0 && HasComment(separators[index - 1].TrailingTrivia))
			|| (index < separators.Count && HasComment(separators[index].TrailingTrivia));

		if (isFollowedByPositionalArgument || losesComment || index is 0)
		{
			return Replace(argumentList, argument, SyntaxFactory.LiteralExpression(SyntaxKind.NullLiteralExpression));
		}

		arguments.RemoveAt(index);
		if (index == arguments.Count)
		{
			arguments[index - 1] = arguments[index - 1].WithTrailingTrivia(argument.GetTrailingTrivia());
			separators.RemoveAt(index - 1);
		}
		else
		{
			separators.RemoveAt(index);
		}

		return argumentList.WithArguments(SyntaxFactory.SeparatedList(arguments, separators));
	}

	// Only the last one: the lines of a comment above the argument have their own.
	static SyntaxTriviaList GetIndentation(ArgumentSyntax argument)
		=> SyntaxFactory.TriviaList(argument.GetLeadingTrivia().Reverse().Where(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia)).Take(1));

	static bool HasComment(IEnumerable<SyntaxTrivia> trivia)
		=> trivia.Any(static item => item.IsKind(SyntaxKind.SingleLineCommentTrivia) || item.IsKind(SyntaxKind.MultiLineCommentTrivia));
}