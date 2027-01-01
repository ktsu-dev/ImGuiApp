// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Styler;

using System.Numerics;

using Hexa.NET.ImGui;

using ktsu.ScopedAction;

/// <summary>
/// Represents a scoped style variable for ImGui. This class ensures that the style variable is popped when disposed.
/// </summary>
public class ScopedStyleVar : ScopedAction
{
	/// <summary>
	/// Initializes a new instance of the <see cref="ScopedStyleVar"/> class with a vector value.
	/// </summary>
	/// <param name="target">The style variable to be pushed.</param>
	/// <param name="vector">The vector value to be applied to the style variable.</param>
	public ScopedStyleVar(ImGuiStyleVar target, Vector2 vector)
	{
		ImGui.PushStyleVar(target, vector);
		OnClose = ImGui.PopStyleVar;
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="ScopedStyleVar"/> class with a scalar value.
	/// </summary>
	/// <param name="target">The style variable to be pushed.</param>
	/// <param name="scalar">The scalar value to be applied to the style variable.</param>
	public ScopedStyleVar(ImGuiStyleVar target, float scalar)
	{
		ImGui.PushStyleVar(target, scalar);
		OnClose = ImGui.PopStyleVar;
	}

	/// <summary>
	/// Pushes a style variable and returns an allocation-free scope that pops it on dispose (#816).
	/// Unlike <see cref="ScopedStyleVar(ImGuiStyleVar, float)"/>, this never allocates on the managed heap.
	/// </summary>
	/// <param name="target">The style variable to be pushed.</param>
	/// <param name="scalar">The scalar value to be applied to the style variable.</param>
	/// <param name="enabled">When false, neither the push nor the pop happens.</param>
	/// <returns>A <see cref="ScopedStyleVarRef"/> whose <c>Dispose</c> pops the variable.</returns>
	public static ScopedStyleVarRef Push(ImGuiStyleVar target, float scalar, bool enabled = true) =>
		enabled ? new ScopedStyleVarRef(target, scalar) : default;

	/// <summary>
	/// Pushes a style variable with a vector value and returns an allocation-free scope that pops it on dispose (#816).
	/// Unlike <see cref="ScopedStyleVar(ImGuiStyleVar, Vector2)"/>, this never allocates on the managed heap.
	/// </summary>
	/// <param name="target">The style variable to be pushed.</param>
	/// <param name="vector">The vector value to be applied to the style variable.</param>
	/// <param name="enabled">When false, neither the push nor the pop happens.</param>
	/// <returns>A <see cref="ScopedStyleVarRef"/> whose <c>Dispose</c> pops the variable.</returns>
	public static ScopedStyleVarRef Push(ImGuiStyleVar target, Vector2 vector, bool enabled = true) =>
		enabled ? new ScopedStyleVarRef(target, vector) : default;
}

/// <summary>
/// A stack-only, allocation-free scoped style variable (#816). The style variable is pushed when the
/// scope is created and popped when it is disposed; a <c>default</c> value is a no-op.
/// </summary>
/// <remarks>
/// Copying the scope and disposing both copies pops twice — use each scope exactly once, as a
/// <c>using</c> variable.
/// </remarks>
public readonly ref struct ScopedStyleVarRef
{
	private readonly bool _pushed;

	internal ScopedStyleVarRef(ImGuiStyleVar target, float scalar)
	{
		ImGui.PushStyleVar(target, scalar);
		_pushed = true;
	}

	internal ScopedStyleVarRef(ImGuiStyleVar target, Vector2 vector)
	{
		ImGui.PushStyleVar(target, vector);
		_pushed = true;
	}

	/// <summary>
	/// Pops the style variable if this scope pushed one.
	/// </summary>
	public void Dispose()
	{
		if (_pushed)
		{
			ImGui.PopStyleVar();
		}
	}
}
