// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Windowing;

using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;

using Hexa.NET.SDL3;
using HexaGen.Runtime;

/// <summary>
/// What an <see cref="SdlWindow"/> is created with.
/// </summary>
internal sealed record SdlWindowOptions
{
	/// <summary>Gets the title bar text.</summary>
	public string Title { get; init; } = string.Empty;

	/// <summary>Gets the client area's size in window units.</summary>
	public Vector2D<int> Size { get; init; } = new(1280, 720);

	/// <summary>Gets where the window is placed, or null to let the window manager place it.</summary>
	public Vector2D<int>? Position { get; init; }

	/// <summary>Gets whether the window shows when it is created.</summary>
	public bool IsVisible { get; init; } = true;

	/// <summary>Gets whether the window has a title bar and border.</summary>
	public bool IsBordered { get; init; } = true;

	/// <summary>Gets whether a buffer swap waits for the display's refresh.</summary>
	public bool VSync { get; init; }

	/// <summary>Gets the OpenGL version to ask for, as major and minor.</summary>
	public (int Major, int Minor) OpenGLVersion { get; init; } = (3, 3);

	/// <summary>Gets whether to ask for a forward-compatible context, which macOS requires for a core profile.</summary>
	public bool ForwardCompatible { get; init; }

	/// <summary>Gets the depth buffer's bits.</summary>
	public int DepthBits { get; init; } = 24;

	/// <summary>Gets the stencil buffer's bits.</summary>
	public int StencilBits { get; init; } = 8;
}

/// <summary>
/// A desktop window with an OpenGL context, on SDL3 through Hexa.NET.SDL3.
/// </summary>
/// <remarks>
/// The native window is created in <see cref="Run"/>, on the thread that runs the loop, so handlers
/// and properties can be set up first, as they could on the Silk.NET window this replaces. Until then
/// the properties read back what was set on them.
/// </remarks>
/// <param name="options">What to create the window with.</param>
[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "SDL's API is native handles and structs. Pointers are read within the call that returns them and handles are released in Dispose.")]
internal sealed unsafe class SdlWindow(SdlWindowOptions options) : IWindow
{
	private const int GLContextProfileCore = 0x1;
	private const int GLContextFlagForwardCompatible = 0x2;

	private readonly SdlWindowOptions options = Ensure.NotNull(options);
	private readonly Dictionary<uint, SdlMonitor> monitors = [];
	private readonly Dictionary<SDLSystemCursor, SDLCursorPtr> systemCursors = [];
	private readonly List<string> droppedPaths = [];
	private Vector2 dropPosition;

	private string title = options.Title;
	private Vector2D<int> size = options.Size;
	private Vector2D<int> position = options.Position ?? default;
	private WindowLayoutState pendingState = WindowLayoutState.Normal;
	private RawImage[]? pendingIcons;
	private SdlGLContext? glContext;
	private SdlInputContext? input;
	private bool videoInitialized;
	private bool disposed;
	private bool closeRequestedThisPump;
	private bool closePending;

	/// <summary>
	/// Gets the native window, which is null until <see cref="Run"/> creates it. Only the tests set it from
	/// outside, to stand in for an open window.
	/// </summary>
	internal SDLWindowPtr Handle { get; set; } = SDLWindowPtr.Null;

	/// <inheritdoc/>
	public string Title
	{
		get => Handle.IsNull ? title : SDL.GetWindowTitleS(Handle);
		set
		{
			title = value ?? string.Empty;
			if (!Handle.IsNull)
			{
				SDL.SetWindowTitle(Handle, title);
			}
		}
	}

	/// <inheritdoc/>
	public Vector2D<int> Size
	{
		get => Handle.IsNull ? size : NativeSize(Handle);
		set
		{
			size = value;
			if (!Handle.IsNull)
			{
				SDL.SetWindowSize(Handle, value.X, value.Y);
			}
		}
	}

	/// <inheritdoc/>
	public Vector2D<int> Position
	{
		get => Handle.IsNull ? position : NativePosition(Handle);
		set
		{
			position = value;
			if (!Handle.IsNull)
			{
				SDL.SetWindowPosition(Handle, value.X, value.Y);
			}
		}
	}

	/// <inheritdoc/>
	public Vector2D<int> FramebufferSize => Handle.IsNull ? size : NativeFramebufferSize(Handle);

	/// <inheritdoc/>
	public WindowLayoutState WindowState
	{
		get => Handle.IsNull ? pendingState : LayoutStateFromFlags((SDLWindowFlags)SDL.GetWindowFlags(Handle));
		set
		{
			pendingState = value;
			if (!Handle.IsNull)
			{
				ApplyState(value);
			}
		}
	}

	/// <inheritdoc/>
	public IMonitor? Monitor => Handle.IsNull ? null : MonitorFor(SDL.GetDisplayForWindow(Handle));

	/// <inheritdoc/>
	public IGLContext? GLContext => glContext;

	/// <inheritdoc/>
	public bool IsClosing { get; set; }

	/// <inheritdoc/>
	public bool ShouldSwapAutomatically { get; set; } = true;

	/// <summary>Reads the layout state that SDL's window flags describe.</summary>
	/// <param name="flags">The window's flags.</param>
	/// <returns>Fullscreen, minimized or maximized when that flag is set, in that order, and normal otherwise.</returns>
	internal static WindowLayoutState LayoutStateFromFlags(SDLWindowFlags flags) =>
		flags.HasFlag(SDLWindowFlags.Fullscreen) ? WindowLayoutState.Fullscreen
		: flags.HasFlag(SDLWindowFlags.Minimized) ? WindowLayoutState.Minimized
		: flags.HasFlag(SDLWindowFlags.Maximized) ? WindowLayoutState.Maximized
		: WindowLayoutState.Normal;

	/// <summary>Finds the monitor for an SDL display, creating it the first time the display is seen.</summary>
	/// <param name="display">The SDL display id, where 0 means SDL could not tell.</param>
	/// <returns>The same monitor for the same display, or null for display 0.</returns>
	internal IMonitor? MonitorFor(uint display)
	{
		if (display == 0)
		{
			return null;
		}

		if (!monitors.TryGetValue(display, out SdlMonitor? monitor))
		{
			monitor = new SdlMonitor(display);
			monitors[display] = monitor;
		}

		return monitor;
	}

	[ExcludeFromCodeCoverage(Justification = "Reads a live SDL window, which unit tests do not have.")]
	private static Vector2D<int> NativeSize(SDLWindowPtr handle)
	{
		int width = 0;
		int height = 0;
		SDL.GetWindowSize(handle, ref width, ref height);
		return new(width, height);
	}

	[ExcludeFromCodeCoverage(Justification = "Reads a live SDL window, which unit tests do not have.")]
	private static Vector2D<int> NativePosition(SDLWindowPtr handle)
	{
		int x = 0;
		int y = 0;
		SDL.GetWindowPosition(handle, ref x, ref y);
		return new(x, y);
	}

	[ExcludeFromCodeCoverage(Justification = "Reads a live SDL window, which unit tests do not have.")]
	private static Vector2D<int> NativeFramebufferSize(SDLWindowPtr handle)
	{
		int width = 0;
		int height = 0;
		SDL.GetWindowSizeInPixels(handle, ref width, ref height);
		return new(width, height);
	}

	/// <inheritdoc/>
	public nint Win32Handle => OperatingSystem.IsWindows() ? NativePointer(SDL.SDL_PROP_WINDOW_WIN32_HWND_POINTER) : 0;

	/// <inheritdoc/>
	public nint CocoaHandle => OperatingSystem.IsMacOS() ? NativePointer(SDL.SDL_PROP_WINDOW_COCOA_WINDOW_POINTER) : 0;

	/// <inheritdoc/>
	public event Action? Load;

	/// <inheritdoc/>
	public event Action<double>? Update;

	/// <inheritdoc/>
	public event Action<double>? Render;

	/// <inheritdoc/>
	public event Action? Closing;

	/// <inheritdoc/>
	public event Action<Vector2D<int>>? Resize;

	/// <inheritdoc/>
	public event Action<Vector2D<int>>? FramebufferResize;

	/// <inheritdoc/>
	public event Action<Vector2D<int>>? Move;

	/// <inheritdoc/>
	public event Action<bool>? FocusChanged;

	/// <inheritdoc/>
	public event Action<string[], Vector2>? FileDrop;

	/// <inheritdoc/>
	[ExcludeFromCodeCoverage(Justification = "Runs a live SDL window and OpenGL context, which unit tests do not have. Each event it pumps goes through HandleEvent, which is tested.")]
	public void Run()
	{
		ObjectDisposedException.ThrowIf(disposed, this);
		Create();
		Load?.Invoke();

		long lastUpdate = Stopwatch.GetTimestamp();
		long lastRender = lastUpdate;
		while (!IsClosing)
		{
			PumpEvents();
			if (IsClosing)
			{
				break;
			}

			long now = Stopwatch.GetTimestamp();
			Update?.Invoke(Stopwatch.GetElapsedTime(lastUpdate, now).TotalSeconds);
			lastUpdate = now;

			now = Stopwatch.GetTimestamp();
			Render?.Invoke(Stopwatch.GetElapsedTime(lastRender, now).TotalSeconds);
			lastRender = now;

			// Closing is only raised while pumping, never during the frame, so the context is still here.
			if (ShouldSwapAutomatically)
			{
				SDL.GLSwapWindow(Handle);
			}
		}
	}

	/// <inheritdoc/>
	public void Close()
	{
		if (Handle.IsNull)
		{
			IsClosing = true;
			return;
		}

		// Usually called from inside a frame, by a menu's Exit item. The Closing handler destroys the ImGui
		// context, and the rest of that frame would crash without it (ktsu-dev/ImGuiApp#799).
		closePending = true;
	}

	/// <inheritdoc/>
	[ExcludeFromCodeCoverage(Justification = "Raises a live SDL window, which unit tests do not have.")]
	public void Focus()
	{
		if (!Handle.IsNull)
		{
			SDL.RaiseWindow(Handle);
		}
	}

	/// <inheritdoc/>
	public void SetWindowIcon(IReadOnlyList<RawImage> icons)
	{
		Ensure.NotNull(icons);
		if (Handle.IsNull)
		{
			pendingIcons = [.. icons];
			return;
		}

		ApplyIcons(icons);
	}

	/// <inheritdoc/>
	public IInputContext CreateInput()
	{
		input = new SdlInputContext(this);
		return input;
	}

	/// <summary>Stops a disposed input context being fed.</summary>
	/// <param name="context">The context being disposed.</param>
	internal void DetachInput(SdlInputContext context)
	{
		if (ReferenceEquals(input, context))
		{
			input = null;
		}
	}

	/// <summary>The SDL cursor for a system shape, created the first time it is asked for.</summary>
	/// <param name="cursor">The shape.</param>
	/// <returns>The cursor, or null if SDL has none.</returns>
	[ExcludeFromCodeCoverage(Justification = "Creates native SDL cursors, which need a display.")]
	internal SDLCursorPtr SystemCursor(SDLSystemCursor cursor)
	{
		if (!systemCursors.TryGetValue(cursor, out SDLCursorPtr handle))
		{
			handle = SDL.CreateSystemCursor(cursor);
			systemCursors[cursor] = handle;
		}

		return handle;
	}

	/// <summary>Destroys the context and the window, and shuts SDL's video down.</summary>
	public void Dispose()
	{
		if (disposed)
		{
			return;
		}

		disposed = true;
		input?.Dispose();
		input = null;

		foreach (SDLCursorPtr cursor in systemCursors.Values.Where(cursor => !cursor.IsNull))
		{
			SDL.DestroyCursor(cursor);
		}

		systemCursors.Clear();

		if (glContext is not null)
		{
			SDL.GLDestroyContext(glContext.Context);
			glContext.Dispose();
			glContext = null;
		}

		if (!Handle.IsNull)
		{
			SDL.DestroyWindow(Handle);
			Handle = SDLWindowPtr.Null;
		}

		if (videoInitialized)
		{
			SDL.QuitSubSystem(SDL.SDL_INIT_VIDEO);
			videoInitialized = false;
		}
	}

	[ExcludeFromCodeCoverage(Justification = "Creates the native window and OpenGL context, which need a display and a GPU driver.")]
	private void Create()
	{
		// A click on an unfocused window reaches it rather than only focusing it, as it did before.
		SDL.SetHint(SDL.SDL_HINT_MOUSE_FOCUS_CLICKTHROUGH, "1");

		// Closing the last window raises WindowCloseRequested alone; Quit is left for OS-initiated quits
		// (ktsu-dev/ImGuiApp#800). HandleEvent also ignores a Quit that follows a close request in one pump.
		SDL.SetHint(SDL.SDL_HINT_QUIT_ON_LAST_WINDOW_CLOSE, "0");

		if (!SDL.InitSubSystem(SDL.SDL_INIT_VIDEO))
		{
			throw new InvalidOperationException($"SDL could not start its video subsystem: {SDL.GetErrorS()}");
		}

		videoInitialized = true;

		SDL.GLSetAttribute(SDLGLAttr.ContextMajorVersion, options.OpenGLVersion.Major);
		SDL.GLSetAttribute(SDLGLAttr.ContextMinorVersion, options.OpenGLVersion.Minor);
		SDL.GLSetAttribute(SDLGLAttr.ContextProfileMask, GLContextProfileCore);
		SDL.GLSetAttribute(SDLGLAttr.ContextFlags, options.ForwardCompatible ? GLContextFlagForwardCompatible : 0);
		SDL.GLSetAttribute(SDLGLAttr.Doublebuffer, 1);
		SDL.GLSetAttribute(SDLGLAttr.DepthSize, options.DepthBits);
		SDL.GLSetAttribute(SDLGLAttr.StencilSize, options.StencilBits);

		// Created hidden so it can be placed before it first shows.
		SDLWindowFlags flags = SDLWindowFlags.Opengl | SDLWindowFlags.Hidden | SDLWindowFlags.Resizable | SDLWindowFlags.HighPixelDensity;
		if (!options.IsBordered)
		{
			flags |= SDLWindowFlags.Borderless;
		}

		Handle = SDL.CreateWindow(title, size.X, size.Y, (ulong)flags);
		if (Handle.IsNull)
		{
			throw new InvalidOperationException($"SDL could not create the window: {SDL.GetErrorS()}");
		}

		if (options.Position is not null)
		{
			SDL.SetWindowPosition(Handle, position.X, position.Y);
		}

		SDLGLContext context = SDL.GLCreateContext(Handle);
		if (context.IsNull)
		{
			throw new InvalidOperationException($"SDL could not create an OpenGL {options.OpenGLVersion.Major}.{options.OpenGLVersion.Minor} context: {SDL.GetErrorS()}");
		}

		glContext = new SdlGLContext(Handle, context);
		glContext.MakeCurrent();
		glContext.SwapInterval(options.VSync ? 1 : 0);

		if (pendingIcons is not null)
		{
			ApplyIcons(pendingIcons);
			pendingIcons = null;
		}

		if (options.IsVisible)
		{
			SDL.ShowWindow(Handle);
		}

		ApplyState(pendingState);

		// Typed text arrives as text events only while text input is on.
		SDL.StartTextInput(Handle);
	}

	[ExcludeFromCodeCoverage(Justification = "Changes a live SDL window, which unit tests do not have.")]
	private void ApplyState(WindowLayoutState state)
	{
		switch (state)
		{
			case WindowLayoutState.Fullscreen:
				SDL.SetWindowFullscreen(Handle, true);
				break;
			case WindowLayoutState.Maximized:
				SDL.SetWindowFullscreen(Handle, false);
				SDL.MaximizeWindow(Handle);
				break;
			case WindowLayoutState.Minimized:
				SDL.MinimizeWindow(Handle);
				break;
			case WindowLayoutState.Normal:
			default:
				SDL.SetWindowFullscreen(Handle, false);
				SDL.RestoreWindow(Handle);
				break;
		}
	}

	[ExcludeFromCodeCoverage(Justification = "Hands pixels to a live SDL window, which unit tests do not have.")]
	private void ApplyIcons(IReadOnlyList<RawImage> icons)
	{
		RawImage[] bySize = [.. icons.Where(icon => icon.Width > 0 && icon.Height > 0 && icon.Pixels.Length >= icon.Width * icon.Height * 4).OrderByDescending(icon => icon.Width * icon.Height)];
		if (bySize.Length == 0)
		{
			return;
		}

		MemoryHandle[] pins = [.. bySize.Select(icon => icon.Pixels.Pin())];
		SDLSurfacePtr[] surfaces = new SDLSurfacePtr[bySize.Length];
		try
		{
			for (int i = 0; i < bySize.Length; i++)
			{
				surfaces[i] = SDL.CreateSurfaceFrom(bySize[i].Width, bySize[i].Height, SDLPixelFormat.Rgba32, pins[i].Pointer, bySize[i].Width * 4);
			}

			if (surfaces[0].IsNull)
			{
				return;
			}

			// The largest is the icon, and the rest are the sizes SDL may pick from for a smaller one.
			foreach (SDLSurfacePtr alternate in surfaces.Skip(1).Where(surface => !surface.IsNull))
			{
				SDL.AddSurfaceAlternateImage(surfaces[0], alternate);
			}

			SDL.SetWindowIcon(Handle, surfaces[0]);
		}
		finally
		{
			foreach (SDLSurfacePtr surface in surfaces.Where(surface => !surface.IsNull))
			{
				SDL.DestroySurface(surface);
			}

			foreach (MemoryHandle pin in pins)
			{
				pin.Dispose();
			}
		}
	}

	private void RequestClose()
	{
		IsClosing = true;
		Closing?.Invoke();
	}

	[ExcludeFromCodeCoverage(Justification = "Reads SDL's native event queue. What it does with each event is HandleEvent, which is tested.")]
	private void PumpEvents()
	{
		BeginEventPump();
		if (IsClosing)
		{
			return;
		}

		SDLEvent sdlEvent = default;
		while (SDL.PollEvent(ref sdlEvent))
		{
			HandleEvent(sdlEvent);
		}
	}

	/// <summary>
	/// Starts handling one drain of SDL's event queue, first raising <see cref="Closing"/> for a
	/// <see cref="Close"/> called since the last one. A close-button click already answered in this drain
	/// makes a following <see cref="SDLEventType.Quit"/> redundant (ktsu-dev/ImGuiApp#800).
	/// </summary>
	internal void BeginEventPump()
	{
		closeRequestedThisPump = false;
		if (closePending)
		{
			closePending = false;
			RequestClose();
		}
	}

	/// <summary>Acts on one event from SDL's queue: window events here, input events through the input context.</summary>
	/// <param name="sdlEvent">The event.</param>
	[SuppressMessage("Style", "IDE0072:Add missing cases", Justification = "SDL raises many events the window has no use for.")]
	internal void HandleEvent(in SDLEvent sdlEvent)
	{
		switch ((SDLEventType)sdlEvent.Type)
		{
			case SDLEventType.WindowCloseRequested:
				closeRequestedThisPump = true;
				RequestClose();
				break;
			case SDLEventType.Quit:
				// SDL3 posts Quit straight after WindowCloseRequested when the last window is closed. That click
				// has already been put to the Closing handler, so asking again would show a "Save changes?"
				// prompt twice, or tear down twice (ktsu-dev/ImGuiApp#800). A Quit on its own, from Cmd+Q,
				// SIGTERM or logoff, still asks.
				if (!closeRequestedThisPump)
				{
					RequestClose();
				}

				break;
			case SDLEventType.WindowResized:
				Resize?.Invoke(new(sdlEvent.Window.Data1, sdlEvent.Window.Data2));
				break;
			case SDLEventType.WindowPixelSizeChanged:
				FramebufferResize?.Invoke(new(sdlEvent.Window.Data1, sdlEvent.Window.Data2));
				break;
			case SDLEventType.WindowMoved:
				Move?.Invoke(new(sdlEvent.Window.Data1, sdlEvent.Window.Data2));
				break;
			case SDLEventType.WindowFocusGained:
				FocusChanged?.Invoke(true);
				break;
			case SDLEventType.WindowFocusLost:
				FocusChanged?.Invoke(false);
				break;
			case SDLEventType.DropBegin:
				droppedPaths.Clear();
				dropPosition = Vector2.Zero;
				break;
			case SDLEventType.DropPosition:
				dropPosition = new(sdlEvent.Drop.X, sdlEvent.Drop.Y);
				break;
			case SDLEventType.DropFile:
				// The drop carries where it landed. The pointer's last move event does not: while
				// another application owns the drag, the window receives no motion events.
				dropPosition = new(sdlEvent.Drop.X, sdlEvent.Drop.Y);
				string? path = Marshal.PtrToStringUTF8((nint)sdlEvent.Drop.Data);
				if (!string.IsNullOrEmpty(path))
				{
					droppedPaths.Add(path);
				}

				break;
			case SDLEventType.DropComplete:
				if (droppedPaths.Count > 0)
				{
					string[] paths = [.. droppedPaths];
					droppedPaths.Clear();
					FileDrop?.Invoke(paths, dropPosition);
				}

				break;
			default:
				input?.Dispatch(sdlEvent);
				break;
		}
	}

	[ExcludeFromCodeCoverage(Justification = "Reads a live SDL window's properties, which unit tests do not have.")]
	private nint NativePointer(string property)
	{
		if (Handle.IsNull)
		{
			return 0;
		}

		uint properties = SDL.GetWindowProperties(Handle);
		return (nint)SDL.GetPointerProperty(properties, property, 0);
	}
}

/// <summary>
/// A display SDL knows about.
/// </summary>
/// <param name="displayId">SDL's id for the display.</param>
[ExcludeFromCodeCoverage(Justification = "Asks SDL about a connected display, which the test hosts do not have.")]
internal sealed class SdlMonitor(uint displayId) : IMonitor
{
	/// <summary>Gets SDL's id for the display.</summary>
	internal uint DisplayId { get; } = displayId;

	/// <inheritdoc/>
	public Rectangle<int> Bounds
	{
		get
		{
			SDLRect rect = default;
			return SDL.GetDisplayBounds(DisplayId, ref rect)
				? new Rectangle<int>(rect.X, rect.Y, rect.W, rect.H)
				: default;
		}
	}
}
