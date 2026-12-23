using System.Linq.Expressions;

namespace CommunityToolkit.Maui.Markup;

// An expression node, so that the getter travels through the public methods unchanged and still compiles to the app's own body.
abstract class GeneratedGetterBody(Expression body, Type type) : Expression
{
	public Expression Body { get; } = body;

	public override ExpressionType NodeType => ExpressionType.Extension;

	public override Type Type => type;

	public override bool CanReduce => true;

	public override Expression Reduce() => Body;
}

sealed class GeneratedGetterBody<TBindingContext, TSource>(Expression body, GeneratedGetter<TBindingContext, TSource> generatedGetter) : GeneratedGetterBody(body, typeof(TSource))
{
	public GeneratedGetter<TBindingContext, TSource> GeneratedGetter { get; } = generatedGetter;
}