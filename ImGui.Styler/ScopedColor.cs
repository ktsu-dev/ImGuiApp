// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Styler;

using Hexa.NET.ImGui;

using ktsu.ImGui.Color;
using ktsu.ScopedAction;
using ktsu.Semantics.Color;

/// <summary>
/// Represents a scoped color change in ImGui.
/// </summary>
/// <remarks>
/// This class ensures that the color change is reverted when the scope ends.
/// </remarks>
public class ScopedColor : ScopedAction
{
	/// <summary>
	/// Initializes a new instance of the <see cref="ScopedColor"/> class with a specified target and color.
	/// </summary>
	/// <param name="target">The ImGui color target to change.</param>
	/// <param name="color">The color to apply to the target.</param>
	public ScopedColor(ImGuiCol target, ImColor color) : base(
	onOpen: () => ImGui.PushStyleColor(target, color.Value),
	onClose: ImGui.PopStyleColor)
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="ScopedColor"/> class with a specified color for the button.
	/// </summary>
	/// <param name="color">The color to apply to the button.</param>
	public ScopedColor(ImColor color)
	{
		ImGui.PushStyleColor(ImGuiCol.Button, color.Value);
		OnClose = ImGui.PopStyleColor;
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="ScopedColor"/> class with a specified target and semantic color.
	/// </summary>
	/// <param name="target">The ImGui color target to change.</param>
	/// <param name="color">The semantic color to apply; converted to the sRGB value ImGui expects.</param>
	public ScopedColor(ImGuiCol target, Color color) : this(target, color.ToImColor())
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="ScopedColor"/> class with a specified semantic color for the button.
	/// </summary>
	/// <param name="color">The semantic color to apply to the button.</param>
	public ScopedColor(Color color) : this(color.ToImColor())
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="ScopedColor"/> class with a specified target and sRGB color.
	/// </summary>
	/// <param name="target">The ImGui color target to change.</param>
	/// <param name="srgb">The sRGB color to apply; packed directly with no linear round-trip.</param>
	/// <param name="alpha">The alpha to apply (0-1, default opaque).</param>
	public ScopedColor(ImGuiCol target, Srgb srgb, float alpha = 1f) : this(target, srgb.ToImColor(alpha))
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="ScopedColor"/> class with a specified sRGB color for the button.
	/// </summary>
	/// <param name="srgb">The sRGB color to apply to the button.</param>
	/// <param name="alpha">The alpha to apply (0-1, default opaque).</param>
	public ScopedColor(Srgb srgb, float alpha = 1f) : this(srgb.ToImColor(alpha))
	{
	}

	/// <summary>
	/// Pushes a style color and returns an allocation-free scope that pops it on dispose (#816).
	/// Unlike the <see cref="ScopedColor(ImGuiCol, ImColor)"/> constructor, this never allocates
	/// on the managed heap.
	/// </summary>
	/// <param name="target">The ImGui color target to change.</param>
	/// <param name="color">The color to apply to the target.</param>
	/// <returns>A <see cref="ScopedColorRef"/> whose <c>Dispose</c> pops the color.</returns>
	public static ScopedColorRef Push(ImGuiCol target, ImColor color) => new(target, color);

	/// <summary>
	/// Pushes the button style color and returns an allocation-free scope that pops it on dispose (#816).
	/// Unlike the <see cref="ScopedColor(ImColor)"/> constructor, this never allocates on the managed heap.
	/// </summary>
	/// <param name="color">The color to apply to the button.</param>
	/// <returns>A <see cref="ScopedColorRef"/> whose <c>Dispose</c> pops the color.</returns>
	public static ScopedColorRef Push(ImColor color) => new(ImGuiCol.Button, color);

	/// <summary>
	/// Pushes a style color and returns an allocation-free scope that pops it on dispose (#816).
	/// Unlike the <see cref="ScopedColor(ImGuiCol, Color)"/> constructor, this never allocates
	/// on the managed heap.
	/// </summary>
	/// <param name="target">The ImGui color target to change.</param>
	/// <param name="color">The semantic color to apply; converted to the sRGB value ImGui expects.</param>
	/// <returns>A <see cref="ScopedColorRef"/> whose <c>Dispose</c> pops the color.</returns>
	public static ScopedColorRef Push(ImGuiCol target, Color color) => Push(target, color.ToImColor());

	/// <summary>
	/// Pushes the button style color and returns an allocation-free scope that pops it on dispose (#816).
	/// Unlike the <see cref="ScopedColor(Color)"/> constructor, this never allocates on the managed heap.
	/// </summary>
	/// <param name="color">The semantic color to apply to the button.</param>
	/// <returns>A <see cref="ScopedColorRef"/> whose <c>Dispose</c> pops the color.</returns>
	public static ScopedColorRef Push(Color color) => Push(ImGuiCol.Button, color);

	/// <summary>
	/// Pushes a style color and returns an allocation-free scope that pops it on dispose (#816).
	/// Unlike the <see cref="ScopedColor(ImGuiCol, Srgb, float)"/> constructor, this never allocates
	/// on the managed heap.
	/// </summary>
	/// <param name="target">The ImGui color target to change.</param>
	/// <param name="srgb">The sRGB color to apply; packed directly with no linear round-trip.</param>
	/// <param name="alpha">The alpha to apply (0-1, default opaque).</param>
	/// <returns>A <see cref="ScopedColorRef"/> whose <c>Dispose</c> pops the color.</returns>
	public static ScopedColorRef Push(ImGuiCol target, Srgb srgb, float alpha = 1f) => Push(target, srgb.ToImColor(alpha));

	/// <summary>
	/// Pushes the button style color and returns an allocation-free scope that pops it on dispose (#816).
	/// Unlike the <see cref="ScopedColor(Srgb, float)"/> constructor, this never allocates on the managed heap.
	/// </summary>
	/// <param name="srgb">The sRGB color to apply to the button.</param>
	/// <param name="alpha">The alpha to apply (0-1, default opaque).</param>
	/// <returns>A <see cref="ScopedColorRef"/> whose <c>Dispose</c> pops the color.</returns>
	public static ScopedColorRef Push(Srgb srgb, float alpha = 1f) => Push(ImGuiCol.Button, srgb.ToImColor(alpha));
}

/// <summary>
/// A stack-only, allocation-free scoped color (#816). The color is pushed when the scope is created
/// and popped when it is disposed; a <c>default</c> value is a no-op.
/// </summary>
/// <remarks>
/// Copying the scope and disposing both copies pops twice — use each scope exactly once, as a
/// <c>using</c> variable.
/// </remarks>
public readonly ref struct ScopedColorRef
{
	private readonly bool _pushed;

	internal ScopedColorRef(ImGuiCol target, ImColor color)
	{
		ImGui.PushStyleColor(target, color.Value);
		_pushed = true;
	}

	/// <summary>
	/// Pops the style color if this scope pushed one.
	/// </summary>
	public void Dispose()
	{
		if (_pushed)
		{
			ImGui.PopStyleColor();
		}
	}
}
