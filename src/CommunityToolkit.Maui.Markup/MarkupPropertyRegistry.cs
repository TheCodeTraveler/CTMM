using System.Collections.Concurrent;
using System.ComponentModel;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Used by generated code. Lets Markup's interface-based setters find a control's own property.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class MarkupPropertyRegistry
{
	static readonly ConcurrentDictionary<(Type ControlType, string PropertyName), BindableProperty> properties = new();

	/// <summary>Tells Markup's setters that <paramref name="property"/> is the <paramref name="propertyName"/> property of <paramref name="controlType"/> and its subclasses.</summary>
	/// <param name="controlType">The control that declares the property.</param>
	/// <param name="propertyName">The name of the property.</param>
	/// <param name="property">The bindable property.</param>
	/// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentException"><paramref name="propertyName"/> is empty.</exception>
	public static void Register(Type controlType, string propertyName, BindableProperty property)
	{
		ArgumentNullException.ThrowIfNull(controlType);
		ArgumentException.ThrowIfNullOrEmpty(propertyName);
		ArgumentNullException.ThrowIfNull(property);

		// Two assemblies of one app may register the same control, so the last one wins
		properties[(controlType, propertyName)] = property;
	}

	internal static BindableProperty? Find(BindableObject bindable, string propertyName)
	{
		// Only controls outside MAUI register, so the walk ends at the first MAUI type
		for (var type = bindable.GetType(); type is not null && type.Assembly != typeof(BindableObject).Assembly; type = type.BaseType)
		{
			if (properties.TryGetValue((type, propertyName), out var property))
			{
				return property;
			}
		}

		return null;
	}
}
