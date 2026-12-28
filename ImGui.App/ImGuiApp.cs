// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App;

using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Hexa.NET.ImGui;
using ktsu.ImGui.App.ImGuiController;
using ktsu.Imaging;
using ktsu.ImGui.Probes;
using ktsu.ImGui.Rendering;
using ktsu.Invoker;
using ktsu.ScopedAction;
using ktsu.Semantics.Paths;
using ktsu.Semantics.Strings;
using Hexa.NET.OpenGL;
using ktsu.ImGui.App.Windowing;

/// <summary>
/// Provides static methods and properties to manage the ImGui application.
/// </summary>
[SuppressMessage("Microsoft.Maintainability", "CA1506:AvoidExcessiveClassCoupling", Justification = "This class is the main entry point for the ImGui application and requires many dependencies. Consider refactoring in the future.")]
public static partial class ImGuiApp
{
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static IWindow? window;
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static GL? gl;
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static ImGuiController.ImGuiController? controller;

	// The GPU texture/draw backend (an OpenGLRenderer on the desktop). Registered by the
	// controller as soon as the renderer exists (early in the ImGuiController constructor), so texture operations
	// invoked from OnStart — which runs mid-construction, before `controller` is assigned —
	// have a usable backend. See ImGuiController..ctor.
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static IRendererBackend? renderer;
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static IInputContext? inputContext;
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static OpenGLProvider? glProvider;
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	// The GL the textures currently in `Textures` were uploaded against. Compared by reference in
	// CheckAndHandleContextChange: a different GL means a different GL context, so every texture id
	// held in `Textures` names an object that context never created. Null until the first check
	// observes a GL, which is why that first observation records without reloading.
	internal static GL? currentGLContext;

	internal static ImGuiAppWindowState LastNormalWindowState { get; set; } = new();

	/// <summary>
	/// Window size, position, and layout state captured when overlay mode was entered, so the
	/// window can be restored exactly when overlay mode is disabled. Null while overlay mode is
	/// inactive (see <see cref="EnableOverlay"/> / <see cref="DisableOverlay"/>).
	/// </summary>
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static ImGuiAppWindowState? preOverlayWindowState;

	/// <summary>
	/// Gets the current state of the ImGui application window.
	/// </summary>
	/// <value>
	/// A new instance of <see cref="ImGuiAppWindowState"/> representing the current window state,
	/// including size, position, and layout state.
	/// </value>
	public static ImGuiAppWindowState WindowState
	{
		get => new()
		{
			Size = LastNormalWindowState.Size,
			Pos = LastNormalWindowState.Pos,
			LayoutState = window?.WindowState ?? WindowLayoutState.Normal
		};
	}

	/// <summary>
	/// Gets a value indicating whether the window manager owns the window's position and size.
	/// </summary>
	/// <remarks>
	/// Resolved from <see cref="ImGuiAppConfig.WindowGeometry"/>, falling back to
	/// <see cref="WindowingEnvironment.CompositorOwnsGeometry"/> when that is
	/// <see cref="WindowGeometryMode.Auto"/>. When true the application neither moves nor resizes
	/// its own window, and does not record the reported window position — under Wayland and tiling
	/// window managers that position is a placeholder, and writing it back would persist garbage
	/// geometry and fight the tiler.
	/// </remarks>
	public static bool CompositorOwnsWindowGeometry => Config.WindowGeometry switch
	{
		WindowGeometryMode.Application => false,
		WindowGeometryMode.Compositor => true,
		_ => WindowingEnvironment.CompositorOwnsGeometry,
	};

	internal static ConcurrentDictionary<string, int> FontIndices { get; } = [];
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static float lastFontScaleFactor;
	internal static readonly List<GCHandle> currentPinnedFontData = [];

	/// <summary>
	/// Stores unmanaged memory handles for font data that needs to be freed with Marshal.FreeHGlobal.
	/// </summary>
	internal static readonly List<nint> currentFontMemoryHandles = [];

	/// <summary>
	/// Gets an instance of the <see cref="Invoker"/> class to delegate tasks to the window thread.
	/// </summary>
	public static Invoker Invoker
	{
		get;
		internal set
		{
			field = value;
			// An Invoker is owned by the thread that constructs it, and every assignment here sits
			// next to that construction. The Invoker keeps its own owner id private, so it is
			// recorded here for the paths that can skip marshalling when already on that thread.
			invokerThreadId = Environment.CurrentManagedThreadId;
		}
	} = null!;

	private static int invokerThreadId;

	/// <summary>
	/// Gets a value indicating whether the calling thread is the one <see cref="Invoker"/> runs its work on.
	/// </summary>
	internal static bool IsOnInvokerThread => Invoker is not null && Environment.CurrentManagedThreadId == invokerThreadId;

	/// <summary>
	/// Gets a value indicating whether the ImGui application window is focused.
	/// </summary>
	public static bool IsFocused { get; private set; } = true;

	/// <summary>
	/// Tracks whether the window has been hidden via <see cref="Hide"/>, <see cref="ImGuiAppConfig.StartHidden"/>,
	/// or the close button under <see cref="ImGuiAppConfig.HideOnClose"/>. Used as the source of truth for
	/// visibility because some windowing backends (e.g. SDL) do not reliably report it.
	/// </summary>
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static bool userHidden;

	/// <summary>Set when <see cref="ImGuiAppConfig.StartHidden"/> is requested; applied on the first update tick once the native handle exists.</summary>
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static bool startHiddenPending;

	/// <summary>
	/// The icons last applied through <see cref="SetWindowIcon"/>, kept so they can be applied again
	/// once the window is on screen. See <see cref="windowIconReapplyPending"/>.
	/// </summary>
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static RawImage[]? windowIcons;

	/// <summary>
	/// Set on Windows whenever an icon is applied, since it may be before the window is shown, whether
	/// during Load or from a later <see cref="SetWindowIcon"/> call; cleared once it has been applied
	/// again to the visible window. The Windows taskbar takes a button's icon from the window
	/// class when the button is created on show, and only picks up the window's own icon when that
	/// icon changes afterwards, so an icon applied before the window is shown never reaches the
	/// taskbar of an unpinned app.
	/// </summary>
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static bool windowIconReapplyPending;

	/// <summary>
	/// Gets a value indicating whether the ImGui application window is visible.
	/// </summary>
	public static bool IsVisible => window is not null && !userHidden && window.WindowState != WindowLayoutState.Minimized;

	/// <summary>
	/// Gets a value indicating whether the application is currently idle (no user input for a specified time).
	/// </summary>
	public static bool IsIdle { get; private set; }

	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static DateTime lastInputTime = DateTime.UtcNow;
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static double targetFrameTimeMs = 1000.0 / 30.0; // Default to 30 FPS (33.33ms per frame)
	internal static readonly PidFrameLimiter frameLimiter = new();
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static double previousTargetFrameTimeMs = 1000.0 / 30.0;

	/// <summary>Drives the native window styling that backs overlay mode (see <see cref="EnableOverlay"/>).</summary>
	internal static readonly OverlayChrome overlayChrome = new();

	/// <summary>
	/// Gets a value indicating whether the window is currently in overlay mode (borderless,
	/// always-on-top, and translucent). Toggled via <see cref="EnableOverlay"/> and
	/// <see cref="DisableOverlay"/>.
	/// </summary>
	public static bool IsOverlayActive => overlayChrome.IsActive;

	/// <summary>
	/// Updates the last input time to the current time. Called by the input system when user input is detected.
	/// </summary>
	internal static void OnUserInput() => lastInputTime = DateTime.UtcNow;

	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static bool showImGuiMetrics;
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static bool showImGuiDemo;
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static bool showPerformanceMonitor;

	// Performance monitoring data structures
	internal static readonly Queue<float> performanceFrameTimes = new();
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static float performanceFrameTimeSum;
	internal static readonly Queue<float> performanceFpsHistory = new();
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static float performanceLastFpsUpdateTime;
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Mutable static app-lifecycle state; single-instance by design, accessed via InternalsVisibleTo.")]
	internal static int performanceFrameCount;

	/// <summary>
	/// Gets the scale factor for the ImGui application.
	/// </summary>
	public static float ScaleFactor { get; private set; } = 1;

	/// <summary>
	/// Gets or sets the global UI scale factor for accessibility.
	/// This is a user-adjustable scale that is separate from DPI scaling.
	/// Default is 1.0 (100%). Valid range is 0.5 to 3.0.
	/// </summary>
	public static float GlobalScale { get; private set; } = 1.0f;

	internal static ConcurrentDictionary<AbsoluteFilePath, ImGuiAppTextureInfo> Textures { get; } = [];

	/// <summary>
	/// Stops the ImGui application by closing the window.
	/// </summary>
	/// <remarks>
	/// Safe to call from anywhere on the window thread, including a menu item or
	/// <see cref="ImGuiAppConfig.OnRender"/>. The current frame finishes first, and then
	/// <see cref="ImGuiAppConfig.OnClosing"/> is asked and the window closes, so this returns before
	/// either has happened.
	/// </remarks>
	/// <exception cref="InvalidOperationException">Thrown when the application is not running.</exception>
	public static void Stop()
	{
		if (window == null)
		{
			throw new InvalidOperationException("Cannot stop the application because it is not running.");
		}

		window.Close();
	}

	/// <summary>
	/// Sets the global UI scale factor for accessibility.
	/// This scale is applied on top of DPI scaling and affects all UI elements.
	/// </summary>
	/// <param name="scale">The scale factor to set. Valid range is 0.5 to 3.0.</param>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when scale is outside the valid range.</exception>
	public static void SetGlobalScale(float scale)
	{
		if (scale is < 0.5f or > 3.0f)
		{
			throw new ArgumentOutOfRangeException(nameof(scale), scale, "Scale must be between 0.5 and 3.0");
		}

		GlobalScale = scale;
		Config.OnGlobalScaleChanged?.Invoke(scale);
	}

	internal static ImGuiAppConfig Config { get; set; } = new();

	internal static void InitializeWindow(ImGuiAppConfig config)
	{
		// A copy, not the configured instance: setting its layout to Normal on the same object would
		// overwrite the configured layout before the load handler reads it, so a window saved
		// maximized would always reopen restored.
		LastNormalWindowState = new()
		{
			Size = config.InitialWindowState.Size,
			Pos = config.InitialWindowState.Pos,
			LayoutState = WindowLayoutState.Normal,
		};

		if (config.TestMode)
		{
			// In test mode, use the test window from config
			window = config.TestWindow ?? throw new InvalidOperationException("TestWindow must be set when TestMode is true");
			return;
		}

		bool embedded = config.WindowHost == ImGuiAppWindowHost.EmbeddedChild;
		SdlWindowOptions windowOptions = new()
		{
			Title = config.Title,
			Size = new((int)config.InitialWindowState.Size.X, (int)config.InitialWindowState.Size.Y),
			// The saved position is only meaningful when the application owns geometry. Under a
			// tiling window manager (or any Wayland session) the request is ignored, and the
			// default state's deliberately off-screen sentinel would otherwise make the window
			// look mispositioned for the frames before the compositor claims it.
			// Embedded editors render into a borderless window that is reparented under the host once
			// it has been created (see ReparentToHost), so they start at the origin of the eventual parent.
			Position = embedded ? new(0, 0)
				: CompositorOwnsWindowGeometry ? null
				: new((int)config.InitialWindowState.Pos.X, (int)config.InitialWindowState.Pos.Y),
			IsVisible = embedded || !config.StartHidden, // Tray apps can start hidden, and the loop still runs
			IsBordered = !embedded,
			VSync = false, // Disable VSync to allow PID frame limiter to control frame rate
			OpenGLVersion = OperatingSystem.IsLinux() ? (3, 0) : (3, 3),
			ForwardCompatible = !OperatingSystem.IsLinux(),
			DepthBits = 24,
			StencilBits = 8,
		};

		window = new SdlWindow(windowOptions);
	}

	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui interop to retrieve the current context handle; pointer is not retained.")]
	internal static void SetupWindowLoadHandler(ImGuiAppConfig config)
	{
		window!.Load += () =>
		{
			DebugLogger.Log("Window.Load: Starting window load handler");

			if (!string.IsNullOrEmpty(config.IconPath))
			{
				DebugLogger.Log("Window.Load: Setting window icon");
				SetWindowIcon(config.IconPath);
			}

			DebugLogger.Log("Window.Load: Creating OpenGL factory");
			WindowOpenGLFactory glFactory = new(window);
			glProvider = new OpenGLProvider(glFactory);
			GLWrapper glWrapper = (GLWrapper)glProvider.GetGL();
			gl = glWrapper.UnderlyingGL;
			DebugLogger.Log("Window.Load: OpenGL initialized");

			DebugLogger.Log("Window.Load: Creating input context");
			inputContext = window.CreateInput();
			DebugLogger.Log("Window.Load: Input context created");

			DebugLogger.Log("Window.Load: Creating ImGuiController");
			controller = new(
				gl,
				view: window,
				input: inputContext,
				onConfigureIO: () =>
				{
					DebugLogger.Log("onConfigureIO: Starting configuration");
					unsafe
					{
						ImGuiIOPtr io = ImGui.GetIO();

						// Configure imgui.ini file saving based on user preference
						if (!config.SaveIniSettings)
						{
							io.IniFilename = null;
						}

						// ImGui only accepts the docking flag before the first NewFrame, so this is
						// the last point at which it can be set. Enabling it later aborts the
						// process on the frame after the change.
						if (config.EnableDocking)
						{
							io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;
						}

						io.ConfigDebugIsDebuggerPresent = Debugger.IsAttached;
						io.ConfigErrorRecoveryEnableAssert = false;
						io.ConfigErrorRecoveryEnableTooltip = true;
						io.ConfigErrorRecoveryEnableDebugLog = true;
					}
					DebugLogger.Log("onConfigureIO: Context configured");

					DebugLogger.Log("onConfigureIO: Updating DPI scale");
					UpdateDpiScale();
					DebugLogger.Log("onConfigureIO: Initializing fonts");
					InitFonts();
					DebugLogger.Log("onConfigureIO: Calling user OnStart");
					config.OnStart?.Invoke();
					DebugLogger.Log("onConfigureIO: Configuration completed");
				}
			);
			DebugLogger.Log("Window.Load: ImGuiController created");
			SetupHdrOutput(config);

			ImGui.GetStyle().WindowRounding = 0;
			window.WindowState = config.InitialWindowState.LayoutState;

			if (config.HideOnClose)
			{
				InstallHideOnCloseHook();
			}

			// Defer hiding to the first update tick, once the loop is running. The window is created
			// hidden for StartHidden already, and on Windows visibility is driven through the native
			// handle so that Show brings the window back with its taskbar button.
			startHiddenPending = config.StartHidden;

			DebugLogger.Log("Window.Load: Window load handler completed");
		};
	}

	private static NativeMethods.WindowProc? hideOnCloseProc;
	private static nint originalWindowProc;

	/// <summary>Gets the native Win32 window handle, or zero if unavailable / not on Windows.</summary>
	private static nint TryGetWindowHandle() =>
		window?.Win32Handle ?? 0;

	/// <summary>Shows or hides the window via the native handle on Windows; elsewhere, showing restores and focuses it.</summary>
	private static void ApplyNativeVisibility(bool visible)
	{
		nint hwnd = TryGetWindowHandle();
		if (hwnd == 0)
		{
			// Hiding is Windows-only, so elsewhere there is nothing to hide, but a minimized or
			// buried window can still be restored and raised through the windowing backend.
			if (visible && window is not null)
			{
				Invoker.Invoke(RestoreAndFocus);
			}

			return;
		}

		if (visible)
		{
			NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
			NativeMethods.SetForegroundWindow(hwnd);

			// Showing a hidden window creates a new taskbar button, which starts from the class icon.
			Invoker.Invoke(ReapplyWindowIcon);
		}
		else
		{
			NativeMethods.ShowWindow(hwnd, NativeMethods.SW_HIDE);
		}
	}

	/// <summary>
	/// Restores a minimized window and asks the windowing backend to focus it, on the window thread.
	/// </summary>
	/// <remarks>
	/// The fallback <see cref="Show"/> uses where there is no Win32 handle. Whether the window
	/// actually comes forward is the compositor's call: X11 window managers generally allow it,
	/// while Wayland compositors may only mark the window as wanting attention. Internal so it can
	/// be tested against a stand-in window.
	/// </remarks>
	internal static void RestoreAndFocus()
	{
		if (window is null)
		{
			return;
		}

		if (window.WindowState == WindowLayoutState.Minimized)
		{
			window.WindowState = WindowLayoutState.Normal;
		}

		window.Focus();
	}

	/// <summary>
	/// Subclasses the native window so the close button hides the window instead of
	/// destroying it. Windows-only; a no-op on other platforms or if the native handle
	/// is unavailable.
	/// </summary>
	internal static void InstallHideOnCloseHook()
	{
		nint hwnd = TryGetWindowHandle();
		if (hwnd == 0)
		{
			return;
		}

		try
		{
			// Keep the delegate referenced for the lifetime of the window so it isn't collected.
			hideOnCloseProc = HideOnCloseWindowProc;
			nint procPtr = Marshal.GetFunctionPointerForDelegate(hideOnCloseProc);
			originalWindowProc = NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWLP_WNDPROC, procPtr);
		}
		catch (Exception ex) when (ex is EntryPointNotFoundException or DllNotFoundException)
		{
			// Older/32-bit Windows may not export SetWindowLongPtrW; fall back to normal close.
			hideOnCloseProc = null;
			DebugLogger.Log($"InstallHideOnCloseHook: hook not installed ({ex.Message}); close will exit normally.");
		}
	}

	private static nint HideOnCloseWindowProc(nint hWnd, uint msg, nint wParam, nint lParam)
	{
		if (msg == NativeMethods.WM_CLOSE)
		{
			// Consume the close: hide instead of letting the windowing backend tear down.
			userHidden = true;
			NativeMethods.ShowWindow(hWnd, NativeMethods.SW_HIDE);
			return 0;
		}

		return NativeMethods.CallWindowProc(originalWindowProc, hWnd, msg, wParam, lParam);
	}

	/// <summary>
	/// Shows the application window, restoring it from a minimized or hidden state and
	/// bringing it to the foreground. Safe to call from any thread.
	/// </summary>
	public static void Show()
	{
		userHidden = false;
		ApplyNativeVisibility(true);
	}

	/// <summary>
	/// Hides the application window without stopping the render loop, so it can be shown
	/// again later with <see cref="Show"/>. Safe to call from any thread.
	/// </summary>
	public static void Hide()
	{
		userHidden = true;
		ApplyNativeVisibility(false);
	}

	/// <summary>
	/// Switches the window into overlay mode: borderless, always-on-top, and whole-window
	/// translucent, with optional click-through. Safe to call every frame to keep the opacity
	/// and click-through in sync with live settings; the underlying window styles are only
	/// touched when something actually changes.
	/// <para>
	/// Overlay styling is implemented on Windows. On other platforms <see cref="IsOverlayActive"/>
	/// still reflects the request (so overlay frame-rate throttling via
	/// <see cref="ImGuiAppPerformanceSettings.OverlayFps"/> still applies) but the window is not
	/// restyled. Call from the thread that owns the render window (e.g. from <see cref="ImGuiAppConfig.OnRender"/>).
	/// </para>
	/// </summary>
	/// <param name="opacity">Whole-window opacity, clamped to 0.2 (faint) – 1.0 (opaque).</param>
	/// <param name="clickThrough">When true, mouse input passes through to whatever is behind the overlay.</param>
	public static void EnableOverlay(float opacity = 1.0f, bool clickThrough = false)
	{
		bool wasActive = overlayChrome.IsActive;

		// Snapshot the window on the transition into overlay (EnableOverlay is safe to call every
		// frame, so only the first call records it) so DisableOverlay can restore it exactly.
		if (!wasActive && window is not null)
		{
			preOverlayWindowState = new()
			{
				Size = new(window.Size.X, window.Size.Y),
				Pos = new(window.Position.X, window.Position.Y),
				LayoutState = window.WindowState,
			};
		}

		overlayChrome.Enable(TryGetWindowHandle(), opacity, clickThrough);

		// Dropping the title bar/border changes the client area; remap the canvas so the viewport
		// and consumer layout track the new drawable surface. Only needed on the initial transition.
		if (!wasActive)
		{
			RemapCanvas(Config);
		}
	}

	/// <summary>
	/// Locks the overlay to a corner of the active monitor's work area at the given offset and
	/// size. No-op unless overlay mode is active (see <see cref="EnableOverlay"/>). Re-applies
	/// only when the geometry changes, so it is cheap to call every frame. Windows-only;
	/// elsewhere the consumer is responsible for positioning.
	/// </summary>
	/// <param name="corner">Which work-area corner to anchor the overlay to.</param>
	/// <param name="offsetX">Horizontal inset (px) from the anchored corner.</param>
	/// <param name="offsetY">Vertical inset (px) from the anchored corner.</param>
	/// <param name="width">Overlay width in pixels (minimum 200).</param>
	/// <param name="height">Overlay height in pixels (minimum 140).</param>
	public static void SetOverlayGeometry(OverlayCorner corner, int offsetX, int offsetY, int width, int height) =>
		overlayChrome.SetGeometry(TryGetWindowHandle(), corner, offsetX, offsetY, width, height);

	/// <summary>
	/// Leaves overlay mode and restores the decorated, non-topmost, opaque window — including the
	/// size, position, and layout state it had before <see cref="EnableOverlay"/> was called — then
	/// remaps the canvas to the restored surface. Safe to call repeatedly (including when overlay
	/// mode was never entered).
	/// </summary>
	public static void DisableOverlay()
	{
		bool wasActive = overlayChrome.IsActive;

		overlayChrome.Disable();

		if (wasActive)
		{
			// Put the window back the way it was before overlay mode, then remap the canvas so the
			// viewport and consumer layout track the restored drawable surface.
			RestorePreOverlayWindowState();
			RemapCanvas(Config);
		}
	}

	/// <summary>
	/// Restores the window to the size, position, and layout state captured when overlay mode was
	/// last entered (see <see cref="EnableOverlay"/>). No-op if nothing was captured or the window
	/// is unavailable.
	/// </summary>
	private static void RestorePreOverlayWindowState()
	{
		if (window is null || preOverlayWindowState is null)
		{
			return;
		}

		ImGuiAppWindowState state = preOverlayWindowState;
		preOverlayWindowState = null;

		window.WindowState = state.LayoutState;

		// Size and position only matter for a normal window; a maximized/fullscreen layout state
		// already dictates the geometry.
		if (state.LayoutState == WindowLayoutState.Normal)
		{
			window.Size = new((int)state.Size.X, (int)state.Size.Y);
			window.Position = new((int)state.Pos.X, (int)state.Pos.Y);
		}
	}

	internal static void SetupWindowResizeHandler(ImGuiAppConfig config) =>
		window!.FramebufferResize += _ => RemapCanvas(config);

	/// <summary>
	/// Re-syncs the renderer and consumer layout to the window's current drawable surface:
	/// updates the GL viewport, captures the normal-window geometry, refreshes the DPI scale,
	/// handles any GL context change, schedules a position-validation pass, and notifies the
	/// consumer via <see cref="ImGuiAppConfig.OnMoveOrResize"/>.
	/// <para>
	/// Shared by the framebuffer-resize event and by overlay enter/exit
	/// (<see cref="EnableOverlay"/> / <see cref="DisableOverlay"/>), since toggling the borderless
	/// overlay chrome changes the client area out from under the renderer just like a user resize.
	/// No-op when the window is unavailable (e.g. before it is created, or in tests).
	/// </para>
	/// </summary>
	internal static void RemapCanvas(ImGuiAppConfig config)
	{
		if (window is null)
		{
			return;
		}

		gl?.Viewport(0, 0, window.FramebufferSize.X, window.FramebufferSize.Y);
		CaptureWindowNormalState();
		UpdateDpiScale();
		CheckAndHandleContextChange();

		// Force validation on next update cycle since the drawable surface changed.
		ForceWindowPositionValidation();

		config.OnMoveOrResize?.Invoke();
	}

	internal static void SetupWindowMoveHandler(ImGuiAppConfig config)
	{
		window!.Move += (p) =>
		{
			CaptureWindowNormalState();
			RefreshHdrDisplay();
			UpdateDpiScale();
			CheckAndHandleContextChange();

			// Force validation on next update cycle since window may have moved to different monitor
			ForceWindowPositionValidation();

			config.OnMoveOrResize?.Invoke();
		};
	}

	internal static void UpdateWindowPerformance()
	{
		ImGuiAppPerformanceSettings settings = Config.PerformanceSettings;

		if (!settings.EnableThrottledRendering)
		{
			return;
		}

		// Skip throttling during PID auto-tuning to maintain consistent target frame rate
		(bool isTuningActive, _, _, _, _) = frameLimiter.GetTuningStatus();
		if (isTuningActive)
		{
			return;
		}

		// Overlay mode runs at its own dedicated rate. An always-on-top overlay is usually
		// unfocused and may report as "not visible" to some backends, which would otherwise
		// throttle it to a crawl — yet it typically shows live, continuously-updating data.
		// So while overlay mode is active we bypass the focus/idle/visibility reductions and
		// use OverlayFps directly.
		if (IsOverlayActive)
		{
			IsIdle = false;
			targetFrameTimeMs = settings.OverlayFps > 0 ? (1000.0 / settings.OverlayFps) : 10000.0;
			return;
		}

		// Update idle state if idle detection is enabled
		if (settings.EnableIdleDetection)
		{
			double timeSinceLastInput = (DateTime.UtcNow - lastInputTime).TotalSeconds;

			// An animation still in flight counts as activity, the way recent input does, so a
			// fling or a sliding panel that outlasts the idle timeout does not drop to IdleFps
			// partway through. The request is taken every time so a stale one cannot linger.
			bool animating = AnimationActivity.TakeRequest();
			IsIdle = !animating && timeSinceLastInput >= settings.IdleTimeoutSeconds;
		}
		else
		{
			IsIdle = false;
		}

		// Evaluate all throttling conditions and select the lowest frame rate
		List<(double fps, string reason)> candidateRates = [];

		// Add focused/unfocused rate
		if (IsFocused)
		{
			candidateRates.Add((settings.FocusedFps, "Focused"));
		}
		else
		{
			candidateRates.Add((settings.UnfocusedFps, "Unfocused"));
		}

		// Add idle rate if applicable
		if (IsIdle && settings.EnableIdleDetection)
		{
			candidateRates.Add((settings.IdleFps, "Idle"));
		}

		// Add not visible rate if applicable
		if (!IsVisible)
		{
			candidateRates.Add((settings.NotVisibleFps, "Not Visible"));
		}

		// Select the lowest frame rate
		(double targetFps, string _) = candidateRates
			.OrderBy(rate => rate.fps)
			.First();

		// Update target frame time (convert FPS to milliseconds per frame)
		double newTargetFrameTimeMs = targetFps > 0 ? (1000.0 / targetFps) : 10000.0; // Cap at 10 seconds for very low FPS
		targetFrameTimeMs = newTargetFrameTimeMs;
	}

	internal static void SetupWindowUpdateHandler(ImGuiAppConfig config)
	{
		window!.Update += (delta) =>
		{
			if (!controller?.FontsConfigured ?? true)
			{
				throw new InvalidOperationException("Fonts are not configured before Update()");
			}

			// Enforce a deferred start-hidden request. SDL shows the window during
			// initialization (over the first few frames), so re-hide each tick until the OS
			// confirms it is hidden, then enable visibility throttling. Enforcement runs at
			// the normal frame rate (userHidden stays false until confirmed) so any flash is
			// at most a frame or two.
			if (startHiddenPending)
			{
				nint h = TryGetWindowHandle();
				if (h != 0)
				{
					if (NativeMethods.IsWindowVisible(h))
					{
						NativeMethods.ShowWindow(h, NativeMethods.SW_HIDE);
					}
					else
					{
						startHiddenPending = false;
						userHidden = true;
					}
				}
			}

			ReapplyWindowIconOnceShown(TryGetWindowHandle());

			EnsureWindowPositionIsValid();
			UpdateWindowPerformance();
			UpdatePerformanceMonitoring((float)delta);

			controller?.Update((float)delta);
			config.OnUpdate?.Invoke((float)delta);
			Invoker.DoInvokes();
		};
	}

	internal static void SetupWindowRenderHandler(ImGuiAppConfig config)
	{
		window!.Render += delta =>
		{
			if (!controller?.FontsConfigured ?? true)
			{
				throw new InvalidOperationException("Fonts are not configured before Render()");
			}

			BeginPresentedFrame();

			RenderFrameContents(config, (float)delta);

			controller?.Render();
			EndPresentedFrame();

			// Apply sleep-based frame rate limiting
			ApplyFrameRateLimit();
		};
	}

	/// <summary>
	/// Runs the application-facing part of one frame: the frame wrapper, the application menu, the
	/// application's render callback, and the performance monitor. It does not begin or end an ImGui
	/// frame and does not present anything, so a host that drives frames itself supplies those.
	/// </summary>
	/// <remarks>
	/// Public so a host can render frames outside <see cref="Start(ImGuiAppConfig)"/>, which is how
	/// the headless test harness in ktsu.ImGui.App.Testing drives an application. Sharing this method
	/// rather than reimplementing it is the point: a harness that reproduced the frame body would be
	/// testing its own copy instead of the code that ships. Call
	/// <see cref="BeginExternalFrameSession()"/> first.
	/// </remarks>
	/// <param name="config">The configuration supplying the render callbacks.</param>
	/// <param name="delta">Seconds elapsed since the previous frame.</param>
	public static void RenderFrameContents(ImGuiAppConfig config, float delta)
	{
		Ensure.NotNull(config);

		RenderWithScaling(() =>
		{
			using ScopedAction? frameWrapper = config.FrameWrapperFactory.Invoke();
			RenderAppMenu(config.OnAppMenu, config.BuiltInMenus);
			RenderWindowContents(config.OnRender, delta);
			RenderPerformanceMonitor();
		});
	}

	/// <summary>
	/// Prepares the shared state a host needs before driving frames itself, without creating a
	/// window or a render context.
	/// </summary>
	/// <remarks>
	/// <see cref="Invoker"/> is otherwise assigned only by <see cref="Start(ImGuiAppConfig)"/>, so
	/// work marshaled from a worker thread would have nowhere to run and would be lost silently.
	/// The invoker binds to the calling thread, so call this from the thread that will drive frames.
	/// </remarks>
	/// <exception cref="InvalidOperationException">A session is already active.</exception>
	public static void BeginExternalFrameSession()
	{
		if (Invoker is not null)
		{
			throw new InvalidOperationException(
				"An ImGuiApp session is already active. A second session would replace the invoker the first one is using.");
		}

		Invoker = new();
	}

	/// <summary>
	/// Prepares the shared state a host needs before driving frames itself, and installs the
	/// renderer that host draws with.
	/// </summary>
	/// <remarks>
	/// The parameterless overload leaves no backend installed, which is correct for a host that
	/// never uploads a texture but fatal for one that does: <see cref="CreateTexture(ReadOnlySpan{byte}, int, int)"/>,
	/// <see cref="UpdateTexture(ImGuiAppTextureInfo, ReadOnlySpan{byte}, int, int)"/> and <see cref="DeleteTexture(nint)"/> all route through the
	/// backend and throw without one. An application that shows an image it generated — rather than
	/// one loaded from a file — reaches exactly that path, so a host that intends to render such an
	/// application supplies its renderer here.
	/// </remarks>
	/// <param name="backend">The renderer this session's frames are drawn with.</param>
	/// <exception cref="ArgumentNullException"><paramref name="backend"/> is null.</exception>
	/// <exception cref="InvalidOperationException">A session is already active.</exception>
	public static void BeginExternalFrameSession(IRendererBackend backend)
	{
		Ensure.NotNull(backend);
		BeginExternalFrameSession();
		renderer = backend;
	}

	/// <summary>
	/// Asks the installed renderer backend whether it can also draw 3D geometry.
	/// </summary>
	/// <param name="renderer3D">The 3D renderer, when one is available.</param>
	/// <returns>
	/// <see langword="true"/> when the installed backend implements <see cref="IRenderer3D"/>.
	/// <see langword="false"/> when it does not, or when no backend is installed at all.
	/// </returns>
	/// <remarks>
	/// <para>
	/// <see cref="IRenderer3D"/> is an opt-in extension rather than part of
	/// <see cref="IRendererBackend"/>, so a backend advertises it by implementing it and this is
	/// how a caller finds out. A caller checks once and keeps the result for the life of the
	/// session; it cannot change while a backend is installed.
	/// </para>
	/// <para>
	/// A <see langword="false"/> is an ordinary answer and not a fault — it is what a backend
	/// without a 3D path is supposed to say, and the caller falls back to uploading pixels it
	/// rasterized itself through <see cref="CreateTexture(ReadOnlySpan{byte}, int, int)"/>.
	/// </para>
	/// </remarks>
	public static bool TryGetRenderer3D([NotNullWhen(true)] out IRenderer3D? renderer3D)
	{
		renderer3D = renderer as IRenderer3D;
		return renderer3D is not null;
	}

	/// <summary>
	/// Turns on ImGui extensions after launch, adding them to those
	/// <see cref="ImGuiAppConfig.Extensions"/> already set up.
	/// </summary>
	/// <remarks>
	/// <para>
	/// This is for an application that launches with fewer extensions than it may eventually draw
	/// with, to keep their start-up cost off the launch path: launch with
	/// <see cref="ImGuiAppExtensions.None"/>, then enable <see cref="ImGuiAppExtensions.ImNodes"/>
	/// the first time a node editor opens. Each extension is set up exactly as it would have been at
	/// launch — probed, handed the ImGui context, and for ImNodes and ImPlot given a context of its
	/// own with the dark style — and extensions already on are left as they are.
	/// </para>
	/// <para>
	/// Call it on the render thread, between frames or inside <see cref="ImGuiAppConfig.OnRender"/>
	/// before the extension is drawn with. It is idempotent, so calling it every time a window opens
	/// is fine. It works the same under <c>ImGuiAppHarness</c>, which shares the ImGui context the
	/// same way the application does.
	/// </para>
	/// </remarks>
	/// <param name="extensions">The extensions to turn on.</param>
	/// <returns>
	/// Which of <paramref name="extensions"/> are ready to draw with. One asked for and missing from
	/// the result is not referenced by the application, and drawing with it faults in native code.
	/// <see cref="ImGuiExtensionManager.IsImNodesContextCreated"/> and its siblings answer the same
	/// question later.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	/// No application or harness has shared its ImGui context yet. Before launch, set
	/// <see cref="ImGuiAppConfig.Extensions"/> instead, which launch would otherwise replace.
	/// </exception>
	public static ImGuiAppExtensions EnableExtensions(ImGuiAppExtensions extensions)
	{
		if (!ImGuiExtensionManager.IsImGuiContextShared)
		{
			throw new InvalidOperationException(
				"No ImGui context has been shared with the extensions yet. Call EnableExtensions after launch, or set ImGuiAppConfig.Extensions before it.");
		}

		return ImGuiExtensionManager.Enable(extensions);
	}

	/// <summary>
	/// Releases the state established by <see cref="BeginExternalFrameSession()"/>.
	/// </summary>
	/// <remarks>
	/// The backend is released along with the invoker, but not disposed: the host supplied it and
	/// owns its lifetime, and a session that disposed it would break a host that runs a second
	/// session with the same renderer.
	/// </remarks>
	public static void EndExternalFrameSession()
	{
		Invoker = null!;
		renderer = null;
	}

	internal static void ApplyFrameRateLimit()
	{
		// Reset PID controller if target frame rate has changed
		if (Math.Abs(targetFrameTimeMs - previousTargetFrameTimeMs) > 0.1)
		{
			frameLimiter.Reset();
			previousTargetFrameTimeMs = targetFrameTimeMs;
		}

		// Use PID controller for accurate frame rate limiting
		frameLimiter.LimitFrameRate(targetFrameTimeMs);
	}

	internal static void RenderWithScaling(Action renderAction)
	{
		FindBestFontForAppearance(FontAppearance.DefaultFontName, FontAppearance.DefaultFontPointSize, out float bestFontSize);
		// The font's pixel size already carries both the DPI scale and the global accessibility scale
		// (see CalculateOptimalPixelSize), so the spacing scales by the same ratio and no further.
		float combinedScale = bestFontSize / FontAppearance.DefaultFontPointSize;
		using (new UIScaler(combinedScale))
		{
			RenderWithDefaultFont(renderAction);
		}
	}

	internal static void SetupWindowClosingHandler()
	{
		window!.Closing += () =>
		{
			if (!ShouldClose())
			{
				return;
			}

			CleanupWindowResources();
		};
	}

	/// <summary>
	/// Releases everything the window acquired, without touching the window itself.
	/// </summary>
	/// <remarks>
	/// A run loop can end three ways: a normal close, which raises the window's <c>Closing</c> event;
	/// an exception out of an <see cref="ImGuiAppConfig.OnRender"/> or
	/// <see cref="ImGuiAppConfig.OnUpdate"/> callback, which raises nothing; and an embedded session
	/// being disposed. Only the first raises <c>Closing</c>, so the other two have to reach this
	/// sequence through <see cref="TeardownWindow"/> instead. Keeping it in one place is what stops
	/// a path from being the one that forgets the pinned font memory.
	/// Every call here is idempotent, because on a normal close both the <c>Closing</c> handler and
	/// the teardown that follows the loop will run it.
	/// </remarks>
	internal static void CleanupWindowResources()
	{
		CleanupPinnedFontData();
		FontHelper.CleanupCustomFonts();
		CleanupHdrOutput();
		CleanupController();
		CleanupInputContext();
		CleanupOpenGL();
	}

	/// <summary>
	/// Consults <see cref="ImGuiAppConfig.OnClosing"/> and cancels the close if it declines.
	/// </summary>
	/// <remarks>
	/// Cancelling means clearing <see cref="IWindow.IsClosing"/>, which the windowing backend reads
	/// each iteration of the run loop; the loop therefore keeps running rather than unwinding. This
	/// has to happen before any teardown, because teardown is not reversible — freeing the font
	/// atlas and the GL context and then continuing to render would fault.
	/// </remarks>
	/// <returns><see langword="true"/> if the close should proceed; otherwise, <see langword="false"/>.</returns>
	internal static bool ShouldClose()
	{
		if (Config.OnClosing is null || Config.OnClosing())
		{
			return true;
		}

		// Only reached from the Closing handler, where the window necessarily exists.
		window!.IsClosing = false;
		return false;
	}

	/// <summary>
	/// Sets the window's title while the application is running.
	/// </summary>
	/// <remarks>
	/// <see cref="ImGuiAppConfig.Title"/> is read once when the window is created, so it cannot
	/// carry something that changes — the name of the open document, or whether it has unsaved
	/// changes. Safe to call from any thread, and safe to call every frame: the title is only
	/// written through to the window when it actually differs.
	/// </remarks>
	/// <param name="title">The new window title.</param>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="title"/> is null.</exception>
	public static void SetWindowTitle(string title)
	{
		Ensure.NotNull(title);

		if (window is null || string.Equals(window.Title, title, StringComparison.Ordinal))
		{
			return;
		}

		// The window can be torn down between this check and the invoke running on the window
		// thread, so re-check there rather than capturing the reference.
		Invoker.Invoke(() => ApplyWindowTitle(title));
	}

	/// <summary>
	/// Gets the window's current title, or the configured title if the window has not been created.
	/// </summary>
	public static string WindowTitle => window?.Title ?? Config.Title;

	/// <summary>
	/// Writes the title to the window, on the window thread.
	/// </summary>
	/// <remarks>
	/// The null check is not redundant with the one in <see cref="SetWindowTitle(string)"/>: called
	/// from another thread, that method queues this for the window thread rather than running it
	/// inline, and the window can be torn down in between. Internal rather than private so the
	/// dropped-write case can be tested directly.
	/// </remarks>
	/// <param name="title">The title to write.</param>
	internal static void ApplyWindowTitle(string title)
	{
		if (window is null)
		{
			return;
		}

		window.Title = title;
	}

	internal static void CleanupPinnedFontData()
	{
		// Free our font data handles since we own the data
		foreach (GCHandle handle in currentPinnedFontData)
		{
			try
			{
				if (handle.IsAllocated)
				{
					handle.Free();
				}
			}
			catch (InvalidOperationException)
			{
				// Handle was already freed, ignore
			}
		}

		currentPinnedFontData.Clear();

		// Free unmanaged font memory handles
		foreach (nint memoryHandle in currentFontMemoryHandles)
		{
			try
			{
				Marshal.FreeHGlobal(memoryHandle);
			}
			catch (ArgumentException)
			{
				// Handle was already freed or invalid, ignore
			}
		}

		currentFontMemoryHandles.Clear();
	}

	internal static void CleanupController()
	{
		controller?.Dispose();
		controller = null;
		renderer = null;
	}

	internal static void CleanupInputContext()
	{
		inputContext?.Dispose();
		inputContext = null;
	}

	internal static void CleanupOpenGL()
	{
		gl?.Dispose();
		gl = null;

		glProvider?.Dispose();
		glProvider = null;
	}

	/// <summary>
	/// Disposes the window and everything that hangs off it, then clears the static fields that
	/// referred to them.
	/// </summary>
	/// <remarks>
	/// Clearing <see cref="window"/> is what makes a later <see cref="Start(ImGuiAppConfig)"/>
	/// legal: the guard there reads the field, not a live window. Both the blocking run loop and
	/// the embedded session end here, so neither path can be the one that forgets a field.
	/// The individual cleanups are idempotent, which matters because the window's Closing handler
	/// has usually already run them by the time the run loop unwinds.
	/// </remarks>
	internal static void TeardownWindow()
	{
		CleanupWindowResources();

		window?.Dispose();
		window = null;
	}

	/// <summary>
	/// Runs the window's blocking loop and tears the window down once it returns.
	/// </summary>
	/// <remarks>
	/// The teardown is in a <see langword="finally"/> because an exception thrown by a consumer's
	/// render or update callback propagates straight out of <c>window.Run()</c>.
	/// A host that catches it around <see cref="Start(ImGuiAppConfig)"/> and carries on would
	/// otherwise leak the GL context, the controller, the input context and the pinned font memory
	/// once per faulted session, and be unable to start a second window because
	/// <see cref="window"/> still held the orphaned one.
	/// </remarks>
	internal static void RunWindowLoop()
	{
		DebugLogger.Log("ImGuiApp.Start: Starting window run loop");
		try
		{
			window!.Run();
			DebugLogger.Log("ImGuiApp.Start: Window run loop completed");
		}
		finally
		{
			TeardownWindow();
		}
	}

	/// <summary>
	/// Starts the ImGui application with the specified configuration.
	/// </summary>
	/// <param name="config">The configuration settings for the ImGui application.</param>
	public static void Start(ImGuiAppConfig config)
	{
		DebugLogger.Log("ImGuiApp.Start: Starting application");
		Ensure.NotNull(config);

		if (window != null)
		{
			throw new InvalidOperationException("Application is already running.");
		}

		AdjustConfigForStartup(config);

		DebugLogger.Log("ImGuiApp.Start: Creating invoker and setting config");
		Invoker = new();
		Config = config;

		DebugLogger.Log("ImGuiApp.Start: Validating config");
		ValidateConfig(config);

		DebugLogger.Log("ImGuiApp.Start: Setting DPI awareness");
		ForceDpiAware.Windows();

		DebugLogger.Log("ImGuiApp.Start: Initializing window");
		InitializeWindow(config);
		DebugLogger.Log("ImGuiApp.Start: Setting up window handlers");
		SetupWindowLoadHandler(config);
		SetupWindowResizeHandler(config);
		SetupWindowMoveHandler(config);
		SetupWindowUpdateHandler(config);
		SetupWindowRenderHandler(config);
		SetupWindowClosingHandler();
		SetupWindowFileDropHandler();

		window!.FocusChanged += (focused) => IsFocused = focused;

		if (!config.TestMode)
		{
			RunWindowLoop();
		}
	}

	internal static void AdjustConfigForStartup(ImGuiAppConfig config)
	{
		if (config.InitialWindowState.LayoutState == WindowLayoutState.Minimized)
		{
			// Automatically convert minimized state to normal to prevent startup issues
			// This commonly happens when restoring persisted window state
			config.InitialWindowState.LayoutState = WindowLayoutState.Normal;
			DebugLogger.Log("ImGuiApp.Start: Initial window state was minimized, automatically converted to normal for proper startup.");
		}
	}

	internal static void ValidateConfig(ImGuiAppConfig config)
	{
		if (!string.IsNullOrEmpty(config.IconPath) && !File.Exists(config.IconPath))
		{
			throw new FileNotFoundException("Icon file not found.", config.IconPath);
		}

		foreach (KeyValuePair<string, byte[]> font in config.Fonts)
		{
			if (string.IsNullOrEmpty(font.Key) || font.Value == null)
			{
				throw new ArgumentException("Font name and data must be specified.", nameof(config));
			}
		}

		if (config.DefaultFonts.Count == 0)
		{
			throw new ArgumentException("At least one default font must be specified in the configuration.", nameof(config));
		}

		foreach (KeyValuePair<string, byte[]> font in config.DefaultFonts)
		{
			if (string.IsNullOrEmpty(font.Key) || font.Value == null)
			{
				throw new ArgumentException("Default font name and data must be specified.", nameof(config));
			}
		}
	}

	internal static void RenderWithDefaultFont(Action action)
	{
		using (new FontAppearance(FontAppearance.DefaultFontName, FontAppearance.DefaultFontPointSize))
		{
			action();
		}
	}

	internal static void CaptureWindowNormalState()
	{
		// While overlay mode is active the window is borderless and corner-locked; that geometry is
		// not the user's "normal" window, so it must not overwrite the saved normal state (which is
		// what DisableOverlay restores to).
		if (!IsOverlayActive && window?.WindowState == WindowLayoutState.Normal)
		{
			LastNormalWindowState = new()
			{
				Size = new(window.Size.X, window.Size.Y),
				// A Wayland client cannot query where it is, and a tiling window manager moves the
				// window whenever the layout changes. Recording the reported position there would
				// overwrite the caller's saved geometry with a placeholder (typically 0,0) that
				// then gets persisted and restored on the next launch, so keep what we already had.
				Pos = CompositorOwnsWindowGeometry
					? LastNormalWindowState.Pos
					: new(window.Position.X, window.Position.Y),
				LayoutState = WindowLayoutState.Normal
			};
		}
	}

	/// <summary>
	/// Resolves a font by name and reports the pixel size it should be drawn at.
	/// </summary>
	/// <remarks>
	/// There is one registration per font rather than one per size, so this picks the face and the
	/// size rides along separately for the caller to pass to PushFont. Requesting a size no one has
	/// drawn before is not a miss: ImGui rasterizes it on demand.
	/// </remarks>
	/// <param name="name">The registered font name.</param>
	/// <param name="sizePoints">The desired size in points.</param>
	/// <param name="sizePixels">The pixel size to draw at, scaled for DPI and accessibility.</param>
	/// <returns>The resolved font, falling back to the default and then to the first registered font.</returns>
	internal static ImFontPtr FindBestFontForAppearance(string name, int sizePoints, out float sizePixels)
	{
		ImGuiIOPtr io = ImGui.GetIO();
		ImVector<ImFontPtr> fonts = io.Fonts.Fonts;

		sizePixels = CalculateOptimalPixelSize(sizePoints);

		if (FontIndices.TryGetValue(name, out int fontIndex))
		{
			return fonts[fontIndex];
		}

		if (FontIndices.TryGetValue("Default", out fontIndex))
		{
			return fonts[fontIndex];
		}

		return fonts[0];
	}

	// Cache to avoid checking every frame
	private static Vector2D<int>? lastCheckedWindowPosition;
	private static Vector2D<int>? lastCheckedWindowSize;
	private static bool needsPositionValidation = true;
	private static bool loggedCompositorOwnedGeometry;

	/// <summary>
	/// Gets the number of physical framebuffer pixels per window unit, per axis.
	/// </summary>
	/// <remarks>
	/// One on platforms that report the window in pixels (Windows, unscaled X11). Greater than one
	/// where the window is reported in logical units and the surface is scaled up: a Wayland
	/// surface under fractional or integer scaling, or a Retina display. ImGui works in framebuffer
	/// pixels, so anything the backend hands over in window units is multiplied by this.
	/// </remarks>
	internal static System.Numerics.Vector2 WindowToFramebufferScale
	{
		get
		{
			if (window is null || window.Size.X <= 0 || window.Size.Y <= 0)
			{
				return System.Numerics.Vector2.One;
			}

			Vector2D<int> framebuffer = window.FramebufferSize;
			return framebuffer.X <= 0 || framebuffer.Y <= 0
				? System.Numerics.Vector2.One
				: new((float)framebuffer.X / window.Size.X, (float)framebuffer.Y / window.Size.Y);
		}
	}

	/// <summary>
	/// Ensures the window is positioned on a visible monitor. This method provides improved
	/// multi-monitor support, better visibility detection, and performance optimizations.
	/// </summary>
	[SuppressMessage("Major Code Smell", "S1696:\"NullReferenceException\" should not be caught", Justification = "Deliberate defensive guard around the windowing backend's monitor API during window state transitions.")]
	internal static void EnsureWindowPositionIsValid()
	{
		// Early exit for invalid states
		if (window is null || window.WindowState == WindowLayoutState.Minimized)
		{
			return;
		}

		// The window manager decides where windows live: it has already placed this one somewhere
		// visible, the position we would read back is a placeholder, and moving or resizing the
		// window ourselves either does nothing (Wayland) or fights the tiler into a resize storm.
		if (CompositorOwnsWindowGeometry)
		{
			if (!loggedCompositorOwnedGeometry)
			{
				loggedCompositorOwnedGeometry = true;
				DebugLogger.Log("EnsureWindowPositionIsValid: Window manager owns geometry, skipping position validation");
			}

			return;
		}

		// Performance optimization: only check when position/size changes or forced
		if (!needsPositionValidation &&
			lastCheckedWindowPosition == window.Position &&
			lastCheckedWindowSize == window.Size)
		{
			return;
		}

		try
		{
			// Update cache
			lastCheckedWindowPosition = window.Position;
			lastCheckedWindowSize = window.Size;
			needsPositionValidation = false;

			// Get all available monitors for better multi-monitor support
			IMonitor[] availableMonitors = GetAvailableMonitors();
			if (availableMonitors.Length == 0)
			{
				DebugLogger.Log("EnsureWindowPositionIsValid: No monitors available, skipping validation");
				return;
			}

			// Check if window has sufficient visibility on any monitor
			IMonitor? bestMonitor = FindBestMonitorForWindow(window, availableMonitors);

			if (bestMonitor is null)
			{
				// Window is not sufficiently visible on any monitor - relocate it
				IMonitor targetMonitor = GetPrimaryMonitor(availableMonitors) ?? availableMonitors[0];
				RelocateWindowToMonitor(window, targetMonitor);
				DebugLogger.Log($"EnsureWindowPositionIsValid: Relocated window to monitor bounds {targetMonitor.Bounds}");
			}
			else if (window.Monitor != bestMonitor)
			{
				DebugLogger.Log($"EnsureWindowPositionIsValid: Window is visible on monitor {bestMonitor.Bounds}");
			}
		}
		catch (InvalidOperationException ex)
		{
			DebugLogger.Log($"EnsureWindowPositionIsValid: Error during validation - {ex.Message}");
			// Don't crash the application, just log the error
		}
		catch (NullReferenceException ex)
		{
			DebugLogger.Log($"EnsureWindowPositionIsValid: Error during validation - {ex.Message}");
			// Don't crash the application, just log the error
		}
	}

	/// <summary>
	/// Gets all available monitors from the windowing system.
	/// </summary>
	[SuppressMessage("Major Code Smell", "S1696:\"NullReferenceException\" should not be caught", Justification = "Deliberate defensive guard around the windowing backend's monitor API during window state transitions.")]
	private static IMonitor[] GetAvailableMonitors()
	{
		try
		{
			// Try to get monitors from the current window's context first
			if (window?.Monitor?.Bounds is not null)
			{
				// The windowing backend reports the display the window is on
				// In many cases, we only have access to the current monitor
				return [window.Monitor];
			}

			// Fallback: if no monitor available, return empty array
			return [];
		}
		catch (InvalidOperationException)
		{
			return [];
		}
		catch (NullReferenceException)
		{
			return [];
		}
	}

	/// <summary>
	/// Finds the monitor where the window has the most visibility.
	/// Returns null if the window is not sufficiently visible on any monitor.
	/// </summary>
	private static IMonitor? FindBestMonitorForWindow(IWindow window, IMonitor[] monitors)
	{
		if (monitors.Length == 0)
		{
			return null;
		}

		IMonitor? bestMonitor = null;
		int maxVisibleArea = 0;

		// Window rectangle
		Rectangle<int> windowRect = new(
			window.Position.X,
			window.Position.Y,
			window.Size.X,
			window.Size.Y);

		foreach (IMonitor monitor in monitors)
		{
			// Calculate intersection area with this monitor
			Rectangle<int> intersection = CalculateRectangleIntersection(windowRect, monitor.Bounds);
			int visibleArea = intersection.Size.X * intersection.Size.Y;

			if (visibleArea > maxVisibleArea)
			{
				maxVisibleArea = visibleArea;
				bestMonitor = monitor;
			}
		}

		// Require at least 25% of the window to be visible (or minimum 100x100 pixels)
		int windowArea = windowRect.Size.X * windowRect.Size.Y;
		int minimumVisibleArea = Math.Max(10000, windowArea / 4); // 100x100 or 25% of window

		return maxVisibleArea >= minimumVisibleArea ? bestMonitor : null;
	}

	/// <summary>
	/// Gets the primary monitor from the available monitors.
	/// </summary>
	private static IMonitor? GetPrimaryMonitor(IMonitor[] monitors) =>
		// The windowing backend reports the monitor associated with the window
		// For now, we'll use the first monitor as primary
		monitors.Length > 0 ? monitors[0] : null;

	/// <summary>
	/// Relocates the window to the specified monitor, preserving the current window size
	/// unless it's too large for the target monitor.
	/// </summary>
	private static void RelocateWindowToMonitor(IWindow window, IMonitor monitor)
	{
		Rectangle<int> monitorBounds = monitor.Bounds;
		Vector2D<int> currentSize = window.Size;

		// Preserve current size if it fits, otherwise use default size
		Vector2D<int> newSize;
		if (currentSize.X <= monitorBounds.Size.X - 100 && currentSize.Y <= monitorBounds.Size.Y - 100)
		{
			// Current size fits with some margin - keep it
			newSize = currentSize;
		}
		else
		{
			// Current size is too large - use default size or fit to monitor
			ImGuiAppWindowState defaultState = new();
			int maxWidth = Math.Min((int)defaultState.Size.X, monitorBounds.Size.X - 100);
			int maxHeight = Math.Min((int)defaultState.Size.Y, monitorBounds.Size.Y - 100);
			newSize = new(Math.Max(640, maxWidth), Math.Max(480, maxHeight)); // Minimum 640x480
		}

		// Center the window on the target monitor
		Vector2D<int> halfSize = new(newSize.X / 2, newSize.Y / 2);
		Vector2D<int> centerPosition = monitorBounds.Center - halfSize;

		// Ensure the window is fully within the monitor bounds
		int posX = Math.Max(monitorBounds.Origin.X, Math.Min(centerPosition.X, monitorBounds.Origin.X + monitorBounds.Size.X - newSize.X));
		int posY = Math.Max(monitorBounds.Origin.Y, Math.Min(centerPosition.Y, monitorBounds.Origin.Y + monitorBounds.Size.Y - newSize.Y));

		// Apply the new position and size
		window.Size = newSize;
		window.Position = new(posX, posY);
		window.WindowState = WindowLayoutState.Normal;

		DebugLogger.Log($"EnsureWindowPositionIsValid: Repositioned window to ({posX}, {posY}) with size ({newSize.X}, {newSize.Y})");
	}

	/// <summary>
	/// Calculates the intersection rectangle of two rectangles.
	/// </summary>
	private static Rectangle<int> CalculateRectangleIntersection(
		Rectangle<int> rect1,
		Rectangle<int> rect2)
	{
		int left = Math.Max(rect1.Origin.X, rect2.Origin.X);
		int top = Math.Max(rect1.Origin.Y, rect2.Origin.Y);
		int right = Math.Min(rect1.Origin.X + rect1.Size.X, rect2.Origin.X + rect2.Size.X);
		int bottom = Math.Min(rect1.Origin.Y + rect1.Size.Y, rect2.Origin.Y + rect2.Size.Y);

		// If rectangles don't intersect, return empty rectangle
		if (left >= right || top >= bottom)
		{
			return new Rectangle<int>(0, 0, 0, 0);
		}

		return new Rectangle<int>(left, top, right - left, bottom - top);
	}

	/// <summary>
	/// Forces the window position validation to run on the next update cycle.
	/// Call this when monitor configuration may have changed.
	/// </summary>
	internal static void ForceWindowPositionValidation()
	{
		needsPositionValidation = true;
		DebugLogger.Log("EnsureWindowPositionIsValid: Forced validation requested");
	}

	/// <summary>
	/// Renders the application menu using the provided delegate, followed by the built-in menus asked for.
	/// </summary>
	/// <param name="menuDelegate">The delegate to render the menu.</param>
	/// <param name="builtInMenus">The built-in menus to append after the delegate's.</param>
	internal static void RenderAppMenu(Action? menuDelegate, ImGuiAppMenus builtInMenus)
	{
		if (menuDelegate is not null && ImGui.BeginMainMenuBar())
		{
			menuDelegate();

			if (builtInMenus.HasFlag(ImGuiAppMenus.Accessibility))
			{
				RenderAccessibilityMenu();
			}

			if (builtInMenus.HasFlag(ImGuiAppMenus.Debug))
			{
				RenderDebugMenu();
			}

			ImGui.EndMainMenuBar();
		}
	}

	/// <summary>
	/// Renders the Accessibility submenu with UI scale options.
	/// </summary>
	private static void RenderAccessibilityMenu()
	{
		if (ImGui.BeginMenu("Accessibility"))
		{
			ImGui.Text("UI Scale:");
			ImGui.Separator();

			if (ImGui.MenuItem("75%", "", Math.Abs(GlobalScale - 0.75f) < 0.01f))
			{
				SetGlobalScale(0.75f);
			}

			if (ImGui.MenuItem("100%", "", Math.Abs(GlobalScale - 1.0f) < 0.01f))
			{
				SetGlobalScale(1.0f);
			}

			if (ImGui.MenuItem("125%", "", Math.Abs(GlobalScale - 1.25f) < 0.01f))
			{
				SetGlobalScale(1.25f);
			}

			if (ImGui.MenuItem("150%", "", Math.Abs(GlobalScale - 1.5f) < 0.01f))
			{
				SetGlobalScale(1.5f);
			}

			if (ImGui.MenuItem("175%", "", Math.Abs(GlobalScale - 1.75f) < 0.01f))
			{
				SetGlobalScale(1.75f);
			}

			if (ImGui.MenuItem("200%", "", Math.Abs(GlobalScale - 2.0f) < 0.01f))
			{
				SetGlobalScale(2.0f);
			}

			ImGui.EndMenu();
		}
	}

	/// <summary>
	/// Renders the Debug submenu with diagnostic window toggles.
	/// </summary>
	private static void RenderDebugMenu()
	{
		if (ImGui.BeginMenu("Debug"))
		{
			if (ImGui.MenuItem("Show ImGui Demo", "", showImGuiDemo))
			{
				showImGuiDemo = !showImGuiDemo;
			}

			if (ImGui.MenuItem("Show ImGui Metrics", "", showImGuiMetrics))
			{
				showImGuiMetrics = !showImGuiMetrics;
			}

			if (ImGui.MenuItem("Show Performance Monitor", "", showPerformanceMonitor))
			{
				showPerformanceMonitor = !showPerformanceMonitor;
			}

			ImGui.EndMenu();
		}
	}

	/// <summary>
	/// Renders the main window contents and handles ImGui demo and metrics windows.
	/// </summary>
	/// <param name="tickDelegate">The delegate to render the main window contents.</param>
	/// <param name="dt">The delta time since the last frame.</param>
	internal static void RenderWindowContents(Action<float>? tickDelegate, float dt)
	{
		bool b = true;
		ImGui.SetNextWindowSize(ImGui.GetMainViewport().WorkSize, ImGuiCond.Always);
		ImGui.SetNextWindowPos(ImGui.GetMainViewport().WorkPos);
		ImGuiStylePtr style = ImGui.GetStyle();
		System.Numerics.Vector4 borderColor = style.Colors[(int)ImGuiCol.Border];
		if (ImGui.Begin("##mainWindow", ref b, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings))
		{
			style.Colors[(int)ImGuiCol.Border] = borderColor;
			tickDelegate?.Invoke(dt);
		}

		ImGui.End();

		if (showImGuiDemo)
		{
			ImGui.ShowDemoWindow(ref showImGuiDemo);
		}

		if (showImGuiMetrics)
		{
			ImGui.ShowMetricsWindow(ref showImGuiMetrics);
		}
	}

	/// <summary>
	/// Sets the window icon using the specified icon file path. On macOS, this also sets the application dock icon.
	/// </summary>
	/// <param name="iconPath">The file path to the icon image.</param>
	public static void SetWindowIcon(string iconPath)
	{
		ImagePixels sourceImage = ImageDecoder.Load(iconPath);

		int[] iconSizes = [128, 64, 48, 32, 28, 24, 22, 20, 18, 16];

		// Crop once: every size is scaled from the same square, so the framing is identical across them.
		ImagePixels square = sourceImage.CropToSquare();

		// Scaling ten icons straight from a large source touches every source pixel ten times. One
		// reduction to twice the largest icon costs a single pass and leaves enough detail that none
		// of the sizes below is ever upscaled.
		int workingSize = iconSizes[0] * 2;
		if (square.Width > workingSize)
		{
			square = square.Resize(workingSize, workingSize);
		}

		List<RawImage> icons = [];

		foreach (int size in iconSizes)
		{
			ImagePixels resized = square.Resize(size, size);

			// RawImage keeps the data, so it gets the resized image's own buffer rather than a
			// pooled one.
			icons.Add(new(size, size, new Memory<byte>(resized.GetBuffer())));
		}

		_ = TrySetMacOSApplicationIcon(iconPath);
		windowIcons = [.. icons];

		// An application that sets its icon after launch, as one drawing it on a worker does, may still
		// land before the window is shown, so it gets the same second application once visible as an
		// icon from the configuration. Applied again to a window already showing, it changes nothing.
		windowIconReapplyPending = OperatingSystem.IsWindows();
		Invoker.Invoke(ReapplyWindowIcon);
	}

	/// <summary>
	/// Applies the icons from the last <see cref="SetWindowIcon"/> call to the window again. Each call
	/// gives the window new native icon handles, and that change is what the Windows taskbar responds
	/// to. Does nothing before an icon has been set.
	/// </summary>
	internal static void ReapplyWindowIcon()
	{
		if (windowIcons is { } icons)
		{
			window?.SetWindowIcon(icons);
		}
	}

	/// <summary>
	/// Applies the icon again once the window is visible, so its taskbar button exists to pick it up.
	/// Called every update tick, because the window is shown over the first few frames rather than at a
	/// fixed point, and does nothing unless <see cref="windowIconReapplyPending"/> is set.
	/// </summary>
	/// <param name="hwnd">The native window handle, or zero when it is not available yet.</param>
	internal static void ReapplyWindowIconOnceShown(nint hwnd)
	{
		if (!windowIconReapplyPending || hwnd == 0 || !NativeMethods.IsWindowVisible(hwnd))
		{
			return;
		}

		windowIconReapplyPending = false;
		ReapplyWindowIcon();
	}

	[ExcludeFromCodeCoverage(Justification = "Native AppKit Objective-C interop is host/platform dependent; unit tests cover the public SetWindowIcon behavior and non-macOS branch.")]
	internal static bool TrySetMacOSApplicationIcon(string iconPath)
	{
		if (!OperatingSystem.IsMacOS())
		{
			return false;
		}

		nint nsApplicationClass = NativeMethods.objc_getClass("NSApplication");
		nint nsImageClass = NativeMethods.objc_getClass("NSImage");
		nint nsStringClass = NativeMethods.objc_getClass("NSString");
		if (nsApplicationClass == nint.Zero || nsImageClass == nint.Zero || nsStringClass == nint.Zero)
		{
			return false;
		}

		nint allocSelector = NativeMethods.sel_registerName("alloc");
		nint releaseSelector = NativeMethods.sel_registerName("release");
		nint initWithUtf8StringSelector = NativeMethods.sel_registerName("initWithUTF8String:");
		nint initWithContentsOfFileSelector = NativeMethods.sel_registerName("initWithContentsOfFile:");
		nint sharedApplicationSelector = NativeMethods.sel_registerName("sharedApplication");
		nint setApplicationIconImageSelector = NativeMethods.sel_registerName("setApplicationIconImage:");

		nint utf8Path = Marshal.StringToCoTaskMemUTF8(iconPath);
		nint nsString = nint.Zero;
		nint nsImage = nint.Zero;
		try
		{
			nint nsStringAlloc = NativeMethods.objc_msgSend(nsStringClass, allocSelector);
			nsString = NativeMethods.objc_msgSend(nsStringAlloc, initWithUtf8StringSelector, utf8Path);
			if (nsString == nint.Zero)
			{
				return false;
			}

			nint nsImageAlloc = NativeMethods.objc_msgSend(nsImageClass, allocSelector);
			nsImage = NativeMethods.objc_msgSend(nsImageAlloc, initWithContentsOfFileSelector, nsString);
			if (nsImage == nint.Zero)
			{
				return false;
			}

			nint sharedApplication = NativeMethods.objc_msgSend(nsApplicationClass, sharedApplicationSelector);
			if (sharedApplication == nint.Zero)
			{
				return false;
			}

			_ = NativeMethods.objc_msgSend(sharedApplication, setApplicationIconImageSelector, nsImage);
			return true;
		}
		finally
		{
			if (nsImage != nint.Zero)
			{
				_ = NativeMethods.objc_msgSend(nsImage, releaseSelector);
			}

			if (nsString != nint.Zero)
			{
				_ = NativeMethods.objc_msgSend(nsString, releaseSelector);
			}

			Marshal.FreeCoTaskMem(utf8Path);
		}
	}

	internal static readonly ArrayPool<byte> _bytePool = ArrayPool<byte>.Shared;

	/// <summary>
	/// Gets or loads a texture from the specified file path with optimized memory usage.
	/// </summary>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui texture interop; pointer is scoped to the call and not retained.")]
	public static ImGuiAppTextureInfo GetOrLoadTexture(AbsoluteFilePath path)
	{
		// Check if the texture is already loaded
		if (Textures.TryGetValue(path, out ImGuiAppTextureInfo? existingTexture))
		{
			return existingTexture;
		}

		// Decoding stays off the invoker thread: it is the expensive half, it touches no GPU state,
		// and moving it inside the Invoke below would drag every background load onto the render
		// thread. Two threads racing the same path may each decode once, which costs CPU but leaks
		// nothing.
		ImagePixels image = ImageDecoder.Load(path);

		ImGuiAppTextureInfo? loadedTexture = null;

		UseImageBytes(image, bytes =>
		{
			// Upload and publish happen together inside one Invoke, so the invoker thread is the
			// single place a texture for a given path can be created. Invoke bodies never overlap:
			// on the invoker thread they run inline, and from every other thread they are queued and
			// drained one at a time, so the miss re-check below cannot be raced.
			//
			// Checking the cache outside this body - as this method used to - let two threads racing
			// the same uncached path both miss, both upload a separate GPU texture, and both assign
			// Textures[path]. Only the last assignment was reachable; the other handle was invisible
			// to DeleteTexture, CleanupAllTextures and ReloadAllTextures, and leaked for the life of
			// the GL context.
			loadedTexture = Invoker.Invoke(() =>
			{
				if (Textures.TryGetValue(path, out ImGuiAppTextureInfo? publishedTexture))
				{
					return publishedTexture;
				}

				nint textureId = UploadTextureRGBA(bytes, image.Width, image.Height);
				ImTextureRef textureRef;
				unsafe
				{
					textureRef = new ImTextureRef(default, textureId);
				}

				ImGuiAppTextureInfo textureInfo = new()
				{
					Path = path,
					Width = image.Width,
					Height = image.Height,
					TextureId = textureId,
					TextureRef = textureRef
				};

				Textures[path] = textureInfo;
				return textureInfo;
			});
		});

		return loadedTexture!;
	}

	/// <summary>
	/// Executes an action with temporary access to image bytes using pooled memory for efficiency.
	/// The bytes are returned to the pool after the action completes.
	/// </summary>
	/// <param name="image">The image to process.</param>
	/// <param name="action">The action to perform with the image bytes.</param>
	public static void UseImageBytes(ImagePixels image, Action<byte[]> action)
	{
		Ensure.NotNull(image);
		Ensure.NotNull(action);

		int bufferSize = image.ByteLength;

		// Rent buffer from pool
		byte[] pooledBuffer = _bytePool.Rent(bufferSize);
		try
		{
			// Copy the image data to the pooled buffer
			image.CopyPixelDataTo(pooledBuffer.AsSpan(0, bufferSize));

			// Execute the action with the pooled buffer
			action(pooledBuffer);
		}
		finally
		{
			// Always return the buffer to the pool
			_bytePool.Return(pooledBuffer);
		}
	}

	/// <summary>
	/// Tries to get a texture from the texture dictionary without loading it.
	/// </summary>
	/// <param name="path">The path to the texture file.</param>
	/// <param name="textureInfo">When this method returns, contains the texture information if the texture is found; otherwise, null.</param>
	/// <returns>true if the texture was found; otherwise, false.</returns>
	public static bool TryGetTexture(AbsoluteFilePath path, out ImGuiAppTextureInfo? textureInfo) => Textures.TryGetValue(path, out textureInfo);

	/// <summary>
	/// Tries to get a texture from the texture dictionary without loading it.
	/// </summary>
	/// <param name="path">The path to the texture file as a string.</param>
	/// <param name="textureInfo">When this method returns, contains the texture information if the texture is found; otherwise, null.</param>
	/// <returns>true if the texture was found; otherwise, false.</returns>
	public static bool TryGetTexture(string path, out ImGuiAppTextureInfo? textureInfo) => TryGetTexture(path.As<AbsoluteFilePath>(), out textureInfo);

	/// <summary>
	/// Uploads a texture to the GPU using the specified RGBA byte array, width, and height.
	/// </summary>
	internal static nint UploadTextureRGBA(byte[] bytes, int width, int height)
	{
		return Invoker.Invoke(() =>
		{
			if (renderer is null)
			{
				throw new InvalidOperationException("Renderer backend is not initialized.");
			}

			// The pooled buffer may be larger than the texture; only the first w*h*4 bytes are pixel data.
			int pixelByteCount = width * height * 4;
			return renderer.CreateTexture(bytes.AsSpan(0, pixelByteCount), width, height);
		});
	}

	/// <summary>
	/// Deletes the specified texture from the GPU.
	/// </summary>
	/// <param name="textureId">The GPU texture handle to delete (see <see cref="ImGuiAppTextureInfo.TextureId"/>).</param>
	/// <exception cref="InvalidOperationException">Thrown if the renderer backend is not initialized.</exception>
	public static void DeleteTexture(nint textureId)
	{
		Invoker.Invoke(() =>
		{
			if (renderer is null)
			{
				throw new InvalidOperationException("Renderer backend is not initialized.");
			}

			renderer.DeleteTexture(textureId);
			Textures.Where(x => x.Value.TextureId == textureId).ToList().ForEach(x => Textures.Remove(x.Key, out ImGuiAppTextureInfo? _));
		});
	}

	/// <summary>
	/// Deletes the specified texture from the GPU.
	/// </summary>
	/// <param name="textureInfo">The texture info containing the texture ID to delete.</param>
	/// <exception cref="InvalidOperationException">Thrown if the OpenGL context is not initialized.</exception>
	/// <exception cref="ArgumentNullException">Thrown if the textureInfo is null.</exception>
	public static void DeleteTexture(ImGuiAppTextureInfo textureInfo) => DeleteTexture(Ensure.NotNull(textureInfo).TextureId);

	/// <summary>
	/// Creates a GPU texture from pixels held in memory.
	/// </summary>
	/// <param name="rgba">Tightly packed RGBA8 pixels, <paramref name="width"/> * <paramref name="height"/> * 4 bytes.</param>
	/// <param name="width">Texture width in pixels.</param>
	/// <param name="height">Texture height in pixels.</param>
	/// <returns>Texture info owned by the caller.</returns>
	/// <remarks>
	/// Unlike <see cref="GetOrLoadTexture(AbsoluteFilePath)"/>, the returned texture is NOT tracked in the
	/// internal texture cache: it has no file path to reload from, so it is not restored by
	/// <c>ReloadAllTextures</c> after a renderer restart. The caller owns its lifetime, must call
	/// <see cref="DeleteTexture(ImGuiAppTextureInfo)"/>, and must re-upload its contents if the renderer restarts.
	/// For pixels in another layout or with padded rows, use
	/// <see cref="CreateTexture(ReadOnlySpan{byte}, int, int, PixelLayout, int)"/>.
	/// </remarks>
	/// <exception cref="ArgumentException">The span length does not equal width * height * 4.</exception>
	public static ImGuiAppTextureInfo CreateTexture(ReadOnlySpan<byte> rgba, int width, int height)
	{
		ValidatePixelSpan(rgba, width, height);
		return CreateTextureFromBuffer(rgba.ToArray(), width, height);
	}

	/// <summary>
	/// Creates a GPU texture from pixels held in memory in any <see cref="PixelLayout"/>, with or
	/// without padding at the end of each row.
	/// </summary>
	/// <param name="pixels">
	/// The source pixels: <paramref name="height"/> rows, each starting <paramref name="rowStride"/>
	/// bytes after the previous one. The buffer only has to reach the end of the last row's pixels.
	/// </param>
	/// <param name="width">Texture width in pixels.</param>
	/// <param name="height">Texture height in pixels.</param>
	/// <param name="layout">How each pixel is laid out in <paramref name="pixels"/>.</param>
	/// <param name="rowStride">
	/// Bytes from the start of one row to the start of the next, such as OpenCV's <c>Mat.Step()</c> or
	/// SkiaSharp's <c>RowBytes</c>. 0, the default, means rows are tightly packed.
	/// </param>
	/// <returns>Texture info owned by the caller, with the same lifetime rules as <see cref="CreateTexture(ReadOnlySpan{byte}, int, int)"/>.</returns>
	/// <remarks>
	/// The pixels are converted to RGBA8 on the CPU into a pooled buffer before upload; tightly packed
	/// <see cref="PixelLayout.Rgba8"/> skips the conversion.
	/// </remarks>
	/// <exception cref="ArgumentOutOfRangeException">
	/// A dimension is not positive, <paramref name="layout"/> is unknown, or <paramref name="rowStride"/>
	/// is negative or shorter than a row of pixels.
	/// </exception>
	/// <exception cref="ArgumentException"><paramref name="pixels"/> is too short for the geometry.</exception>
	public static ImGuiAppTextureInfo CreateTexture(ReadOnlySpan<byte> pixels, int width, int height, PixelLayout layout, int rowStride = 0)
	{
		int stride = PixelConverter.Validate(pixels, width, height, layout, rowStride);
		int rgbaByteCount = checked(width * height * 4);
		byte[] rgba = _bytePool.Rent(rgbaByteCount);
		try
		{
			PixelConverter.ToRgba8(pixels, width, height, layout, stride, rgba);
			return CreateTextureFromBuffer(rgba, width, height);
		}
		finally
		{
			_bytePool.Return(rgba);
		}
	}

	/// <summary>
	/// Replaces the contents of a texture created by <see cref="CreateTexture(ReadOnlySpan{byte}, int, int)"/>.
	/// </summary>
	/// <param name="textureInfo">The texture to update, as returned by one of the <c>CreateTexture</c> overloads.</param>
	/// <param name="rgba">Tightly packed RGBA8 pixels, <paramref name="width"/> * <paramref name="height"/> * 4 bytes.</param>
	/// <param name="width">Texture width in pixels.</param>
	/// <param name="height">Texture height in pixels.</param>
	/// <remarks>
	/// Falls back to deleting and recreating the texture when the size changes or the active renderer
	/// backend cannot update in place, mutating <paramref name="textureInfo"/> to carry the new handle. A
	/// texture that came from <see cref="GetOrLoadTexture(AbsoluteFilePath)"/> stays published in the
	/// path-keyed cache across that fallback, so
	/// <see cref="TryGetTexture(AbsoluteFilePath, out ImGuiAppTextureInfo?)"/> keeps finding it and
	/// <c>CleanupAllTextures</c> keeps owning it.
	/// <para>
	/// Safe to call from any thread, so a frame produced on a worker thread can be uploaded from
	/// there. The upload itself always runs on the window thread: from any other thread the call
	/// copies the pixels, waits for the next frame to perform the update, and returns once it has.
	/// Called from the window thread, the pixels go straight to the backend with no copy.
	/// </para>
	/// For pixels in another layout or with padded rows, use
	/// <see cref="UpdateTexture(ImGuiAppTextureInfo, ReadOnlySpan{byte}, int, int, PixelLayout, int)"/>.
	/// </remarks>
	/// <exception cref="ArgumentNullException"><paramref name="textureInfo"/> is null.</exception>
	/// <exception cref="ArgumentException">The span length does not equal width * height * 4.</exception>
	public static void UpdateTexture(ImGuiAppTextureInfo textureInfo, ReadOnlySpan<byte> rgba, int width, int height)
	{
		Ensure.NotNull(textureInfo);
		ValidatePixelSpan(rgba, width, height);

		// The in-place update touches the rendering context, so it has to run on the thread that owns
		// it, like every other upload here. Image-processing callers typically produce frames on a
		// worker thread; calling the backend directly from there issued GL calls with no current
		// context, which fail silently or corrupt state. On the owning thread the span goes straight
		// to the backend with no copy, which keeps the per-frame render-thread path allocation-free.
		if (IsOnInvokerThread)
		{
			bool sameSize = textureInfo.Width == width && textureInfo.Height == height;
			if (sameSize && renderer is not null && renderer.UpdateTexture(textureInfo.TextureId, rgba, width, height))
			{
				return;
			}

			// Already tried in place, so only the recreate is left. It needs an array, since a span
			// cannot be captured by the Invoke body that performs it.
			UpdateTextureFromBuffer(textureInfo, rgba.ToArray(), width, height, tryInPlace: false);
			return;
		}

		// A span cannot be captured by the Invoke body, so the pixels cross threads as a copy.
		UpdateTextureFromBuffer(textureInfo, rgba.ToArray(), width, height, tryInPlace: true);
	}

	/// <summary>
	/// Replaces the contents of a texture from pixels in any <see cref="PixelLayout"/>, with or without
	/// padding at the end of each row.
	/// </summary>
	/// <param name="textureInfo">The texture to update, as returned by one of the <c>CreateTexture</c> overloads.</param>
	/// <param name="pixels">
	/// The source pixels: <paramref name="height"/> rows, each starting <paramref name="rowStride"/>
	/// bytes after the previous one. The buffer only has to reach the end of the last row's pixels.
	/// </param>
	/// <param name="width">Texture width in pixels.</param>
	/// <param name="height">Texture height in pixels.</param>
	/// <param name="layout">How each pixel is laid out in <paramref name="pixels"/>.</param>
	/// <param name="rowStride">
	/// Bytes from the start of one row to the start of the next, such as OpenCV's <c>Mat.Step()</c> or
	/// SkiaSharp's <c>RowBytes</c>. 0, the default, means rows are tightly packed.
	/// </param>
	/// <remarks>
	/// Behaves like <see cref="UpdateTexture(ImGuiAppTextureInfo, ReadOnlySpan{byte}, int, int)"/>, including
	/// being safe to call from any thread, after converting the pixels to RGBA8 on the calling thread. The
	/// conversion goes into a pooled buffer that is handed to the window thread as is, so a converted
	/// update costs one pass over the pixels and no further copy on any thread.
	/// </remarks>
	/// <exception cref="ArgumentNullException"><paramref name="textureInfo"/> is null.</exception>
	/// <exception cref="ArgumentOutOfRangeException">
	/// A dimension is not positive, <paramref name="layout"/> is unknown, or <paramref name="rowStride"/>
	/// is negative or shorter than a row of pixels.
	/// </exception>
	/// <exception cref="ArgumentException"><paramref name="pixels"/> is too short for the geometry.</exception>
	public static void UpdateTexture(ImGuiAppTextureInfo textureInfo, ReadOnlySpan<byte> pixels, int width, int height, PixelLayout layout, int rowStride = 0)
	{
		Ensure.NotNull(textureInfo);
		int stride = PixelConverter.Validate(pixels, width, height, layout, rowStride);
		int rgbaByteCount = checked(width * height * 4);

		// Tightly packed RGBA8 needs no conversion, and the plain overload already avoids every copy on
		// the window thread.
		if (layout == PixelLayout.Rgba8 && stride == width * 4)
		{
			UpdateTexture(textureInfo, pixels[..rgbaByteCount], width, height);
			return;
		}

		byte[] rgba = _bytePool.Rent(rgbaByteCount);
		try
		{
			PixelConverter.ToRgba8(pixels, width, height, layout, stride, rgba);

			// Invoke waits for its body to finish, so the rented buffer outlives every use of it and can
			// cross to the window thread without a copy.
			UpdateTextureFromBuffer(textureInfo, rgba, width, height, tryInPlace: true);
		}
		finally
		{
			_bytePool.Return(rgba);
		}
	}

	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui texture interop; pointer is scoped to the call and not retained.")]
	private static ImGuiAppTextureInfo CreateTextureFromBuffer(byte[] rgba, int width, int height)
	{
		nint textureId = UploadTextureRGBA(rgba, width, height);
		ImTextureRef textureRef;
		unsafe
		{
			textureRef = new ImTextureRef(default, textureId);
		}

		return new ImGuiAppTextureInfo()
		{
			Width = width,
			Height = height,
			TextureId = textureId,
			TextureRef = textureRef,
		};
	}

	/// <summary>
	/// Updates a texture on the window thread from an array holding at least
	/// <paramref name="width"/> * <paramref name="height"/> * 4 bytes of RGBA8, which may be a pooled
	/// buffer larger than that. Waits for the update to finish.
	/// </summary>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui texture interop; pointer is scoped to the call and not retained.")]
	private static void UpdateTextureFromBuffer(ImGuiAppTextureInfo textureInfo, byte[] rgba, int width, int height, bool tryInPlace)
	{
		int rgbaByteCount = width * height * 4;

		// The in-place attempt, capture, delete, recreate and republish all happen inside one Invoke,
		// for the same reason GetOrLoadTexture publishes inside its own: between the delete and the
		// republish the path is absent from the cache, so a concurrent GetOrLoadTexture for it would
		// miss, decode the file again and upload a second GPU texture. Invoke bodies never overlap, so
		// nothing can observe the gap. Nested Invokes below run inline on the invoker thread.
		Invoker.Invoke(() =>
		{
			bool sameSize = textureInfo.Width == width && textureInfo.Height == height;
			if (tryInPlace && sameSize && renderer is not null && renderer.UpdateTexture(textureInfo.TextureId, rgba.AsSpan(0, rgbaByteCount), width, height))
			{
				return;
			}

			// DeleteTexture removes every cache entry whose handle matches the one being deleted,
			// which for a path-tracked texture is the entry GetOrLoadTexture published. The recreate
			// below gives textureInfo a live handle again but restores no entry, so without this
			// republish the texture stays on the GPU while TryGetTexture reports it missing, the next
			// GetOrLoadTexture uploads a duplicate, and CleanupAllTextures - which walks
			// Textures.Keys - can no longer reach either handle to free it.
			//
			// Reference equality is the test rather than a handle comparison: only the entry this
			// instance is actually published under should come back, never one that a different
			// ImGuiAppTextureInfo happens to share a handle with.
			List<AbsoluteFilePath> publishedKeys = [.. Textures.Where(entry => ReferenceEquals(entry.Value, textureInfo)).Select(entry => entry.Key)];

			DeleteTexture(textureInfo.TextureId);
			textureInfo.TextureId = UploadTextureRGBA(rgba, width, height);
			unsafe
			{
				textureInfo.TextureRef = new ImTextureRef(default, textureInfo.TextureId);
			}

			textureInfo.Width = width;
			textureInfo.Height = height;
			RestoreTextureFilter(textureInfo);

			foreach (AbsoluteFilePath key in publishedKeys)
			{
				Textures[key] = textureInfo;
			}
		});
	}

	/// <summary>
	/// Sets how a texture looks when it is drawn at a size other than its own, for instance to keep
	/// the pixels of a sprite sharp where it is enlarged.
	/// </summary>
	/// <param name="textureInfo">
	/// The texture, from any <c>CreateTexture</c> overload or from <see cref="GetOrLoadTexture(AbsoluteFilePath)"/>.
	/// A loaded texture is shared by everything that loads the same path, and so is its filter.
	/// </param>
	/// <param name="filter">The filter. Textures start at <see cref="TextureFilter.Smooth"/>.</param>
	/// <remarks>
	/// The filter lasts as long as <paramref name="textureInfo"/> does, across <c>UpdateTexture</c> and the
	/// reload of cached textures after a renderer restart. A renderer that can't change its sampling keeps
	/// smoothing. Safe to call from any thread, like the uploads.
	/// </remarks>
	/// <exception cref="ArgumentNullException"><paramref name="textureInfo"/> is null.</exception>
	/// <exception cref="InvalidOperationException">The renderer backend is not initialized.</exception>
	public static void SetTextureFilter(ImGuiAppTextureInfo textureInfo, TextureFilter filter)
	{
		Ensure.NotNull(textureInfo);
		Invoker.Invoke(() =>
		{
			if (renderer is null)
			{
				throw new InvalidOperationException("Renderer backend is not initialized.");
			}

			textureInfo.Filter = filter;
			_ = renderer.SetTextureFilter(textureInfo.TextureId, filter);
		});
	}

	/// <summary>
	/// Gives a texture that was just remade the filter it had before. A new texture is smooth already,
	/// so nothing reaches the backend for the ones nobody set a filter on.
	/// </summary>
	private static void RestoreTextureFilter(ImGuiAppTextureInfo textureInfo)
	{
		if (textureInfo.Filter != TextureFilter.Smooth)
		{
			SetTextureFilter(textureInfo, textureInfo.Filter);
		}
	}

	private static void ValidatePixelSpan(ReadOnlySpan<byte> rgba, int width, int height)
	{
		int expected = checked(width * height * 4);
		if (rgba.Length != expected)
		{
			throw new ArgumentException($"Expected {expected} bytes for a {width}x{height} RGBA texture but got {rgba.Length}.", nameof(rgba));
		}
	}

	internal static void UpdateDpiScale()
	{
		float newScaleFactor = (float)ForceDpiAware.GetWindowScaleFactor();

		// A surface the platform scales for us states its scale directly, and that is more
		// authoritative than any desktop setting we can probe: a Wayland compositor may apply a
		// fractional scale that no gsettings key mentions. ImGui lays out in framebuffer pixels, so
		// this is the factor that keeps the UI at the right physical size.
		System.Numerics.Vector2 surfaceScale = WindowToFramebufferScale;
		float uniformSurfaceScale = Math.Min(surfaceScale.X, surfaceScale.Y);
		if (uniformSurfaceScale > 1.01f)
		{
			newScaleFactor = uniformSurfaceScale;
		}

		// Only update if the scale factor changed significantly (more than 1% difference)
		if (Math.Abs(ScaleFactor - newScaleFactor) > 0.01f)
		{
			float oldScaleFactor = ScaleFactor;
			ScaleFactor = newScaleFactor;

			// Only reload fonts if scale factor changed significantly (more than 5% difference)
			// This prevents unnecessary font reloading for minor DPI changes
			if (controller?.FontsConfigured == true && Math.Abs(oldScaleFactor - newScaleFactor) > 0.05f)
			{
				InitFonts();
			}
		}
	}

	// Using the new ImGui 1.92.0 dynamic font system with memory guards
	// Fonts can now be rendered at any size dynamically, but we limit memory usage for small GPUs
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui font atlas interop; pointers are scoped to atlas-building calls and not retained.")]
	internal static unsafe void InitFonts()
	{
		DebugLogger.Log("InitFonts: Starting font initialization with memory guards");

		// Only load fonts if they haven't been loaded or if scale factor has changed
		if (controller?.FontsConfigured == true && Math.Abs(lastFontScaleFactor - ScaleFactor) < 0.01f)
		{
			DebugLogger.Log("InitFonts: Skipping font reload - already configured");
			return; // Skip reloading fonts if they're already loaded and scale hasn't changed
		}

		lastFontScaleFactor = ScaleFactor;

		ImGuiIOPtr io = ImGui.GetIO();
		ImFontAtlasPtr fontAtlasPtr = io.Fonts;

		// Initialize font memory configuration
		FontMemoryGuard.CurrentConfig = Config.FontMemoryConfig;

		// Try to detect GPU memory and adjust limits
		if (gl != null)
		{
			FontMemoryGuard.TryDetectAndConfigureGpuMemory(gl);
		}

		// Clear existing font data and indices
		fontAtlasPtr.Clear();
		FontIndices.Clear();

		// Release the font blobs pinned by the previous OnConfigureFonts run. The atlas that
		// referenced them was just discarded, and the hook below re-registers on every rebuild, so
		// without this each DPI change would leave another permanently pinned copy of the caller's
		// font data behind. Deliberately not CleanupCustomFonts(), which also resets the cached
		// glyph ranges -- those survive a rebuild, and rebuilding them would leak the previous
		// builder and range vector on every DPI change.
		FontHelper.CleanupPinnedFontHandles();

		// Note: Atlas texture size configuration not available in current Hexa.NET.ImGui binding
		// The glyph limit calculation below uses RecommendedAtlasSize to determine if fallback is needed
		// Modern ImGui versions automatically expand the atlas texture as needed
		DebugLogger.Log($"InitFonts: Target atlas texture size: {FontMemoryGuard.CurrentConfig.RecommendedAtlasSize}x{FontMemoryGuard.CurrentConfig.RecommendedAtlasSize}");

		// Load fonts from configuration
		IEnumerable<KeyValuePair<string, byte[]>> fontsToLoad = Config.Fonts.Concat(Config.DefaultFonts);
		int fontCount = fontsToLoad.Count();

		// Get emoji font data
		byte[]? emojiBytes = ImGuiAppConfig.EmojiFont;
		bool hasEmojiFont = emojiBytes != null;

		// Each font is registered once and drawn at whatever size a caller pushes, so there is no
		// longer a set of sizes to estimate against or trim. What the estimate still informs is
		// whether the glyphs requested up front -- emoji and the extended Unicode ranges -- are
		// worth asking for on this machine.
		FontMemoryGuard.FontMemoryEstimate memoryEstimate = FontMemoryGuard.EstimateMemoryUsage(
			fontCount,
			[FontAppearance.DefaultFontPointSize],
			hasEmojiFont,
			Config.EnableUnicodeSupport,
			ScaleFactor);

		// Determine fallback strategy
		FontMemoryGuard.FallbackStrategy fallbackStrategy = FontMemoryGuard.CurrentConfig.EnableFallbackStrategies
			? FontMemoryGuard.DetermineFallbackStrategy(memoryEstimate)
			: FontMemoryGuard.FallbackStrategy.None;

		// Log memory usage information
		FontMemoryGuard.LogMemoryUsage(memoryEstimate, fallbackStrategy);

		// Apply fallback constraints
		bool shouldLoadEmojis = ShouldLoadEmojis(fallbackStrategy, hasEmojiFont);
		bool shouldUseReducedUnicode = ShouldUseReducedUnicode(fallbackStrategy);

		// Track fonts that need disposal after rebuilding the atlas
		List<GCHandle> fontPinnedData = [];

		// Pre-allocate emoji font memory if needed
		nint emojiHandle = IntPtr.Zero;
		int emojiLength = 0;
		if (shouldLoadEmojis && emojiBytes != null)
		{
			emojiHandle = Marshal.AllocHGlobal(emojiBytes.Length);
			currentFontMemoryHandles.Add(emojiHandle);
			Marshal.Copy(emojiBytes, 0, emojiHandle, emojiBytes.Length);
			emojiLength = emojiBytes.Length;
		}

		// Load fonts with memory constraints applied
		int defaultFontIndex = LoadConfiguredFonts(fontsToLoad, fontAtlasPtr, shouldUseReducedUnicode, shouldLoadEmojis, emojiHandle, emojiLength);

		// Set the font indices for the default font
		if (defaultFontIndex != -1)
		{
			FontIndices["default"] = defaultFontIndex; // Store with "default" key for FontAppearance.DefaultFontName
			FontIndices["Default"] = defaultFontIndex; // Store with "Default" key for FindBestFontForAppearance fallback
			FontIndices[$"Default_{FontAppearance.DefaultFontPointSize}"] = defaultFontIndex; // Store with "Default_12" key for compatibility
		}

		// Add ImGui default font as fallback if no custom fonts were loaded
		if (defaultFontIndex == -1)
		{
			defaultFontIndex = fontAtlasPtr.Fonts.Size;
			fontAtlasPtr.AddFontDefault();
			FontIndices[$"Default_{FontAppearance.DefaultFontPointSize}"] = defaultFontIndex;
			FontIndices["default"] = defaultFontIndex;
			FontIndices["Default"] = defaultFontIndex;
		}

		// Let the consumer register additional fonts with custom glyph ranges (for example Material
		// Icons via FontHelper.AddCustomFont) before the atlas is built. This must run on every path
		// that reaches here -- i.e. every actual rebuild -- but never on the early-return skip path
		// above, since a font merged after the renderer has already been handed the atlas would
		// never reach it.
		Config.OnConfigureFonts?.Invoke();

		// The atlas is deliberately not built here. Under ImGuiBackendFlags.RendererHasTextures the
		// renderer builds and grows it as frames demand glyphs, which is what allows a font
		// registered once to be drawn at any size.

		// Log final atlas information
		LogFontAtlasInfo(fontAtlasPtr, fallbackStrategy);

		// Set the default font for ImGui rendering
		if (defaultFontIndex != -1 && defaultFontIndex < fontAtlasPtr.Fonts.Size)
		{
			io.FontDefault = fontAtlasPtr.Fonts[defaultFontIndex];
		}

		// Store the pinned font data for later cleanup
		StorePinnedFontData(fontPinnedData);
		DebugLogger.Log("InitFonts: Font initialization completed with memory guards applied");
	}

	/// <summary>
	/// Registers each configured font once, merging emoji glyphs where enabled.
	/// </summary>
	/// <remarks>
	/// One registration per font is all that is needed: ImGui rasterizes a font at whatever size is
	/// pushed and grows the atlas to fit, so the size a font is registered at sets where
	/// rasterization starts rather than what it is limited to.
	/// </remarks>
	/// <param name="fontsToLoad">The fonts to load (custom fonts followed by default fonts).</param>
	/// <param name="fontAtlasPtr">The font atlas being built.</param>
	/// <param name="shouldUseReducedUnicode">Whether to constrain glyph ranges to reduce memory.</param>
	/// <param name="shouldLoadEmojis">Whether emoji glyphs should be merged in.</param>
	/// <param name="emojiHandle">The pre-allocated emoji font memory, or <see cref="IntPtr.Zero"/>.</param>
	/// <param name="emojiLength">The length of the emoji font memory.</param>
	/// <returns>The index of the default font, or -1 if none was designated.</returns>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui font atlas interop; pointers are scoped to atlas-building calls and not retained.")]
	internal static unsafe int LoadConfiguredFonts(IEnumerable<KeyValuePair<string, byte[]>> fontsToLoad, ImFontAtlasPtr fontAtlasPtr, bool shouldUseReducedUnicode, bool shouldLoadEmojis, nint emojiHandle, int emojiLength)
	{
		int defaultFontIndex = -1;

		foreach ((string name, byte[] fontBytes) in fontsToLoad)
		{
			nint fontHandle = CopyFontToUnmanagedMemory(fontBytes);
			uint* glyphRanges = GetConstrainedGlyphRanges(fontAtlasPtr, shouldUseReducedUnicode);

			// The interface face replaces the bundled font as the default, with the bundled font merged
			// beneath it for icons and whatever the face has no glyph for.
			byte[]? interfaceFont = Config.DefaultFonts.ContainsKey(name) && !Config.InterfaceFont.IsEmpty ? Config.InterfaceFont.ToArray() : null;
			if (interfaceFont is not null)
			{
				nint interfaceHandle = CopyFontToUnmanagedMemory(interfaceFont);
				LoadFontFromMemory(name, interfaceHandle, interfaceFont.Length, fontAtlasPtr, FontAppearance.DefaultFontPointSize, glyphRanges);
				MergeFontFromMemory(fontHandle, fontBytes.Length, fontAtlasPtr, FontAppearance.DefaultFontPointSize, glyphRanges);
			}
			else
			{
				LoadFontFromMemory(name, fontHandle, fontBytes.Length, fontAtlasPtr, FontAppearance.DefaultFontPointSize, glyphRanges);
			}

			// Merge emoji immediately after the font they attach to, which is what MergeMode requires.
			if (shouldLoadEmojis && emojiHandle != IntPtr.Zero)
			{
				LoadEmojiFontFromMemory(emojiHandle, emojiLength, fontAtlasPtr, FontAppearance.DefaultFontPointSize);
			}

			// The bundled font stays reachable on its own, for code and fixed-width columns. Two
			// sources may share one block of font memory, since the atlas owns neither.
			if (interfaceFont is not null)
			{
				LoadFontFromMemory(FontAppearance.MonospaceFontName, fontHandle, fontBytes.Length, fontAtlasPtr, FontAppearance.DefaultFontPointSize, glyphRanges);
				if (shouldLoadEmojis && emojiHandle != IntPtr.Zero)
				{
					LoadEmojiFontFromMemory(emojiHandle, emojiLength, fontAtlasPtr, FontAppearance.DefaultFontPointSize);
				}
			}

			// Prefer a font from DefaultFonts as the default; otherwise the first registered wins.
			if (Config.DefaultFonts.ContainsKey(name) || defaultFontIndex == -1)
			{
				defaultFontIndex = FontIndices[name];
			}
		}

		return defaultFontIndex;
	}

	/// <summary>
	/// Determines whether emoji fonts should be loaded based on fallback strategy.
	/// </summary>
	/// <param name="fallbackStrategy">The determined fallback strategy.</param>
	/// <param name="hasEmojiFont">Whether emoji font data is available.</param>
	/// <returns>True if emoji fonts should be loaded.</returns>
	internal static bool ShouldLoadEmojis(FontMemoryGuard.FallbackStrategy fallbackStrategy, bool hasEmojiFont)
	{
		if (!hasEmojiFont)
		{
			return false;
		}

		return fallbackStrategy switch
		{
			FontMemoryGuard.FallbackStrategy.DisableEmojis => false,
			FontMemoryGuard.FallbackStrategy.ReduceUnicodeRanges => false,
			FontMemoryGuard.FallbackStrategy.MinimalFonts => false,
			_ => true
		};
	}

	/// <summary>
	/// Determines whether reduced Unicode ranges should be used based on fallback strategy.
	/// </summary>
	/// <param name="fallbackStrategy">The determined fallback strategy.</param>
	/// <returns>True if reduced Unicode ranges should be used.</returns>
	internal static bool ShouldUseReducedUnicode(FontMemoryGuard.FallbackStrategy fallbackStrategy)
	{
		return fallbackStrategy switch
		{
			FontMemoryGuard.FallbackStrategy.ReduceUnicodeRanges => true,
			FontMemoryGuard.FallbackStrategy.MinimalFonts => true,
			_ => false
		};
	}

	/// <summary>
	/// Gets the appropriate glyph ranges based on memory constraints.
	/// </summary>
	/// <param name="fontAtlasPtr">The font atlas for building ranges.</param>
	/// <param name="useReducedUnicode">Whether to use reduced Unicode ranges.</param>
	/// <returns>Pointer to the appropriate glyph ranges.</returns>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui glyph range interop; pointer is returned from ImGui-owned memory and not retained independently.")]
	internal static unsafe uint* GetConstrainedGlyphRanges(ImFontAtlasPtr fontAtlasPtr, bool useReducedUnicode)
	{
		if (useReducedUnicode)
		{
			return FontMemoryGuard.GetReducedUnicodeRanges(fontAtlasPtr);
		}
		else if (Config.EnableUnicodeSupport)
		{
			return FontHelper.GetExtendedUnicodeRanges(fontAtlasPtr);
		}
		else
		{
			return fontAtlasPtr.GetGlyphRangesDefault();
		}
	}

	/// <summary>
	/// Logs information about the final font atlas after building.
	/// </summary>
	/// <param name="fontAtlasPtr">The built font atlas.</param>
	/// <param name="fallbackStrategy">The applied fallback strategy.</param>
	internal static void LogFontAtlasInfo(ImFontAtlasPtr fontAtlasPtr, FontMemoryGuard.FallbackStrategy fallbackStrategy)
	{
		// The atlas has no size yet and will not have a final one: the renderer builds it on the
		// first frame that draws text and repacks it whenever a new size or glyph shows up. What is
		// knowable here is what was registered and what the memory estimate decided.
		DebugLogger.Log($"FontMemoryGuard: Applied fallback strategy: {fallbackStrategy}");
		DebugLogger.Log($"FontMemoryGuard: Registered {fontAtlasPtr.Fonts.Size} fonts, each drawable at any size");
	}

	/// <summary>
	/// Loads a font from pre-allocated memory into the font atlas with custom glyph ranges.
	/// This method reuses already allocated memory to avoid duplicate allocations for multiple font sizes.
	/// </summary>
	/// <param name="name">The name of the font.</param>
	/// <param name="fontHandle">The handle to pre-allocated font data.</param>
	/// <param name="fontLength">The length of the font data in bytes.</param>
	/// <param name="fontAtlasPtr">The ImGui font atlas.</param>
	/// <param name="pointSize">The point size for the font.</param>
	/// <param name="glyphRanges">Custom glyph ranges, or null for default ranges.</param>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui/OpenGL font loading from pre-allocated memory; pointers are scoped to the atlas call and not retained.")]
	internal static unsafe void LoadFontFromMemory(string name, nint fontHandle, int fontLength, ImFontAtlasPtr fontAtlasPtr, int pointSize, uint* glyphRanges = null)
	{
		// Calculate optimal pixel size for the font
		float fontSize = CalculateOptimalPixelSize(pointSize);

		// Create font configuration
		ImFontConfigPtr fontConfig = ImGui.ImFontConfig();
		fontConfig.FontDataOwnedByAtlas = false; // We manage the memory ourselves
		fontConfig.PixelSnapH = true;

		// Use custom glyph ranges if provided, otherwise use extended Unicode ranges if enabled
		uint* ranges;
		if (glyphRanges != null)
		{
			ranges = glyphRanges;
		}
		else if (Config.EnableUnicodeSupport)
		{
			ranges = FontHelper.GetExtendedUnicodeRanges(fontAtlasPtr);
		}
		else
		{
			ranges = fontAtlasPtr.GetGlyphRangesDefault();
		}

		// Add font to atlas using pre-allocated memory
		int fontIndex = fontAtlasPtr.Fonts.Size;
		fontAtlasPtr.AddFontFromMemoryTTF((void*)fontHandle, fontLength, fontSize, fontConfig, ranges);

		// Store the font index for later retrieval
		FontIndices[name] = fontIndex;
	}

	/// <summary>
	/// Copies font data into unmanaged memory released with the rest of the atlas's font memory.
	/// </summary>
	/// <param name="fontBytes">The font file.</param>
	/// <returns>The handle to the copy.</returns>
	private static nint CopyFontToUnmanagedMemory(byte[] fontBytes)
	{
		nint handle = Marshal.AllocHGlobal(fontBytes.Length);
		currentFontMemoryHandles.Add(handle);
		Marshal.Copy(fontBytes, 0, handle, fontBytes.Length);
		return handle;
	}

	/// <summary>
	/// Merges a font from pre-allocated memory into the previously added font, as a fallback for
	/// every character that font has no glyph for.
	/// </summary>
	/// <param name="fontHandle">The handle to pre-allocated font data.</param>
	/// <param name="fontLength">The length of the font data in bytes.</param>
	/// <param name="fontAtlasPtr">The ImGui font atlas.</param>
	/// <param name="pointSize">The point size for the font.</param>
	/// <param name="glyphRanges">The glyph ranges the merged font may answer for.</param>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui font loading from pre-allocated memory; pointers are scoped to the atlas call and not retained.")]
	internal static unsafe void MergeFontFromMemory(nint fontHandle, int fontLength, ImFontAtlasPtr fontAtlasPtr, int pointSize, uint* glyphRanges)
	{
		ImFontConfigPtr fontConfig = ImGui.ImFontConfig();
		fontConfig.FontDataOwnedByAtlas = false; // We manage the memory ourselves
		fontConfig.PixelSnapH = true;
		fontConfig.MergeMode = true;
		fontAtlasPtr.AddFontFromMemoryTTF((void*)fontHandle, fontLength, CalculateOptimalPixelSize(pointSize), fontConfig, glyphRanges);
	}

	/// <summary>
	/// Loads emoji font from pre-allocated memory and merges it with the previously loaded font for emoji support.
	/// This method reuses already allocated emoji font memory to avoid duplicate allocations for multiple font sizes.
	/// </summary>
	/// <param name="emojiHandle">The handle to pre-allocated emoji font data.</param>
	/// <param name="emojiLength">The length of the emoji font data in bytes.</param>
	/// <param name="fontAtlasPtr">The ImGui font atlas.</param>
	/// <param name="size">The font size to load emoji font for.</param>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui emoji font loading from pre-allocated memory; pointers are scoped to the atlas call and not retained.")]
	internal static unsafe void LoadEmojiFontFromMemory(nint emojiHandle, int emojiLength, ImFontAtlasPtr fontAtlasPtr, int size)
	{
		// Get emoji-specific ranges (separate from main font to avoid conflicts)
		uint* emojiRanges = FontHelper.GetEmojiRanges();

		// Calculate optimal pixel size for the emoji font
		float fontSize = CalculateOptimalPixelSize(size);

		// Create font configuration for merging
		ImFontConfigPtr emojiConfig = ImGui.ImFontConfig();
		emojiConfig.FontDataOwnedByAtlas = false; // We manage the memory ourselves
		emojiConfig.PixelSnapH = true;
		emojiConfig.MergeMode = true; // This is the key - merge with previous font
		emojiConfig.GlyphMinAdvanceX = fontSize; // Ensure emoji have consistent width

		// Merge emoji font with the previously added font using pre-allocated memory
		fontAtlasPtr.AddFontFromMemoryTTF((void*)emojiHandle, emojiLength, fontSize, emojiConfig, emojiRanges);
	}

	/// <summary>
	/// Calculates the optimal pixel size for a given point size based on current scale factor and global accessibility scale.
	/// </summary>
	/// <param name="pointSize">The desired point size.</param>
	/// <returns>The optimal pixel size for crisp rendering.</returns>
	internal static float CalculateOptimalPixelSize(int pointSize) =>
		// Round to exact pixels for crisp rendering, avoiding fractional sizes that cause blurry text
		// Include both DPI scale factor and global accessibility scale
		Math.Max(1.0f, MathF.Round(pointSize * ScaleFactor * GlobalScale));

	internal static void StorePinnedFontData(List<GCHandle> newPinnedData)
	{
		// Free old font data handles before storing new ones to prevent memory leak
		foreach (GCHandle handle in currentPinnedFontData)
		{
			try
			{
				if (handle.IsAllocated)
				{
					handle.Free();
				}
			}
			catch (InvalidOperationException)
			{
				// Handle was already freed, ignore
			}
		}

		// Clear the old list and store the new handles
		currentPinnedFontData.Clear();
		currentPinnedFontData.AddRange(newPinnedData);

		// Note: currentFontMemoryHandles is managed separately in LoadFont method
		// and will be cleaned up by CleanupPinnedFontData when needed
	}

	/// <inheritdoc/>
	public static void CleanupAllTextures()
	{
		if (gl == null)
		{
			return;
		}

		// Make a copy of the keys to avoid collection modification issues
		List<AbsoluteFilePath> texturesToRemove = [.. Textures.Keys];

		foreach (AbsoluteFilePath? texturePath in texturesToRemove)
		{
			if (Textures.TryGetValue(texturePath, out ImGuiAppTextureInfo? info))
			{
				DeleteTexture(info.TextureId);
			}
		}

		Textures.Clear();
	}

	/// <summary>
	/// Converts a value in ems to pixels based on the current ImGui font size.
	/// </summary>
	/// <param name="ems">The value in ems to convert to pixels.</param>
	/// <returns>The equivalent value in pixels.</returns>
	public static int EmsToPx(float ems)
	{
		// if imgui is not initialized, use default font size
		return controller is null
			? (int)(ems * FontAppearance.DefaultFontPointSize)
			: Invoker.Invoke(() => (int)(ems * ImGui.GetFontSize()));
	}

	/// <summary>
	/// Converts a value in points to pixels based on the current scale factor.
	/// </summary>
	/// <param name="pts">The value in points to convert to pixels.</param>
	/// <returns>The equivalent value in pixels.</returns>
	public static int PtsToPx(int pts) => (int)(pts * ScaleFactor);

	/// <summary>
	/// Resets all static state for testing purposes.
	/// </summary>
	internal static void Reset()
	{
		window = null;
		gl = null;
		controller = null;
		renderer = null;
		inputContext = null;
		glProvider = null;
		userHidden = false;
		startHiddenPending = false;
		windowIcons = null;
		windowIconReapplyPending = false;
		hideOnCloseProc = null;
		originalWindowProc = 0;
		LastNormalWindowState = new();
		preOverlayWindowState = null;
		loggedCompositorOwnedGeometry = false;
		FontIndices.Clear();
		lastFontScaleFactor = 0;
		currentPinnedFontData.Clear();
		currentFontMemoryHandles.Clear();
		Invoker = null!;
		IsFocused = true;
		IsIdle = false;
		lastInputTime = DateTime.UtcNow;
		targetFrameTimeMs = 1000.0 / 30.0;
		showImGuiMetrics = false;
		showImGuiDemo = false;
		showPerformanceMonitor = false;
		performanceFrameTimes.Clear();
		performanceFrameTimeSum = 0;
		performanceFpsHistory.Clear();
		performanceLastFpsUpdateTime = 0;
		performanceFrameCount = 0;
		ScaleFactor = 1;
		GlobalScale = 1.0f;
		Textures.Clear();
		currentGLContext = null;
		hdrPresentation = null;
		HdrDisplay = HdrDisplayInfo.Sdr;
		overlayChrome.ResetState();
		Config = new();
	}

	/// <summary>
	/// Checks whether the OpenGL context has been replaced since the tracked textures were uploaded,
	/// and reloads them if it has.
	/// </summary>
	/// <remarks>
	/// This compares the <see cref="GL"/> the textures were uploaded against, not the ImGui context.
	/// <see cref="ImGui.GetCurrentContext"/> returns the ImGui context pointer, which is created once
	/// in <c>ImGuiContextHost</c> and never replaced, so comparing it could never report a change
	/// and the reload below was unreachable.
	/// <para>
	/// This detects a GL the application itself replaced. A driver-side reset that invalidates the
	/// context underneath an unchanged <see cref="GL"/> instance is not observable this way and would
	/// need a <c>GL_KHR_robustness</c> reset query.
	/// </para>
	/// </remarks>
	internal static void CheckAndHandleContextChange()
	{
		if (gl == null || ReferenceEquals(gl, currentGLContext))
		{
			return;
		}

		// The first observation has nothing to reload against: the tracked textures were uploaded
		// against this GL, so record it and leave them alone. Reloading here would re-upload every
		// texture and orphan the handles it replaced, since the reload does not delete them.
		bool contextWasReplaced = currentGLContext is not null;
		currentGLContext = gl;

		if (contextWasReplaced)
		{
			DebugLogger.Log("CheckAndHandleContextChange: GL context replaced, reloading textures");
			ReloadAllTextures();
		}
	}

	/// <summary>
	/// Reloads all previously loaded textures in the new context
	/// </summary>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui texture interop on context change; pointer is scoped to the call and not retained.")]
	internal static void ReloadAllTextures()
	{
		if (gl == null)
		{
			return;
		}

		// Make a copy to avoid modification issues during iteration
		List<KeyValuePair<AbsoluteFilePath, ImGuiAppTextureInfo>> texturesToReload = [.. Textures];

		foreach (KeyValuePair<AbsoluteFilePath, ImGuiAppTextureInfo> texture in texturesToReload)
		{
			try
			{
				AbsoluteFilePath path = texture.Key;
				ImGuiAppTextureInfo oldInfo = texture.Value;

				// Only reload from file if the path exists
				if (File.Exists(path))
				{
					ImagePixels image = ImageDecoder.Load(path);
					// Upload new texture
					UseImageBytes(image, bytes =>
					{
						oldInfo.TextureId = UploadTextureRGBA(bytes, image.Width, image.Height);
						unsafe
						{
							oldInfo.TextureRef = new ImTextureRef(default, oldInfo.TextureId);
						}
					});
					RestoreTextureFilter(oldInfo);

					// No need to delete old texture as the context is already gone
				}
			}
			catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException or InvalidImageDataException)
			{
				// Intentionally swallowed: if a texture file is missing, unreadable or no longer
				// decodable during a context change, we skip it and continue reloading the remaining
				// textures. The old context handle is already gone so there is nothing further to
				// clean up.
				DebugLogger.Log($"ReloadAllTextures: Skipping texture due to error - {ex.Message}");
			}
		}
	}

	/// <summary>
	/// Updates performance monitoring metrics.
	/// </summary>
	/// <param name="dt">The delta time since the last frame.</param>
	internal static void UpdatePerformanceMonitoring(float dt)
	{
		performanceFrameTimes.Enqueue(dt);
		performanceFrameTimeSum += dt;

		while (performanceFrameTimes.Count > 60) // Keep last 60 frames
		{
			performanceFrameTimeSum -= performanceFrameTimes.Dequeue();
		}

		// Track FPS over time (update every 0.5 seconds for smoother graph)
		performanceFrameCount++;
		performanceLastFpsUpdateTime += dt;

		if (performanceLastFpsUpdateTime >= 0.5f)
		{
			float currentFps = performanceFrameCount / performanceLastFpsUpdateTime;
			performanceFpsHistory.Enqueue(currentFps);

			while (performanceFpsHistory.Count > 120) // Keep last 2 minutes of data (120 * 0.5s = 60s)
			{
				performanceFpsHistory.Dequeue();
			}

			performanceFrameCount = 0;
			performanceLastFpsUpdateTime = 0;
		}
	}

	/// <summary>
	/// Renders the performance monitor window.
	/// </summary>
	internal static void RenderPerformanceMonitor()
	{
		if (!showPerformanceMonitor)
		{
			return;
		}

		if (ImGui.Begin("Performance Monitor", ref showPerformanceMonitor))
		{
			ImGui.TextWrapped("This window shows the current performance state and throttling behavior.");
			ImGui.Separator();

			ImGui.Text($"Window Focused: {IsFocused}");
			ImGui.Text($"Application Idle: {IsIdle}");
			ImGui.Text($"Window Visible: {IsVisible}");

			ImGui.Separator();
			ImGui.TextWrapped("Throttling uses sleep-based timing to control frame rate and save resources. It evaluates all conditions and uses the lowest frame rate. VSync is disabled to allow proper frame rate control below monitor refresh rate.");
			ImGui.Text("Rates: Focused=30 FPS, Unfocused=5 FPS, Idle=10 FPS, Not Visible=2 FPS (0.5s per frame)");
			ImGui.TextWrapped("The system automatically selects the lowest applicable rate using Thread.Sleep for precise timing control. Try combining conditions (e.g., unfocused + idle, or minimized) to see the effect.");

			// Real-time FPS graph
			ImGui.Separator();
			ImGui.Text("Real-Time Frame Rate Graph:");

			if (performanceFpsHistory.Count > 1)
			{
				float[] fpsArray = [.. performanceFpsHistory];
				float currentFps = fpsArray[^1];
				float avgFps = performanceFrameTimes.Count > 0 ? performanceFrameTimes.Count / performanceFrameTimeSum : 0;

				ImGui.Text($"Current FPS: {currentFps:F1} | Average FPS: {avgFps:F1}");

				// Show PID controller diagnostics
				ImGui.Separator();
				ImGui.Text("PID Frame Limiter Diagnostics:");
				double currentTargetFps = 1000.0 / targetFrameTimeMs;
				ImGui.Text($"Target: {currentTargetFps:F1} FPS ({targetFrameTimeMs:F1}ms)");
				ImGui.Text(frameLimiter.GetDiagnosticInfo());
				(double currentKp, double currentKi, double currentKd) = frameLimiter.GetCurrentParameters();
				ImGui.Text($"PID Gains: Kp={currentKp:F3}, Ki={currentKi:F3}, Kd={currentKd:F3}");
				ImGui.TextWrapped("The PID controller uses high-precision timing (Thread.Sleep + Stopwatch spin-wait) for accurate frame rate control, replacing simple Thread.Sleep limitations for better precision at higher frame rates. VSync is disabled to prevent interference with frame limiting.");

				// PID Auto-Tuning Section
				ImGui.Separator();
				ImGui.Text("PID Auto-Tuning:");

				(bool isTuningActive, int currentStep, int totalSteps, double progressPercent, PidFrameLimiter.TuningResult? bestResult, string phase) = frameLimiter.GetTuningStatusDetailed();

				RenderPidAutoTuningSection(isTuningActive, currentStep, totalSteps, progressPercent, bestResult, phase);

				// Show current throttling state
				string currentState = GetCurrentThrottlingStateDescription(isTuningActive);

				ImGui.Text($"Current State: {currentState}");

				// Create the plot
				ImGui.PlotLines("##FPS", ref fpsArray[0], fpsArray.Length, 0,
					$"FPS Over Time (Last {performanceFpsHistory.Count * 0.5f:F0}s)", 0.0f, 35.0f,
					new System.Numerics.Vector2(400, 100));

				ImGui.TextWrapped("Graph shows FPS over the last 60 seconds. Watch it change as you focus/unfocus the window or minimize it!");
				ImGui.Separator();
				ImGui.TextColored(new System.Numerics.Vector4(0.7f, 0.9f, 0.7f, 1.0f), "💡 Testing Tips:");
				ImGui.BulletText("Click on another window to see unfocused throttling (5 FPS)");
				ImGui.BulletText("Stop moving the mouse for 5+ seconds to see idle throttling (10 FPS)");
				ImGui.BulletText("Minimize this window to see not visible throttling (2 FPS)");
				ImGui.BulletText("The lowest applicable rate always wins!");
			}
			else
			{
				ImGui.Text("Collecting data for graph...");
			}
		}

		ImGui.End();
	}

	/// <summary>
	/// Renders the PID auto-tuning controls and status for the performance monitor.
	/// </summary>
	/// <param name="isTuningActive">Whether auto-tuning is currently running.</param>
	/// <param name="currentStep">The current tuning step.</param>
	/// <param name="totalSteps">The total number of tuning steps.</param>
	/// <param name="progressPercent">The tuning progress as a percentage.</param>
	/// <param name="bestResult">The best tuning result found so far, if any.</param>
	/// <param name="phase">The current tuning phase description.</param>
	private static void RenderPidAutoTuningSection(bool isTuningActive, int currentStep, int totalSteps, double progressPercent, PidFrameLimiter.TuningResult? bestResult, string phase)
	{
		if (isTuningActive)
		{
			ImGui.Text($"Phase: {phase}");
			ImGui.Text($"Progress: Step {currentStep}/{totalSteps} ({progressPercent:F1}%)");
			ImGui.ProgressBar((float)(progressPercent / 100.0), new System.Numerics.Vector2(300, 0));
			ImGui.TextColored(new System.Numerics.Vector4(1.0f, 0.8f, 0.4f, 1.0f), "⚠️ Throttling disabled during tuning for consistent results");
			ImGui.TextWrapped("Comprehensive tuning: Coarse (8s/test) → Fine (12s/test) → Precision (15s/test)");

			if (ImGui.Button("Stop Auto-Tuning"))
			{
				frameLimiter.StopAutoTuning();
			}
		}
		else
		{
			ImGui.TextWrapped("Comprehensive auto-tuning tests different PID parameter combinations across multiple phases to find optimal settings for maximum accuracy. Throttling is automatically disabled during tuning for consistent results.");
			ImGui.TextWrapped("• Phase 1: Coarse tuning (8s per test, 24 parameters)");
			ImGui.TextWrapped("• Phase 2: Fine tuning (12s per test, 25 parameters around best result)");
			ImGui.TextWrapped("• Phase 3: Precision tuning (15s per test, 9 parameters for final optimization)");
			ImGui.TextColored(new System.Numerics.Vector4(1.0f, 0.6f, 0.6f, 1.0f), "⏱️ Total time: ~12-15 minutes for maximum accuracy");

			if (ImGui.Button("Start Comprehensive Auto-Tuning"))
			{
				frameLimiter.StartAutoTuning();
			}

			if (bestResult.HasValue)
			{
				ImGui.Text("Best tuned parameters:");
				ImGui.Text($"  Kp: {bestResult.Value.Kp:F3}, Ki: {bestResult.Value.Ki:F3}, Kd: {bestResult.Value.Kd:F3}");
				ImGui.Text($"  Score: {bestResult.Value.Score:F3} (Avg Error: {bestResult.Value.AverageError:F2}ms)");
			}
		}
	}

	/// <summary>
	/// Determines the human-readable description of the current frame-rate throttling state.
	/// </summary>
	/// <param name="isTuningActive">Whether auto-tuning is currently running.</param>
	/// <returns>A description of the current throttling state.</returns>
	private static string GetCurrentThrottlingStateDescription(bool isTuningActive)
	{
		if (isTuningActive)
		{
			return "Throttling Disabled (PID Tuning Active)";
		}

		if (!IsVisible)
		{
			return "Not Visible (2 FPS target)";
		}

		if (!IsFocused && IsIdle)
		{
			return "Unfocused + Idle (5 FPS target)";
		}

		if (!IsFocused)
		{
			return "Unfocused (5 FPS target)";
		}

		if (IsIdle)
		{
			return "Idle (10 FPS target)";
		}

		return "Focused (30 FPS target)";
	}
}
