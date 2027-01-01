// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Widgets;

using Hexa.NET.ImGui;

using ScopedAction;

/// <summary>
/// Represents a scoped disable action which will set Dear ImGui elements as functionally and visually disabled until
/// the class is disposed.
/// </summary>
public class ScopedDisable : ScopedAction
{
	/// <summary>
	/// Note as per the Dear ImGui documentation: "Those can be nested, but it cannot
	/// be used to enable an already disabled section (a single BeginDisabled(true)
	/// in the stack is enough to keep everything disabled)"
	/// </summary>
	/// <param name="enabled">Should the elements within the scope be disabled</param>
	public ScopedDisable(bool enabled)
	{
		ImGui.BeginDisabled(enabled);
		OnClose = ImGui.EndDisabled;
	}

	/// <summary>
	/// Disables the elements within the scope and returns an allocation-free scope that re-enables
	/// them on dispose (#816). Unlike the <see cref="ScopedDisable(bool)"/> constructor, this never
	/// allocates on the managed heap.
	/// </summary>
	/// <param name="enabled">Should the elements within the scope be disabled</param>
	/// <returns>A <see cref="ScopedDisableRef"/> whose <c>Dispose</c> ends the disabled scope.</returns>
	public static ScopedDisableRef Push(bool enabled) => new(enabled);
}

/// <summary>
/// A stack-only, allocation-free scoped disable (#816). The disabled scope is begun when the scope is
/// created and ended when it is disposed; a <c>default</c> value is a no-op.
/// </summary>
/// <remarks>
/// Copying the scope and disposing both copies ends twice — use each scope exactly once, as a
/// <c>using</c> variable.
/// </remarks>
public readonly ref struct ScopedDisableRef
{
	private readonly bool _pushed;

	internal ScopedDisableRef(bool enabled)
	{
		ImGui.BeginDisabled(enabled);
		_pushed = true;
	}

	/// <summary>
	/// Ends the disabled scope if this scope began one.
	/// </summary>
	public void Dispose()
	{
		if (_pushed)
		{
			ImGui.EndDisabled();
		}
	}
}
