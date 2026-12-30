// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Windowing;

using System.Collections.Generic;
using System.Numerics;

using HexaGen.Runtime;

/// <summary>
/// A desktop window with an OpenGL context, and the loop that drives it.
/// </summary>
/// <remarks>
/// The members are the ones ImGuiApp uses and no more, named as Silk.NET named them so the move off
/// Silk.NET changed what implements them rather than every caller. <see cref="SdlWindow"/> is the
/// implementation, and the tests mock this interface.
/// </remarks>
internal interface IWindow : IDisposable
{
	/// <summary>Gets or sets the title bar text.</summary>
	public string Title { get; set; }

	/// <summary>Gets or sets the client area's size in window units.</summary>
	public Vector2D<int> Size { get; set; }

	/// <summary>Gets or sets the window's position on the desktop in window units.</summary>
	public Vector2D<int> Position { get; set; }

	/// <summary>Gets the client area's size in framebuffer pixels.</summary>
	public Vector2D<int> FramebufferSize { get; }

	/// <summary>Gets or sets whether the window is normal, minimized, maximized or fullscreen.</summary>
	public WindowLayoutState WindowState { get; set; }

	/// <summary>Gets the display the window is on, or null before it exists.</summary>
	public IMonitor? Monitor { get; }

	/// <summary>Gets the window's OpenGL context, or null before it exists.</summary>
	public IGLContext? GLContext { get; }

	/// <summary>
	/// Gets or sets whether the window is closing. A <see cref="Closing"/> handler clears it to keep the
	/// window open.
	/// </summary>
	public bool IsClosing { get; set; }

	/// <summary>
	/// Gets or sets whether the loop swaps the buffers after <see cref="Render"/>. An HDR presenter that
	/// presents the frame itself turns this off.
	/// </summary>
	public bool ShouldSwapAutomatically { get; set; }

	/// <summary>Gets the Win32 window handle, or zero off Windows or before the window exists.</summary>
	public nint Win32Handle { get; }

	/// <summary>Gets the Cocoa NSWindow, or zero off macOS or before the window exists.</summary>
	public nint CocoaHandle { get; }

	/// <summary>Raised once the window and its OpenGL context exist, before the first frame.</summary>
	public event Action? Load;

	/// <summary>Raised each frame before <see cref="Render"/>, with the seconds since the last update.</summary>
	public event Action<double>? Update;

	/// <summary>Raised each frame to draw, with the seconds since the last render.</summary>
	public event Action<double>? Render;

	/// <summary>Raised when the window is asked to close. See <see cref="IsClosing"/>.</summary>
	public event Action? Closing;

	/// <summary>Raised when the client area's size in window units changes.</summary>
	public event Action<Vector2D<int>>? Resize;

	/// <summary>Raised when the client area's size in framebuffer pixels changes.</summary>
	public event Action<Vector2D<int>>? FramebufferResize;

	/// <summary>Raised when the window moves.</summary>
	public event Action<Vector2D<int>>? Move;

	/// <summary>Raised when the window gains or loses keyboard focus.</summary>
	public event Action<bool>? FocusChanged;

	/// <summary>
	/// Raised when files are dropped on the window, with their paths and where they were dropped,
	/// in window coordinates.
	/// </summary>
	public event Action<string[], Vector2>? FileDrop;

	/// <summary>Creates the window and runs its loop until it closes.</summary>
	public void Run();

	/// <summary>
	/// Asks the window to close, as its close button would. Safe to call during a frame: an open window
	/// raises <see cref="Closing"/> once the frame has ended, not from inside this call.
	/// </summary>
	public void Close();

	/// <summary>Brings the window to the front and gives it keyboard focus.</summary>
	public void Focus();

	/// <summary>Sets the window's icon from one or more sizes of the same image.</summary>
	/// <param name="icons">The images, in RGBA.</param>
	public void SetWindowIcon(IReadOnlyList<RawImage> icons);

	/// <summary>Creates the input context for the window's keyboard and mouse.</summary>
	/// <returns>The input context.</returns>
	public IInputContext CreateInput();
}

/// <summary>
/// A display attached to the desktop.
/// </summary>
internal interface IMonitor
{
	/// <summary>Gets the display's area on the desktop, in window units.</summary>
	public Rectangle<int> Bounds { get; }
}
