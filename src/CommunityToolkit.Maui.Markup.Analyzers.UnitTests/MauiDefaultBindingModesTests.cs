using System.Collections;
using System.Reflection;
using Microsoft.Maui.Controls;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class MauiDefaultBindingModesTests
{
	[TestCase(BindingMode.TwoWay)]
	[TestCase(BindingMode.OneWayToSource)]
	public void FieldsThatDefaultToTheMode_EveryBindablePropertyOfMauiAssemblies_ListsExactlyThoseAnAppCanBind(BindingMode mode)
	{
		// Arrange
		var fields = GetMauiAssemblies()
			.SelectMany(static assembly => assembly.GetExportedTypes())
			.Where(static type => !type.ContainsGenericParameters)
			.SelectMany(static type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static field => field.FieldType == typeof(BindableProperty));
		var table = mode is BindingMode.TwoWay ? MauiDefaultBindingModes.TwoWayFields : MauiDefaultBindingModes.OneWayToSourceFields;

		// Act
		var expected = fields
			.Where(field => (BindableProperty)field.GetValue(null)! is { IsReadOnly: false } property && property.DefaultBindingMode == mode)
			.Select(static field => $"{field.DeclaringType!.FullName}.{field.Name}")
			.Order(StringComparer.Ordinal)
			.ToList();

		// Assert
		Assert.That(table.Order(StringComparer.Ordinal), Is.EqualTo(expected), () => mode + Environment.NewLine + string.Join(Environment.NewLine, expected));
	}

	// The analyzer takes this from the property's setter, so the read-only properties need no table.
	[Test]
	public void PropertiesThatOnlyMauiCanSet_EveryBindablePropertyOfMauiAssemblies_AreOneWayToSourceByDefault()
	{
		// Arrange
		var properties = GetMauiAssemblies()
			.SelectMany(static assembly => assembly.GetExportedTypes())
			.Where(static type => !type.ContainsGenericParameters)
			.SelectMany(static type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static field => field.FieldType == typeof(BindableProperty))
			.Where(static field => field.DeclaringType!.GetMember(field.Name[..^"Property".Length], BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) is [PropertyInfo { SetMethod: null or { IsPublic: false } }])
			.ToList();

		// Act
		var otherModes = properties
			.Where(static field => ((BindableProperty)field.GetValue(null)!).DefaultBindingMode is not BindingMode.OneWayToSource)
			.Select(static field => $"{field.DeclaringType!.FullName}.{field.Name}");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(properties.Select(static field => field.Name), Does.Contain(nameof(VisualElement.WidthProperty)));
			Assert.That(otherModes, Is.Empty);
		});
	}

	[Test]
	public void TwoWayFields_AttachedPropertyDeclaredWithAnInterfaceOfTheMauiAssembly_IsListed()
	{
		// Arrange
		const string field = "Microsoft.Maui.Controls.RadioButtonGroup.SelectedValueProperty";

		// Act
		var declaringAssembly = RadioButtonGroup.SelectedValueProperty.DeclaringType.Assembly.GetName().Name;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(declaringAssembly, Is.EqualTo("Microsoft.Maui"));
			Assert.That(MauiDefaultBindingModes.TwoWayFields, Does.Contain(field));
		});
	}

	[Test]
	public void TwoWayDefaultProperties_EveryBuiltInDefaultProperty_AgreesWithItsDefaultBindingMode()
	{
		// Arrange
		var table = (IDictionary)typeof(DefaultBindableProperties)
			.GetNestedType("BuiltInDefaultProperties", BindingFlags.NonPublic)!
			.GetField("ByType", BindingFlags.Static | BindingFlags.NonPublic)!
			.GetValue(null)!;
		var expected = new Dictionary<string, string>(StringComparer.Ordinal);
		var resolved = new Dictionary<string, string>(StringComparer.Ordinal);

		// Act
		foreach (DictionaryEntry entry in table)
		{
			var type = (Type)entry.Key;
			var property = ((Func<BindableProperty>)entry.Value!)();
			if (property.DefaultBindingMode is BindingMode.TwoWay)
			{
				expected.Add(type.FullName!, property.PropertyName);
			}

			// The analyzer takes the closest type in its table, so a type with a reading default must not derive from one with a writing default.
			for (var current = type; current is not null; current = current.BaseType)
			{
				if (MauiDefaultBindingModes.TwoWayDefaultProperties.TryGetValue(current.FullName!, out var propertyName))
				{
					resolved.Add(type.FullName!, propertyName);
					break;
				}
			}
		}

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(resolved, Is.EquivalentTo(expected), () => string.Join(Environment.NewLine, expected.Select(static pair => $"{pair.Key} {pair.Value}")));
			Assert.That(MauiDefaultBindingModes.TwoWayDefaultProperties, Is.EquivalentTo(expected));
		});
	}

	static IEnumerable<Assembly> GetMauiAssemblies()
	{
		var assemblies = new Dictionary<string, Assembly>(StringComparer.Ordinal);
		var remaining = new Queue<Assembly>([typeof(TypedBindingExtensions).Assembly]);
		while (remaining.TryDequeue(out var assembly))
		{
			foreach (var reference in assembly.GetReferencedAssemblies())
			{
				if (reference.Name is string name
					&& (name is "Microsoft.Maui" || name.StartsWith("Microsoft.Maui.", StringComparison.Ordinal))
					&& !assemblies.ContainsKey(name))
				{
					var loaded = Assembly.Load(reference);
					assemblies.Add(name, loaded);
					remaining.Enqueue(loaded);
				}
			}
		}

		return assemblies.Values;
	}
}