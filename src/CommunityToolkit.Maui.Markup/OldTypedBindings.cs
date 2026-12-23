using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.SourceGenerators;

namespace CommunityToolkit.Maui.Markup;

// The signatures of earlier releases, so apps built for them keep running and a getter without a parameter type keeps compiling.
// The lower priority hands every other call to the method whose source is a BindingSource.
// C# 12 ignores the priority, so source is required here: a call without one must have only one method to bind.
public static partial class TypedBindingExtensions
{
	const string obsoletionUrlFormat = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/obsoletions#{0}";

	// An omitted [Optional] object argument arrives as Missing, and DefaultParameterValue(null) doesn't compile on a generic parameter.
	static TParam? DefaultIfMissing<TParam>(TParam? converterParameter) => converterParameter is Missing ? default : converterParameter;

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext>(
		this TBindable bindable,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional] BindingMode mode,
		TCommandBindingContext? source)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext>(
			bindable: bindable,
			getter: getter,
			setter: setter,
			mode: mode,
			source: source);

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			bindable: bindable,
			getter: getter,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource);

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional] BindingMode commandBindingMode,
		[Optional] Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter,
		[Optional] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		[Optional] BindingMode parameterBindingMode,
		TParameterBindingContext? parameterSource)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			bindable: bindable,
			getter: getter,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional] Action<TBindingContext, TSource?>? setter,
		[Optional] BindingMode mode,
		[Optional] string? stringFormat,
		TBindingContext? source)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			stringFormat: stringFormat,
			source: source);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional] Action<TBindingContext, TSource?>? setter,
		[Optional] BindingMode mode,
		[Optional] Func<TSource?, TDest>? convert,
		[Optional] Func<TDest?, TSource>? convertBack,
		[Optional] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			convert: convert,
			convertBack: convertBack,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional] Action<TBindingContext, TSource?>? setter,
		[Optional] BindingMode mode,
		[Optional] IValueConverter? converter,
		[Optional] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			converter: converter,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional] Action<TBindingContext, TSource?>? setter,
		[Optional] BindingMode mode,
		[Optional] IValueConverter? converter,
		[Optional] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			converter: converter,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional] Action<TBindingContext, TSource?>? setter,
		[Optional] BindingMode mode,
		[Optional] Func<TSource?, TParam?, TDest>? convert,
		[Optional] Func<TDest?, TParam?, TSource>? convertBack,
		[Optional] TParam? converterParameter,
		[Optional] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			convert: convert,
			convertBack: convertBack,
			converterParameter: DefaultIfMissing(converterParameter),
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional] Action<TBindingContext, TSource?>? setter,
		[Optional] BindingMode mode,
		[Optional] IValueConverter? converter,
		[Optional] TParam? converterParameter,
		[Optional] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			converter: converter,
			converterParameter: DefaultIfMissing(converterParameter),
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext>(
		this TBindable bindable,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional] BindingMode mode,
		TCommandBindingContext? source)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext>(
			bindable: bindable,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			source: source);

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		TParameterBindingContext? parameterSource = default,
		BindingMode parameterBindingMode = BindingMode.Default)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			bindable: bindable,
			getter: getter,
			handlers: handlers,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterSource: parameterSource,
			parameterBindingMode: parameterBindingMode);

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional] BindingMode commandBindingMode,
		[Optional] Func<TParameterBindingContext, TParameterSource>? parameterGetter,
		[Optional] (Func<TParameterBindingContext, object?>, string)[]? parameterHandlers,
		[Optional] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		TParameterBindingContext? parameterSource,
		BindingMode parameterBindingMode = BindingMode.Default)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			bindable: bindable,
			getter: getter,
			handlers: handlers,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterSource: parameterSource,
			parameterBindingMode: parameterBindingMode);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional] Action<TBindingContext, TSource?>? setter,
		[Optional] BindingMode mode,
		[Optional] string? stringFormat,
		TBindingContext? source)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			stringFormat: stringFormat,
			source: source);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional] Action<TBindingContext, TSource?>? setter,
		[Optional] BindingMode mode,
		[Optional] Func<TSource?, TDest>? convert,
		[Optional] Func<TDest?, TSource>? convertBack,
		[Optional] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			convert: convert,
			convertBack: convertBack,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional] Action<TBindingContext, TSource?>? setter,
		[Optional] BindingMode mode,
		[Optional] Func<TSource?, TParam?, TDest>? convert,
		[Optional] Func<TDest?, TParam?, TSource>? convertBack,
		[Optional] TParam? converterParameter,
		[Optional] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			convert: convert,
			convertBack: convertBack,
			converterParameter: DefaultIfMissing(converterParameter),
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional] Action<TBindingContext, TSource?>? setter,
		[Optional] BindingMode mode,
		[Optional] IValueConverter? converter,
		[Optional] TParam? converterParameter,
		[Optional] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			converter: converter,
			converterParameter: DefaultIfMissing(converterParameter),
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);
}

public static partial class TypedGesturesExtensions
{
	const string obsoletionUrlFormat = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/obsoletions#{0}";

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode mode = BindingMode.Default,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			source: source,
			mode: mode,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional] BindingMode commandBindingMode,
		[Optional] Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter,
		[Optional] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		[Optional] BindingMode parameterBindingMode,
		TParameterBindingContext? parameterSource,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode mode = BindingMode.Default,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			source: source,
			mode: mode,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional] BindingMode commandBindingMode,
		[Optional] Func<TParameterBindingContext, TParameterSource>? parameterGetter,
		[Optional] (Func<TParameterBindingContext, object?>, string)[]? parameterHandlers,
		[Optional] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		[Optional] BindingMode parameterBindingMode,
		TParameterBindingContext? parameterSource,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode mode = BindingMode.Default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			source: source,
			mode: mode,
			numberOfTapsRequired: numberOfTapsRequired);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			numberOfTapsRequired: numberOfTapsRequired);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional] BindingMode commandBindingMode,
		[Optional] Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter,
		[Optional] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		[Optional] BindingMode parameterBindingMode,
		TParameterBindingContext? parameterSource,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			numberOfTapsRequired: numberOfTapsRequired);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode mode = BindingMode.Default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			source: source,
			mode: mode,
			numberOfTapsRequired: numberOfTapsRequired);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			numberOfTapsRequired: numberOfTapsRequired);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional] BindingMode commandBindingMode,
		[Optional] Func<TParameterBindingContext, TParameterSource>? parameterGetter,
		[Optional] (Func<TParameterBindingContext, object?>, string)[]? parameterHandlers,
		[Optional] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		[Optional] BindingMode parameterBindingMode,
		TParameterBindingContext? parameterSource,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			numberOfTapsRequired: numberOfTapsRequired);
}