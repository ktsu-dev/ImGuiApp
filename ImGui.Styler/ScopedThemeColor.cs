// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Styler;

using Hexa.NET.ImGui;
using ktsu.ImGui.Color;
using ktsu.ScopedAction;

/// <summary>
/// Represents a scoped action that applies a theme color to ImGui elements.
/// This provides a simple color-based theming that automatically reverts when disposed.
/// </summary>
public class ScopedThemeColor : ScopedAction
{
	/// <summary>
	/// Initializes a new instance of the <see cref="ScopedThemeColor"/> class.
	/// </summary>
	/// <param name="baseColor">The base color to apply to the theme.</param>
	/// <param name="enabled">Whether the theme should be enabled or disabled.</param>
	public ScopedThemeColor(ImColor baseColor, bool enabled)
	{
		PushThemeColors(baseColor, enabled);
		OnClose = () => ImGui.PopStyleColor(ScopedThemeColorRef.ColorCount);
	}

	/// <summary>
	/// Pushes the theme colors and returns an allocation-free scope that pops them on dispose (#816).
	/// Unlike the <see cref="ScopedThemeColor(ImColor, bool)"/> constructor, this never allocates
	/// on the managed heap.
	/// </summary>
	/// <param name="baseColor">The base color to apply to the theme.</param>
	/// <param name="enabled">Whether the theme should be enabled or disabled.</param>
	/// <returns>A <see cref="ScopedThemeColorRef"/> whose <c>Dispose</c> pops the colors.</returns>
	public static ScopedThemeColorRef Push(ImColor baseColor, bool enabled = true) => new(baseColor, enabled);

	/// <summary>
	/// Simple color adjustments for basic theming: derives the theme's colors from the base and
	/// pushes them onto the ImGui style stack. Shared by the class-based and allocation-free paths
	/// so the two can never drift apart.
	/// </summary>
	/// <param name="baseColor">The base color to apply to the theme.</param>
	/// <param name="enabled">Whether the theme should be enabled or disabled.</param>
	internal static void PushThemeColors(ImColor baseColor, bool enabled)
	{
		ImColor primaryColor = enabled ? baseColor : baseColor.MultiplySaturation(0.3f);
		ImColor hoveredColor = primaryColor.MultiplyLightness(1.2f);
		ImColor activeColor = primaryColor.MultiplyLightness(0.8f);
		ImColor textColor = primaryColor.MostReadableTextColor();
		ImColor backgroundColor = primaryColor.MultiplyLightness(0.1f).MultiplySaturation(0.1f);

		ImGui.PushStyleColor(ImGuiCol.Text, textColor.Value);
		ImGui.PushStyleColor(ImGuiCol.TextSelectedBg, primaryColor.Value);
		ImGui.PushStyleColor(ImGuiCol.TextDisabled, textColor.MultiplySaturation(0.5f).Value);
		ImGui.PushStyleColor(ImGuiCol.Button, primaryColor.Value);
		ImGui.PushStyleColor(ImGuiCol.ButtonActive, activeColor.Value);
		ImGui.PushStyleColor(ImGuiCol.ButtonHovered, hoveredColor.Value);
		ImGui.PushStyleColor(ImGuiCol.CheckMark, textColor.Value);
		ImGui.PushStyleColor(ImGuiCol.Header, primaryColor.Value);
		ImGui.PushStyleColor(ImGuiCol.HeaderActive, activeColor.Value);
		ImGui.PushStyleColor(ImGuiCol.HeaderHovered, hoveredColor.Value);
		ImGui.PushStyleColor(ImGuiCol.SliderGrab, primaryColor.Value);
		ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, activeColor.Value);
		ImGui.PushStyleColor(ImGuiCol.Tab, primaryColor.Value);
		ImGui.PushStyleColor(ImGuiCol.TabSelected, activeColor.Value);
		ImGui.PushStyleColor(ImGuiCol.TabHovered, hoveredColor.Value);
		ImGui.PushStyleColor(ImGuiCol.FrameBg, primaryColor.Value);
		ImGui.PushStyleColor(ImGuiCol.FrameBgActive, activeColor.Value);
		ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, hoveredColor.Value);
		ImGui.PushStyleColor(ImGuiCol.WindowBg, backgroundColor.Value);
		ImGui.PushStyleColor(ImGuiCol.ChildBg, backgroundColor.Value);
		ImGui.PushStyleColor(ImGuiCol.PopupBg, backgroundColor.Value);
	}
}

/// <summary>
/// A stack-only, allocation-free scoped theme color (#816). The colors are pushed when the scope is
/// created and popped when it is disposed; a <c>default</c> value is a no-op.
/// </summary>
/// <remarks>
/// Copying the scope and disposing both copies pops twice — use each scope exactly once, as a
/// <c>using</c> variable.
/// </remarks>
public readonly ref struct ScopedThemeColorRef
{
	/// <summary>
	/// The number of style colors <see cref="ScopedThemeColor"/> pushes, so the pop matches the push.
	/// </summary>
	internal const int ColorCount = 21;

	private readonly bool _pushed;

	internal ScopedThemeColorRef(ImColor baseColor, bool enabled)
	{
		ScopedThemeColor.PushThemeColors(baseColor, enabled);
		_pushed = true;
	}

	/// <summary>
	/// Pops the style colors if this scope pushed them.
	/// </summary>
	public void Dispose()
	{
		if (_pushed)
		{
			ImGui.PopStyleColor(ColorCount);
		}
	}
}