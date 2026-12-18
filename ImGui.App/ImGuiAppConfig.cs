// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App;

using System.Resources;
using ktsu.ScopedAction;
#if !IOS
using ktsu.ImGui.App.Windowing;
#endif

/// <summary>
/// Represents the configuration settings for the ImGui application.
/// </summary>
public class ImGuiAppConfig
{
	/// <summary>
	/// Gets or sets a value indicating whether the application is running in test mode.
	/// When true, the window will be invisible and optimized for testing.
	/// </summary>
	public bool TestMode { get; init; }

#if !IOS
	/// <summary>
	/// Gets or sets the test window to use when TestMode is true.
	/// This must be set when TestMode is true.
	/// </summary>
	/// <remarks>
	/// Backed by the desktop windowing layer (SDL3) and consumed only by the desktop render
	/// loop, so it is excluded from the <c>net10.0-ios</c> build.
	/// </remarks>
	internal IWindow? TestWindow { get; init; }
#endif

	/// <summary>
	/// Gets or sets the title the application window starts with.
	/// </summary>
	/// <remarks>
	/// This is read once, when the window is created. To change the title while the application is
	/// running — to show the open document and whether it has unsaved changes, for instance — call
	/// <see cref="ImGuiApp.SetWindowTitle(string)"/>.
	/// </remarks>
	public string Title { get; init; } = nameof(ImGuiApp);

	/// <summary>
	/// Gets or sets how the application window is hosted.
	/// </summary>
	/// <remarks>
	/// Defaults to <see cref="ImGuiAppWindowHost.Standalone"/>, which preserves the classic behavior of
	/// <see cref="ImGuiApp.Start(ImGuiAppConfig)"/> (a top-level window owning a blocking loop). Set this to
	/// <see cref="ImGuiAppWindowHost.EmbeddedChild"/> together with <see cref="ParentWindowHandle"/> and
	/// start via <see cref="ImGuiApp.StartEmbedded(ImGuiAppConfig)"/> to render as a child of a
	/// host-provided window (for example a VST3 plugin editor).
	/// </remarks>
	public ImGuiAppWindowHost WindowHost { get; init; } = ImGuiAppWindowHost.Standalone;

	/// <summary>
	/// Gets or sets the native handle of the parent window to embed into.
	/// </summary>
	/// <remarks>
	/// Only consulted when <see cref="WindowHost"/> is <see cref="ImGuiAppWindowHost.EmbeddedChild"/>. The
	/// value is a platform-native window handle: an <c>HWND</c> on Windows, an <c>NSView*</c> on macOS, or
	/// an X11 <c>Window</c> on Linux.
	/// </remarks>
	public nint ParentWindowHandle { get; init; }

	/// <summary>
	/// Gets or sets the file path to the application window icon. On macOS this is also used for the application dock icon.
	/// </summary>
	public string IconPath { get; init; } = string.Empty;

	/// <summary>
	/// Gets or sets the initial state of the application window.
	/// </summary>
	public ImGuiAppWindowState InitialWindowState { get; init; } = new();

	/// <summary>
	/// Gets or sets who owns the window's position and size.
	/// </summary>
	/// <remarks>
	/// Defaults to <see cref="WindowGeometryMode.Auto"/>, which detects Wayland sessions and
	/// tiling window managers and hands geometry to them. Override this when the detection is
	/// wrong for your setup — for example to force <see cref="WindowGeometryMode.Application"/>
	/// on an X11 desktop that is misidentified as tiling.
	/// </remarks>
	public WindowGeometryMode WindowGeometry { get; init; } = WindowGeometryMode.Auto;

	/// <summary>
	/// Gets or sets a value indicating whether the window is created hidden.
	/// When true, the window starts invisible and must be shown with <c>ImGuiApp.Show</c>
	/// (typically from a system tray icon). The render loop still runs while hidden.
	/// </summary>
	public bool StartHidden { get; init; }

	/// <summary>
	/// Gets or sets a value indicating whether clicking the window's close button hides the
	/// window instead of stopping the application. This keeps the render loop alive so the
	/// window can be shown again via <c>ImGuiApp.Show</c>. Implemented on Windows;
	/// on other platforms the window closes normally.
	/// </summary>
	public bool HideOnClose { get; init; }

	/// <summary>
	/// Gets or sets a callback consulted when the window is about to close, which can cancel the
	/// close by returning <see langword="false"/>.
	/// </summary>
	/// <remarks>
	/// <para>
	/// This is what an application with unsaved work needs in order to prompt before exiting: return
	/// <see langword="false"/> to keep the application running, then call
	/// <see cref="ImGuiApp.Stop"/> once the user has decided.
	/// </para>
	/// <para>
	/// It runs on the window thread, before any teardown, so it is safe to inspect application state
	/// from it. It fires for every close: the window's close button, <see cref="ImGuiApp.Stop"/>, and
	/// a close initiated by the operating system. Because <see cref="ImGuiApp.Stop"/> also goes
	/// through it, a handler that unconditionally returns <see langword="false"/> makes the
	/// application impossible to exit.
	/// </para>
	/// <para>
	/// A modal prompt cannot be drawn from this callback — it returns before the next frame is
	/// rendered. Set a flag here, return <see langword="false"/>, draw the prompt from
	/// <see cref="OnRender"/>, and call <see cref="ImGuiApp.Stop"/> when the user confirms.
	/// </para>
	/// <para>
	/// When <see cref="HideOnClose"/> is also set, the close button is intercepted before this
	/// callback is reached and the window is hidden instead, so this is not consulted for that path.
	/// </para>
	/// </remarks>
	public Func<bool>? OnClosing { get; init; }

	/// <summary>
	/// Gets or sets a callback invoked when files or folders are dragged from the file manager and
	/// dropped onto the window.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The first argument holds the dropped paths in the order the operating system reported them;
	/// it is never empty. The second is where the pointer was when they were dropped, in the same
	/// screen coordinates ImGui reports <c>io.MousePos</c> in, so it can be compared directly with
	/// an item's rectangle or a window's position.
	/// </para>
	/// <para>
	/// It runs on the window thread between frames, not inside one, so it must not draw. Record what
	/// was dropped and act on it from <see cref="OnRender"/>, where a prompt or a popup can be shown.
	/// </para>
	/// <para>
	/// The application does not receive input while something is being dragged over it from another
	/// application, so modifier keys held during the drag are not reliably reflected in ImGui's
	/// keyboard state when this fires.
	/// </para>
	/// </remarks>
	public Action<string[], System.Numerics.Vector2>? OnFilesDropped { get; init; }

	/// <summary>
	/// Gets or sets the action to be performed when the application starts.
	/// </summary>
	public Action OnStart { get; init; } = () => { };

	/// <summary>
	/// Gets or sets the action to be performed to register additional fonts with custom glyph ranges.
	/// </summary>
	/// <remarks>
	/// Runs after the fonts configured via <see cref="Fonts"/> have been added to the atlas, but
	/// immediately before the atlas is built. This is the correct place to call
	/// <c>FontHelper.AddCustomFont</c> with a custom glyph range (for example
	/// <c>FontHelper.GetMaterialIconRanges()</c>) — fonts merged from <see cref="OnStart"/> are too
	/// late, because the atlas has already finished building by the time <see cref="OnStart"/> runs.
	/// Routing a font through <see cref="Fonts"/> instead is also unsuitable when custom glyph ranges
	/// are needed, since every font added that way is mapped with the extended Unicode/Nerd Font
	/// ranges rather than the ranges the font actually needs.
	/// </remarks>
	public Action? OnConfigureFonts { get; init; }

	/// <summary>
	/// Gets or sets a scoped action to enclose the frame rendering.
	/// </summary>
	public Func<ScopedAction?> FrameWrapperFactory { get; init; } = () => null;

	/// <summary>
	/// Gets or sets the action to be performed on each update tick.
	/// </summary>
	public Action<float> OnUpdate { get; init; } = (delta) => { };

	/// <summary>
	/// Gets or sets the action to be performed on each render tick.
	/// </summary>
	public Action<float> OnRender { get; init; } = (delta) => { };

	/// <summary>
	/// Gets or sets the action to be performed when rendering the application menu.
	/// </summary>
	public Action OnAppMenu { get; init; } = () => { };

	/// <summary>
	/// Gets or sets which of ImGuiApp's own menus are appended to the main menu bar after
	/// <see cref="OnAppMenu"/>. Default is <see cref="ImGuiAppMenus.All"/>, which shows the
	/// Accessibility and Debug menus as every application did before this setting existed.
	/// </summary>
	/// <remarks>
	/// Set <see cref="ImGuiAppMenus.None"/> in an application that ships to users: the Accessibility
	/// menu's UI scale is not saved anywhere, and the Debug menu opens ImGui's own diagnostic windows.
	/// Hiding a menu does not close a window it already opened.
	/// </remarks>
	public ImGuiAppMenus BuiltInMenus { get; init; } = ImGuiAppMenus.All;

	/// <summary>
	/// Gets or sets whether the window presents in HDR when the screen it is on can show it. Default is false.
	/// </summary>
	/// <remarks>
	/// <para>
	/// When it is on, frames are drawn into a half-float target and handed to the platform's HDR
	/// presentation: a DXGI scRGB swap chain on Windows and an extended dynamic range Metal layer on
	/// macOS. Everything ImGui draws keeps its SDR look, placed at the screen's SDR white level, and a
	/// texture made by <c>ImGuiApp.CreateTexture</c> from half-float pixels can hold
	/// values above 1, which the screen shows brighter than white.
	/// <c>ImGuiApp.HdrDisplay</c> says what the screen can do.
	/// </para>
	/// <para>
	/// Elsewhere, or when the platform's presentation can't be set up, the window presents as it
	/// always has and <c>ImGuiApp.HdrDisplay</c> reports an SDR screen.
	/// </para>
	/// </remarks>
	public bool HdrOutput { get; init; }

	/// <summary>
	/// Gets or sets the action to be performed when the application window is moved or resized.
	/// </summary>
	public Action OnMoveOrResize { get; init; } = () => { };

	/// <summary>
	/// Gets or sets the action to be performed when the global UI scale changes.
	/// The parameter is the new scale factor (e.g., 1.0 for 100%, 1.5 for 150%).
	/// This can be used to persist the scale preference.
	/// </summary>
	public Action<float> OnGlobalScaleChanged { get; init; } = (scale) => { };

	/// <summary>
	/// Gets the face the interface is drawn in, or empty to draw it in the bundled Nerd Font.
	/// </summary>
	/// <remarks>
	/// <para>
	/// When set, this face becomes the default font. The Nerd Font is merged beneath it, so icons and
	/// any character the face has no glyph for still draw, and emoji beneath that. A merged font
	/// answers each character from the first source that has it, so the face wins wherever it has a
	/// glyph.
	/// </para>
	/// <para>
	/// That includes the Private Use Area, where the Nerd Font keeps its icons. A face carrying glyphs
	/// there (Inter does) hides the icons at those code points, so remove them from the face first.
	/// </para>
	/// <para>
	/// The Nerd Font stays available on its own, for code and fixed-width columns, under
	/// <see cref="FontAppearance.MonospaceFontName"/>.
	/// </para>
	/// </remarks>
	public ReadOnlyMemory<byte> InterfaceFont { get; init; }

	/// <summary>
	/// Gets or sets the fonts to be used in the application.
	/// </summary>
	/// <value>
	/// A dictionary where the key is the font name and the value is the byte array representing the font data.
	/// </value>
	public Dictionary<string, byte[]> Fonts { get; init; } = [];

	/// <summary>
	/// Gets or sets a value indicating whether to enable extended Unicode support for fonts.
	/// When true, fonts will include extended character ranges for accented characters,
	/// mathematical symbols, currency symbols, emojis, and other Unicode blocks.
	/// When false, only basic ASCII characters (0-127) will be available.
	/// Default is true.
	/// </summary>
	public bool EnableUnicodeSupport { get; init; } = true;

	/// <summary>
	/// Gets or sets a value indicating whether ImGui should save window settings to imgui.ini.
	/// When false, window positions and sizes will not be persisted between sessions.
	/// </summary>
	public bool SaveIniSettings { get; init; } = true;

	/// <summary>
	/// Gets or sets a value indicating whether ImGui's docking support is enabled.
	/// </summary>
	/// <remarks>
	/// Required by <c>ImGuiWidgets.DrawDeferredDocked()</c>, which draws docked windows into a
	/// dockspace over the main viewport. ImGui only accepts the docking flag before the first
	/// frame -- setting it later aborts the process on the following frame -- so it has to be
	/// declared here rather than turned on by the code that wants it. Default is false, which
	/// leaves behavior unchanged for applications that never dock anything.
	/// </remarks>
	public bool EnableDocking { get; init; }

	/// <summary>
	/// Gets or sets a value indicating whether to auto-discover ImGui extensions (ImGuizmo, ImNodes,
	/// ImPlot) by reflecting over loaded assemblies at startup. Default is true.
	/// <para>
	/// On iOS this is effectively always off: reflective assembly scanning is unfriendly to the AOT
	/// trimmer, so the iOS build excludes the extension manager entirely and never auto-discovers,
	/// regardless of this value. There is no way to use ImGuizmo, ImNodes or ImPlot on iOS yet.
	/// </para>
	/// <para>
	/// On desktop, false sets up none of them whatever <see cref="Extensions"/> says; name one after
	/// launch with <c>ImGuiApp.EnableExtensions</c> to use it. That still loads it by reflection.
	/// </para>
	/// </summary>
	public bool AutoDiscoverExtensions { get; init; } = true;

	/// <summary>
	/// Gets or sets which extensions (ImGuizmo, ImNodes, ImPlot) are set up at startup. Default is
	/// <see cref="ImGuiAppExtensions.All"/>, which sets up whichever of them are referenced.
	/// <para>
	/// Each extension costs an assembly load, reflection, and for ImNodes and ImPlot a native
	/// context, before the first frame. An application that draws none of them can set
	/// <see cref="ImGuiAppExtensions.None"/> and skip all of it; one that draws only plots can ask for
	/// <see cref="ImGuiAppExtensions.ImPlot"/> alone. Drawing with an extension that was left out
	/// faults in native code, and <c>ktsu.ImGui.NodeEditor</c> needs
	/// <see cref="ImGuiAppExtensions.ImNodes"/>.
	/// </para>
	/// <para>
	/// <see cref="AutoDiscoverExtensions"/> set to false overrides this and sets up none.
	/// </para>
	/// <para>
	/// An extension left out here can still be turned on after launch with
	/// <c>ImGuiApp.EnableExtensions</c>, which adds to this set, so an application can launch with
	/// <see cref="ImGuiAppExtensions.None"/> and enable ImNodes the first time a node editor opens.
	/// </para>
	/// </summary>
	public ImGuiAppExtensions Extensions { get; init; } = ImGuiAppExtensions.All;

	/// <summary>
	/// Gets the extensions that are actually set up: <see cref="Extensions"/>, unless
	/// <see cref="AutoDiscoverExtensions"/> turns them all off.
	/// </summary>
	internal ImGuiAppExtensions EffectiveExtensions => AutoDiscoverExtensions ? Extensions : ImGuiAppExtensions.None;

	/// <summary>
	/// Gets or sets the performance settings for throttled rendering.
	/// </summary>
	public ImGuiAppPerformanceSettings PerformanceSettings { get; init; } = new();

	/// <summary>
	/// Gets or sets the font memory configuration for limiting texture memory allocation.
	/// This helps prevent excessive memory usage on small GPUs or high-resolution displays.
	/// </summary>
	public FontMemoryGuard.FontMemoryConfig FontMemoryConfig { get; init; } = new();

	internal Dictionary<string, byte[]> DefaultFonts { get; init; } = new Dictionary<string, byte[]>
		{
			{ "default", Resources.Resources.NerdFont}
		};

	/// <summary>
	/// Gets the emoji font data if available, null otherwise.
	/// </summary>
	internal static byte[]? EmojiFont
	{
		get
		{
			try
			{
				return Resources.Resources.NotoEmoji;
			}
			catch (MissingManifestResourceException)
			{
				// NotoEmoji.ttf not available in resources
				return null;
			}
			catch (InvalidOperationException)
			{
				// Resource manager not available
				return null;
			}
		}
	}
}
