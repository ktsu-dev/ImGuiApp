// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests;

using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Tests that ImGuiApp's public surface names no type from the windowing library behind it, so a
/// consumer never needs a package reference to that library, and the library can be replaced
/// without breaking them.
/// </summary>
[TestClass]
public class PublicSurfaceTests
{
	private const BindingFlags VisibleMembers =
		BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

	[TestMethod]
	public void PublicSurface_NamesNoWindowingLibraryType()
	{
		List<string> leaks = [];

		foreach (Type type in typeof(ImGuiApp).Assembly.GetExportedTypes())
		{
			leaks.AddRange(LeaksOf(type));
		}

		Assert.AreEqual(0, leaks.Count, "Public members that name a windowing library type:" + Environment.NewLine + string.Join(Environment.NewLine, leaks));
	}

	[TestMethod]
	public void LayoutState_DefaultsToNormal()
	{
		ImGuiAppWindowState state = new();

		Assert.AreEqual(WindowLayoutState.Normal, state.LayoutState);
	}

	private static IEnumerable<string> LeaksOf(Type type)
	{
		if (type.BaseType is { } baseType && IsWindowingLibrary(baseType))
		{
			yield return $"{type.FullName} : {baseType.FullName}";
		}

		foreach (Type implemented in type.GetInterfaces().Where(IsWindowingLibrary))
		{
			yield return $"{type.FullName} : {implemented.FullName}";
		}

		foreach (MemberInfo member in type.GetMembers(VisibleMembers).Where(IsVisibleOutsideAssembly))
		{
			foreach (Type named in TypesNamedBy(member).Where(IsWindowingLibrary))
			{
				yield return $"{type.FullName}.{member.Name} -> {named.FullName}";
			}
		}
	}

	private static bool IsVisibleOutsideAssembly(MemberInfo member) => member switch
	{
		FieldInfo field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly,
		MethodBase method => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly,
		PropertyInfo property => property.GetAccessors(nonPublic: true).Any(IsVisibleOutsideAssembly),
		EventInfo @event => @event.AddMethod is { } add && IsVisibleOutsideAssembly(add),
		_ => false,
	};

	private static IEnumerable<Type> TypesNamedBy(MemberInfo member) => member switch
	{
		FieldInfo field => [field.FieldType],
		PropertyInfo property => [property.PropertyType],
		EventInfo @event => @event.EventHandlerType is { } handler ? [handler] : [],
		MethodInfo method => [method.ReturnType, .. method.GetParameters().Select(parameter => parameter.ParameterType)],
		ConstructorInfo constructor => constructor.GetParameters().Select(parameter => parameter.ParameterType),
		_ => [],
	};

	private static bool IsWindowingLibrary(Type type)
	{
		if (type.HasElementType && type.GetElementType() is { } element)
		{
			return IsWindowingLibrary(element);
		}

		if (type.IsGenericType && type.GetGenericArguments().Any(IsWindowingLibrary))
		{
			return true;
		}

		// SDL3 is the windowing library now. Silk.NET, the one before it, stays on the list so it
		// can't come back into the public surface unnoticed.
		string? ns = type.Namespace;
		return ns is not null && (ns.StartsWith("Hexa.NET.SDL", StringComparison.Ordinal) || ns.StartsWith("Silk.NET", StringComparison.Ordinal));
	}
}
