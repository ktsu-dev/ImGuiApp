// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Styler;

using System.Numerics;

using Hexa.NET.ImGui;

/// <summary>
/// Provides functionality for creating and aligning buttons in ImGui.
/// </summary>
public static class Button
{
	/// <summary>
	/// Contains methods for aligning buttons.
	/// </summary>
	public static class Alignment
	{
		/// <summary>
		/// Aligns the button text to the left.
		/// </summary>
		/// <returns>An allocation-free scope that restores the alignment on dispose (#816).</returns>
		public static ScopedStyleVarRef Left() => ScopedStyleVar.Push(ImGuiStyleVar.ButtonTextAlign, new Vector2(0f, 0.5f));

		/// <summary>
		/// Aligns the button text to the center.
		/// </summary>
		/// <returns>An allocation-free scope that restores the alignment on dispose (#816).</returns>
		public static ScopedStyleVarRef Center() => ScopedStyleVar.Push(ImGuiStyleVar.ButtonTextAlign, new Vector2(0.5f, 0.5f));

		/// <summary>
		/// Represents a scoped button alignment. Kept for compatibility; the
		/// <see cref="Alignment.Left"/> and <see cref="Alignment.Center"/> factories now return the
		/// allocation-free <see cref="ScopedStyleVarRef"/> instead (#816).
		/// </summary>
		/// <param name="vector">The alignment vector.</param>
		public class ScopedButtonAlignment(Vector2 vector) : ScopedStyleVar(ImGuiStyleVar.ButtonTextAlign, vector)
		{
		}
	}
}
