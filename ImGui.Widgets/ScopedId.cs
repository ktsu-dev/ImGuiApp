// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Widgets;

using Hexa.NET.ImGui;

using ktsu.ImGui.Probes;
using ktsu.ScopedAction;

/// <summary>
/// Provides custom ImGui widgets.
/// </summary>
public static partial class ImGuiWidgets
{
	/// <summary>
	/// Represents a scoped ID for Dear ImGui. This class ensures that the ID is pushed when the object is created
	/// and popped when the object is disposed.
	/// </summary>
	public class ScopedId : ScopedAction
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="ScopedId"/> class with a string ID.
		/// </summary>
		/// <param name="id">The string ID to push to ImGui.</param>
		public ScopedId(string id)
		{
			ImGui.PushID(id);

			// Mirrors the identifier push into the probe name stack, so a marked item inside this
			// scope is qualified by it and two identically labeled widgets stay distinguishable.
			ImGuiProbes.PushScope(id);

			// A method group rather than a lambda. A lambda here makes the compiler emit a
			// generated attribute on net9.0 and net10.0 that it does not emit on net8.0, which
			// leaves the package's assemblies inconsistent and fails package validation (CP0001).
			OnClose = PopScopeAndId;
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="ScopedId"/> class with an integer ID.
		/// </summary>
		/// <param name="id">The integer ID to push to ImGui.</param>
		public ScopedId(int id)
		{
			ImGui.PushID(id);
			ImGuiProbes.PushScope(id.ToString(System.Globalization.CultureInfo.InvariantCulture));
			OnClose = PopScopeAndId;
		}

		/// <summary>
		/// Pushes a string ID and returns an allocation-free scope that pops it on dispose (#816).
		/// Unlike the <see cref="ScopedId(string)"/> constructor, this never allocates on the
		/// managed heap for the scope itself.
		/// </summary>
		/// <param name="id">The string ID to push to ImGui.</param>
		/// <returns>A <see cref="ScopedIdRef"/> whose <c>Dispose</c> pops the ID and probe scope.</returns>
		public static ScopedIdRef Push(string id) => new(id);

		/// <summary>
		/// Pushes an integer ID and returns an allocation-free scope that pops it on dispose (#816).
		/// Unlike the <see cref="ScopedId(int)"/> constructor, this never allocates on the managed
		/// heap for the scope itself.
		/// </summary>
		/// <param name="id">The integer ID to push to ImGui.</param>
		/// <returns>A <see cref="ScopedIdRef"/> whose <c>Dispose</c> pops the ID and probe scope.</returns>
		public static ScopedIdRef Push(int id) => new(id);

		private static void PopScopeAndId()
		{
			ImGuiProbes.PopScope();
			ImGui.PopID();
		}
	}
}

/// <summary>
/// A stack-only, allocation-free scoped ID (#816). The ID is pushed to ImGui and the probe scope when
/// the scope is created, and both are popped when it is disposed; a <c>default</c> value is a no-op.
/// </summary>
/// <remarks>
/// Copying the scope and disposing both copies pops twice — use each scope exactly once, as a
/// <c>using</c> variable.
/// </remarks>
public readonly ref struct ScopedIdRef
{
	private readonly bool _pushed;

	internal ScopedIdRef(string id)
	{
		ImGui.PushID(id);

		// Mirrors the identifier push into the probe name stack, so a marked item inside this
		// scope is qualified by it and two identically labeled widgets stay distinguishable.
		ImGuiProbes.PushScope(id);
		_pushed = true;
	}

	internal ScopedIdRef(int id)
	{
		ImGui.PushID(id);
		ImGuiProbes.PushScope(id.ToString(System.Globalization.CultureInfo.InvariantCulture));
		_pushed = true;
	}

	/// <summary>
	/// Pops the ID and probe scope if this scope pushed them.
	/// </summary>
	public void Dispose()
	{
		if (_pushed)
		{
			ImGuiProbes.PopScope();
			ImGui.PopID();
		}
	}
}
