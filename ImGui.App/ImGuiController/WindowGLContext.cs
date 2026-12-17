// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.ImGuiController;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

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
internal sealed class WindowGLContext(Silk.NET.Core.Contexts.IGLContext context) : IGLContext
{
	private const int GlNumExtensions = 0x821D;
	private const int GlExtensions = 0x1F03;

	[SuppressMessage("Usage", "CA2213:Disposable fields should be disposed", Justification = "The window owns its context and destroys it when it closes.")]
	private readonly Silk.NET.Core.Contexts.IGLContext context = Ensure.NotNull(context);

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
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Reads the extension list through the context's own entry points; the strings are copied before the next call.")]
	public unsafe bool IsExtensionSupported(string extensionName)
	{
		if (!context.TryGetProcAddress("glGetIntegerv", out nint getIntegerv) ||
			!context.TryGetProcAddress("glGetStringi", out nint getStringi))
		{
			return false;
		}

		int count = 0;
		((delegate* unmanaged<int, int*, void>)getIntegerv)(GlNumExtensions, &count);
		for (uint i = 0; i < count; i++)
		{
			nint name = (nint)((delegate* unmanaged<int, uint, byte*>)getStringi)(GlExtensions, i);
			if (Marshal.PtrToStringUTF8(name) == extensionName)
			{
				return true;
			}
		}

		return false;
	}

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
