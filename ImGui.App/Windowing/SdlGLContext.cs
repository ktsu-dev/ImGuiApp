// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Windowing;

using System.Diagnostics.CodeAnalysis;

using Hexa.NET.SDL3;
using HexaGen.Runtime;

/// <summary>
/// An SDL window's OpenGL context, in the shape the OpenGL bindings load their entry points through.
/// </summary>
/// <remarks>The window creates the context and destroys it when the window is disposed.</remarks>
/// <param name="window">The window the context draws to.</param>
/// <param name="context">The context SDL created for it.</param>
[ExcludeFromCodeCoverage(Justification = "One-line forwards to a live SDL OpenGL context, which unit tests do not have.")]
[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "SDL's OpenGL entry points take and return native handles; none is kept past the call except the window and context, which the window owns.")]
internal sealed unsafe class SdlGLContext(SDLWindowPtr window, SDLGLContext context) : IGLContext
{
	/// <summary>Gets the SDL context.</summary>
	internal SDLGLContext Context => context;

	/// <inheritdoc/>
	public nint Handle => context.Handle;

	/// <inheritdoc/>
	public bool IsCurrent => SDL.GLGetCurrentContext() == context;

	/// <inheritdoc/>
	public nint GetProcAddress(string procName) => (nint)SDL.GLGetProcAddress(procName);

	/// <inheritdoc/>
	public bool TryGetProcAddress(string procName, out nint procAddress)
	{
		procAddress = GetProcAddress(procName);
		return procAddress != 0;
	}

	/// <inheritdoc/>
	public bool IsExtensionSupported(string extensionName) => SDL.GLExtensionSupported(extensionName);

	/// <inheritdoc/>
	public void MakeCurrent() => SDL.GLMakeCurrent(window, context);

	/// <inheritdoc/>
	public void SwapBuffers() => SDL.GLSwapWindow(window);

	/// <inheritdoc/>
	public void SwapInterval(int interval) => SDL.GLSetSwapInterval(interval);

	/// <summary>
	/// Leaves the context to the window that owns it.
	/// </summary>
	public void Dispose()
	{
		// Nothing to release here: SdlWindow destroys the context when it is disposed.
	}
}
