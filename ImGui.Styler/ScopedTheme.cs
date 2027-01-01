// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Styler;

using System.Collections.Concurrent;
using System.Numerics;
using Hexa.NET.ImGui;
using ktsu.ScopedAction;
using ktsu.ThemeProvider;

/// <summary>
/// Represents a scoped action that applies a complete semantic theme to ImGui elements.
/// This provides semantic theme-based styling that automatically reverts when disposed.
/// </summary>
public class ScopedTheme : ScopedAction
{
	/// <summary>
	/// Cache for storing computed color mappings per theme to avoid repeated computation.
	/// </summary>
	private static readonly ConcurrentDictionary<string, (ImGuiCol ImGuiCol, Vector4 Color)[]> colorMappingCache = new();

	/// <summary>
	/// Initializes a new instance of the <see cref="ScopedTheme"/> class.
	/// </summary>
	/// <param name="theme">The semantic theme to apply.</param>
	public ScopedTheme(ISemanticTheme theme)
	{
		int numStyles = PushThemeColors(theme);
		OnClose = () => ImGui.PopStyleColor(numStyles);
	}

	/// <summary>
	/// Clears the color mapping cache. This can be useful if themes have been modified
	/// or to free memory if many different themes have been used.
	/// </summary>
	public static void ClearCache() => colorMappingCache.Clear();

	/// <summary>
	/// Applies the theme's mapped colors to the ImGui style stack and reports how many were pushed.
	/// Shared by the class-based and allocation-free paths so the two can never drift apart.
	/// </summary>
	/// <param name="theme">The semantic theme to apply.</param>
	/// <returns>The number of style colors pushed.</returns>
	internal static int PushThemeColors(ISemanticTheme theme)
	{
		Ensure.NotNull(theme);

		// Create a cache key based on the theme type name (assumes one theme per type)
		string cacheKey = theme.GetType().FullName ?? theme.GetType().Name;

		// Get the color mapping from cache or compute it. The mapping is materialised once per theme
		// type as an array so the push loop below never allocates: enumerating the cached
		// IReadOnlyDictionary would box its enumerator on every scope, and a GetOrAdd factory lambda
		// would allocate a closure on every call.
		if (!colorMappingCache.TryGetValue(cacheKey, out (ImGuiCol ImGuiCol, Vector4 Color)[]? colorMapping))
		{
			IReadOnlyDictionary<ImGuiCol, Vector4> computed = Theme.GetColorMapping(theme);
			colorMapping = new (ImGuiCol ImGuiCol, Vector4 Color)[computed.Count];
			int index = 0;
			foreach ((ImGuiCol imguiCol, Vector4 color) in computed)
			{
				colorMapping[index++] = (imguiCol, color);
			}

			colorMappingCache[cacheKey] = colorMapping;
		}

		int numStyles = 0;

		// Apply all mapped colors
		foreach ((ImGuiCol imguiCol, Vector4 color) in colorMapping)
		{
			ImGui.PushStyleColor(imguiCol, color);
			++numStyles;
		}

		return numStyles;
	}

	/// <summary>
	/// Pushes the theme's colors and returns an allocation-free scope that pops them on dispose (#816).
	/// Unlike the <see cref="ScopedTheme(ISemanticTheme)"/> constructor, this never allocates on the
	/// managed heap for the scope itself; the color-mapping cache lookup still runs as it does there.
	/// </summary>
	/// <param name="theme">The semantic theme to apply.</param>
	/// <returns>A <see cref="ScopedThemeRef"/> whose <c>Dispose</c> pops the colors.</returns>
	public static ScopedThemeRef Push(ISemanticTheme theme) => new(theme);
}

/// <summary>
/// A stack-only, allocation-free scoped theme (#816). The theme's colors are pushed when the scope is
/// created and popped when it is disposed; a <c>default</c> value is a no-op.
/// </summary>
/// <remarks>
/// Copying the scope and disposing both copies pops twice — use each scope exactly once, as a
/// <c>using</c> variable.
/// </remarks>
public readonly ref struct ScopedThemeRef
{
	private readonly bool _pushed;
	private readonly int _count;

	internal ScopedThemeRef(ISemanticTheme theme)
	{
		_count = ScopedTheme.PushThemeColors(theme);
		_pushed = true;
	}

	/// <summary>
	/// Pops the style colors if this scope pushed them.
	/// </summary>
	public void Dispose()
	{
		if (_pushed)
		{
			ImGui.PopStyleColor(_count);
		}
	}
}
