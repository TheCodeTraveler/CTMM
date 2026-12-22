using System.CodeDom.Compiler;
using System.Reflection;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// The methods that Markup's build generates from MarkupSetters.cs, found in the DLL so that a new row is tested too
class GeneratedMethodTests : BaseMarkupTestFixture
{
	// The methods that don't have the name of the property they set
	static readonly Dictionary<string, string> renamedProperties = new(StringComparer.Ordinal)
	{
		["Height"] = nameof(VisualElement.HeightRequest),
		["Width"] = nameof(VisualElement.WidthRequest),
		["MinHeight"] = nameof(VisualElement.MinimumHeightRequest),
		["MinWidth"] = nameof(VisualElement.MinimumWidthRequest)
	};

	static IEnumerable<TestCaseData> GeneratedSetters => GetGeneratedSetters().Select(static method =>
		new TestCaseData(method).SetArgDisplayNames(method.DeclaringType!.Name, method.Name, $"{method.GetParameters().Length - 1}"));

	[Test]
	public void EveryRow_GeneratesAMethod()
	{
		// Act
		var setters = GetGeneratedSetters();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			// 33 rows, and one method that sets a command with its parameter
			Assert.That(setters, Has.Count.EqualTo(34));
			Assert.That(setters.Count(static method => method.DeclaringType == typeof(VisualElementExtensions)), Is.EqualTo(22));
			Assert.That(setters.Count(static method => method.DeclaringType == typeof(ViewExtensions)), Is.EqualTo(1));
			Assert.That(setters.Count(static method => method.DeclaringType == typeof(ItemsViewExtensions)), Is.EqualTo(11));
		}
	}

	[Test]
	public void Rows_AreNotInTheAssembly()
	{
		// Act
		var attributes = typeof(VisualElementExtensions).Assembly.GetCustomAttributesData();

		// Assert
		Assert.That(attributes.Where(static attribute => attribute.AttributeType.Name.StartsWith("Markup", StringComparison.Ordinal)), Is.Empty);
	}

	[TestCaseSource(nameof(GeneratedSetters))]
	public void EveryGeneratedSetter_SetsItsProperty(MethodInfo setter)
	{
		// Arrange
		var element = CreateElement(setter);
		var properties = setter.GetParameters()
			.Skip(1)
			.Select(parameter => element.GetType().GetProperty(GetPropertyName(setter, parameter))!)
			.ToList();
		var values = properties.Select(property => CreateNewValue(property.PropertyType, property.GetValue(element))).ToArray();

		// Act
		setter.MakeGenericMethod(element.GetType()).Invoke(null, [element, .. values]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			for (var i = 0; i < properties.Count; i++)
			{
				Assert.That(properties[i].GetValue(element), Is.EqualTo(values[i]), properties[i].Name);
			}
		}
	}

	[TestCaseSource(nameof(GeneratedSetters))]
	public void EveryGeneratedSetter_ReturnsTheDerivedType(MethodInfo setter)
	{
		// Arrange
		var element = CreateElement(setter);
		var method = setter.MakeGenericMethod(element.GetType());
		var arguments = setter.GetParameters().Skip(1).Select(parameter => CreateNewValue(parameter.ParameterType, null));

		// Act
		var result = method.Invoke(null, [element, .. arguments]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(method.ReturnType, Is.EqualTo(element.GetType()));
			Assert.That(result, Is.SameAs(element));
		}
	}

	[Test]
	public void RemainingItemsThresholdReachedCommand_SetsTheParameterFirst()
	{
		// Arrange
		var collectionView = new CollectionView();
		var changedProperties = new List<string?>();
		collectionView.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

		// Act
		collectionView.RemainingItemsThresholdReachedCommand(new Command(() => { }), "parameter");

		// Assert
		Assert.That(changedProperties, Is.EqualTo(new[] { nameof(ItemsView.RemainingItemsThresholdReachedCommandParameter), nameof(ItemsView.RemainingItemsThresholdReachedCommand) }));
	}

	static List<MethodInfo> GetGeneratedSetters() =>
	[
		.. typeof(VisualElementExtensions).Assembly.GetExportedTypes()
			.SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static method => method.GetCustomAttribute<GeneratedCodeAttribute>()?.Tool is "CommunityToolkit.Maui.Markup.SourceGenerators")
	];

	// A subclass of the constraint, to show that each method keeps the caller's type
	static BindableObject CreateElement(MethodInfo setter)
	{
		var constraint = setter.GetGenericArguments().Single().GetGenericParameterConstraints().Single();

		return constraint == typeof(ItemsView) ? new DerivedCollectionView() : new DerivedLabel();
	}

	static string GetPropertyName(MethodInfo setter, ParameterInfo parameter)
	{
		if (setter.GetParameters().Length > 2)
		{
			return parameter.Position is 1 ? setter.Name : $"{setter.Name}Parameter";
		}

		return renamedProperties.GetValueOrDefault(setter.Name, setter.Name);
	}

	// Any value that differs from the current one
	static object CreateNewValue(Type type, object? currentValue) => type switch
	{
		_ when type == typeof(bool) => currentValue is not true,
		_ when type == typeof(double) => 0.25,
		_ when type == typeof(int) => 7,
		_ when type.IsEnum => Enum.GetValues(type).Cast<object>().First(value => !value.Equals(currentValue)),
		_ when type == typeof(Thickness) => new Thickness(1, 2, 3, 4),
		_ when type == typeof(Color) => Colors.Red,
		_ when type == typeof(Brush) => new SolidColorBrush(Colors.Red),
		_ when type == typeof(Geometry) => new RectangleGeometry(),
		_ when type == typeof(DataTemplate) => new DataTemplate(),
		_ when type == typeof(System.Collections.IEnumerable) => new[] { 1 },
		_ when type == typeof(ICommand) => new Command(() => { }),
		_ when type == typeof(object) => new object(),
		_ => throw new NotSupportedException($"No value for {type}")
	};

	sealed class DerivedLabel : Label;

	sealed class DerivedCollectionView : CollectionView;
}
