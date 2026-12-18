// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.ImGuiController;

using System.Diagnostics.CodeAnalysis;

using HexaGen.Runtime;

/// <summary>
/// Hands the window's OpenGL context to the OpenGL bindings, which load every entry point through it.
/// </summary>
/// <remarks>
/// The window creates the context and destroys it when it closes, so disposing this adapter leaves the
/// context alone. The bindings dispose their context along with themselves, and destroying the
/// window's context there would pull it out from under a window that is still open.
/// </remarks>
/// <param name="context">The window's OpenGL context.</param>
internal sealed class WindowGLContext(IGLContext context) : IGLContext
{
	[SuppressMessage("Usage", "CA2213:Disposable fields should be disposed", Justification = "The window owns its context and destroys it when it closes.")]
	private readonly IGLContext context = Ensure.NotNull(context);

	/// <inheritdoc/>
	public nint Handle => context.Handle;

	/// <inheritdoc/>
	public bool IsCurrent => context.IsCurrent;

	/// <inheritdoc/>
	public nint GetProcAddress(string procName) => context.GetProcAddress(procName);

	/// <inheritdoc/>
	public bool TryGetProcAddress(string procName, out nint procAddress) =>
		context.TryGetProcAddress(procName, out procAddress);

	/// <inheritdoc/>
	public bool IsExtensionSupported(string extensionName) => context.IsExtensionSupported(extensionName);

	/// <inheritdoc/>
	public void MakeCurrent() => context.MakeCurrent();

	/// <inheritdoc/>
	public void SwapBuffers() => context.SwapBuffers();

	/// <inheritdoc/>
	public void SwapInterval(int interval) => context.SwapInterval(interval);

	/// <summary>
	/// Leaves the context to the window that owns it.
	/// </summary>
	public void Dispose()
	{
		// Nothing to release: the window destroys its own context.
	}
}
