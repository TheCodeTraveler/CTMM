using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Reads the compiled code of .NET MAUI's Android, iOS, Mac Catalyst and Windows handlers, which this project can't run, from the NuGet package.</summary>
static class MauiPlatformCode
{
	static readonly string packageFolder = typeof(MauiPlatformCode).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(static metadata => metadata.Key is "MauiControlsPackage").Value!;

	/// <summary>Finds the methods that only this platform has and that use one of these members of <c>Shell</c> or <c>ShellAppearance</c>.</summary>
	/// <param name="platform">The platform's name in the package, such as <c>android</c>.</param>
	/// <param name="memberNames">The compiled names, such as <c>get_FlyoutWidth</c>.</param>
	public static IEnumerable<string> FindReaders(string platform, IReadOnlyCollection<string> memberNames)
	{
		var folders = Directory.GetDirectories(Path.Combine(packageFolder, "lib"));
		var platformFolder = folders.Where(folder => Path.GetFileName(folder).Contains($"-{platform}", StringComparison.Ordinal)).Order(StringComparer.Ordinal).First();
		var sharedFolder = folders.Single(folder => string.Equals(Path.GetFileName(folder), Path.GetFileName(platformFolder).Split('-')[0], StringComparison.Ordinal));

		return FindReadersInFolder(platformFolder, memberNames).Except(FindReadersInFolder(sharedFolder, memberNames)).Order(StringComparer.Ordinal);
	}

	static List<string> FindReadersInFolder(string folder, IReadOnlyCollection<string> memberNames)
	{
		using var assembly = new PEReader(File.OpenRead(Path.Combine(folder, "Microsoft.Maui.Controls.dll")));
		var metadata = assembly.GetMetadataReader();
		var methods = metadata.MethodDefinitions.Select(handle => (Handle: (EntityHandle)handle, Method: metadata.GetMethodDefinition(handle))).ToList();
		var members = methods.Select(method => (method.Handle, TypeName: GetTypeName(method.Method.GetDeclaringType()), Name: metadata.GetString(method.Method.Name)))
			.Concat(metadata.FieldDefinitions.Select(handle => (Handle: (EntityHandle)handle, Field: metadata.GetFieldDefinition(handle))).Select(field => (field.Handle, TypeName: GetTypeName(field.Field.GetDeclaringType()), Name: metadata.GetString(field.Field.Name))))
			.Where(member => member.TypeName is "Shell" or "ShellAppearance" && memberNames.Contains(member.Name))
			.Select(member => (Instructions: GetInstructions(member.Handle), Name: $"{member.TypeName}.{member.Name.Replace("get_", "", StringComparison.Ordinal)}"))
			.ToList();

		return
		[
			.. from method in methods
			   where method.Method.RelativeVirtualAddress is not 0
			   let code = assembly.GetMethodBody(method.Method.RelativeVirtualAddress).GetILBytes()
			   from member in members
			   where member.Instructions.Any(instruction => code.AsSpan().IndexOf(instruction) >= 0)
			   select $"{GetTypeName(method.Method.GetDeclaringType())}.{metadata.GetString(method.Method.Name).Split('.')[^1]} reads {member.Name}"
		];

		string GetTypeName(TypeDefinitionHandle type) => metadata.GetString(metadata.GetTypeDefinition(type).Name);

		// call, callvirt and ldsfld, each followed by the member's number
		static byte[][] GetInstructions(EntityHandle member)
		{
			var token = new byte[sizeof(int)];
			BinaryPrimitives.WriteInt32LittleEndian(token, MetadataTokens.GetToken(member));

			return [[0x28, .. token], [0x6F, .. token], [0x7E, .. token]];
		}
	}
}