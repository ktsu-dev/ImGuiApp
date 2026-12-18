// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Examples.App;

using System.Diagnostics.CodeAnalysis;

using Hexa.NET.ImGui;
using ktsu.ImGui.App;
using ktsu.ImGui.Examples.App.Demos;
using ktsu.ImGui.Widgets;
using ktsu.Semantics.Paths;
using ktsu.Semantics.Strings;

internal static class ImGuiAppDemo
{
	private static bool showAbout;

	// Overlay-mode demo state: a borderless, always-on-top, translucent window locked to a corner.
	private static bool overlayEnabled;
	private static float overlayOpacity = 0.9f;
	private static bool overlayClickThrough;
	private static OverlayCorner overlayCorner = OverlayCorner.TopRight;

	private static readonly List<IDemoTab> demoTabs = [];

	private static readonly DockedWindowDemo DockedWindow = new();

	static ImGuiAppDemo()
	{
		// Initialize all demo tabs
		demoTabs.Add(new BasicWidgetsDemo());
		demoTabs.Add(new AdvancedWidgetsDemo());
		demoTabs.Add(new LayoutDemo());
		demoTabs.Add(new GraphicsDemo());
		demoTabs.Add(new DataVisualizationDemo());
		demoTabs.Add(new InputHandlingDemo());
		demoTabs.Add(new AnimationDemo());
		demoTabs.Add(new UnicodeDemo());
		demoTabs.Add(new NerdFontDemo());
		demoTabs.Add(new ImGuizmoDemo());
		demoTabs.Add(new Viewport3DDemo());
		demoTabs.Add(new HdrDemo());
		demoTabs.Add(new ImNodesDemo());
		demoTabs.Add(new ImPlotDemo());
		demoTabs.Add(new CleanImNodesDemo());
		demoTabs.Add(new UtilityDemo());
	}

	/// <summary>
	/// Builds the configuration the demo runs on. Extracted from <c>Main</c> so a UI test drives the
	/// real configuration rather than a parallel one written for testing.
	/// </summary>
	/// <returns>The application configuration.</returns>
	internal static ImGuiAppConfig BuildConfig() => new()
	{
		Title = "ImGuiApp Demo",
		IconPath = AppContext.BaseDirectory.As<AbsoluteDirectoryPath>() / "icon.png".As<FileName>(),
		OnStart = OnStart,
		OnConfigureFonts = OnConfigureFonts,
		OnRender = OnRender,
		OnAppMenu = OnAppMenu,
		SaveIniSettings = false,
		// DrawDeferredDocked below draws the DockedWindow demo into a dockspace, which ImGui only
		// permits when docking was enabled before the first frame.
		EnableDocking = true,
		// Presents through the platform's HDR path where there is one, so the HDR tab's ramp can run
		// past white. Elsewhere the window presents in SDR exactly as it would without it.
		HdrOutput = true,
		// Note: EnableUnicodeSupport = true by default, so Unicode and emojis are automatically enabled!
		Fonts = new Dictionary<string, byte[]>
		{
			{ nameof(Properties.Resources.CARDCHAR), Properties.Resources.CARDCHAR }
		},
		// Example of configuring performance settings for throttled rendering
		// Uses PID controller for accurate frame rate limiting instead of simple sleep-based approach
		// VSync is disabled to allow frame limiting below monitor refresh rate
		// Defaults: Kp=1.8, Ki=0.048, Kd=0.237 (from comprehensive auto-tuning)
		PerformanceSettings = new()
		{
			EnableThrottledRendering = true,
			// Overlay mode keeps animating at 60 FPS even while unfocused (it's always-on-top
			// and shows live content), bypassing the focus/idle/visibility throttling.
			OverlayFps = 60.0,
			// Using default values: Focused=30, Unfocused=5, Idle=10 FPS
			// But with a shorter idle timeout for demo purposes
			IdleTimeoutSeconds = 5.0, // Consider idle after 5 seconds (default is 30)
		},
	};

	private static void Main() => ImGuiApp.Start(BuildConfig());

	/// <summary>
	/// Returns the demo state a test can disturb to its starting value. The demo keeps its state in
	/// statics, which outlive a harness, so a test that ran before this one would otherwise decide
	/// what this one starts from.
	/// </summary>
	internal static void ResetState()
	{
		showAbout = false;
		overlayEnabled = false;
		overlayOpacity = 0.9f;
		overlayClickThrough = false;
		overlayCorner = OverlayCorner.TopRight;
		GetTab<Viewport3DDemo>().ResetState();
		GetTab<HdrDemo>().ResetState();
	}

	/// <summary>Gets the registered tab of the given type, so a test can read its state.</summary>
	/// <typeparam name="T">The tab's type.</typeparam>
	/// <returns>The tab.</returns>
	internal static T GetTab<T>() where T : IDemoTab => demoTabs.OfType<T>().Single();

	/// <summary>Gets the names of the tabs the demo registers, in the order they are drawn.</summary>
	internal static IReadOnlyList<string> TabNames => [.. demoTabs.Select(tab => tab.TabName)];

	/// <summary>Gets a value indicating whether the About window is showing.</summary>
	internal static bool ShowAbout => showAbout;

	/// <summary>Gets a value indicating whether overlay mode is engaged.</summary>
	internal static bool OverlayEnabled => overlayEnabled;

	// Loading textures from OnStart exercises the texture-upload path while the renderer backend
	// is still being constructed (OnStart runs inside the ImGuiController ctor, before the
	// controller field is assigned). This guards against the "Renderer backend is not
	// initialized" regression: if it returns, the demo crashes here on launch. GraphicsDemo
	// loads a disjoint set lazily in the render loop to cover the other path.
	private static void OnStart()
	{
		AbsoluteFilePath iconPath = AppContext.BaseDirectory.As<AbsoluteDirectoryPath>() / "icon.png".As<FileName>();
		_ = ImGuiApp.GetOrLoadTexture(iconPath);
		DemoImages.LoadEager();

		// Registers with Hexa's WidgetManager; only rendered by DrawDeferredDocked below.
		DockedWindow.Show();
	}

	// OnConfigureFonts runs after ImGuiAppConfig.Fonts has been added to the atlas but before the
	// atlas is built, which is the only point at which a font merged with custom glyph ranges is
	// actually rasterized. Registering it from OnStart instead is too late: OnStart runs after the
	// atlas has already finished building for this frame, so a font merged there is silently never
	// rasterized (no compile error, no exception — just missing glyphs).
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "FontHelper.GetMaterialIconRanges() returns a uint* that ImGui owns for the lifetime of the atlas; the pointer is passed straight through and never dereferenced or retained here.")]
	private static void OnConfigureFonts()
	{
		// Material Icons lives in the Unicode Private Use Area (U+E000-U+F8FF), which overlaps the
		// Nerd Font ranges ImGuiApp loads by default -- Material's Computer glyph at U+E31E falls
		// inside the Nerd Font Weather Icons range. A merged font cannot own a codepoint twice, so
		// whichever font is merged last wins the contested span.
		//
		// Note this deliberately does NOT go through ImGuiAppConfig.Fonts: that path applies the
		// Nerd Font glyph ranges, which do not cover Material's codepoints, so the icons would
		// still be missing. Hexa-backed widgets such as ImGuiWidgets.DatePicker and
		// ImGuiWidgets.FileTreeView need this font; without it they render placeholder boxes.
		AbsoluteFilePath materialIconsPath =
			AppContext.BaseDirectory.As<AbsoluteDirectoryPath>() / "MaterialIcons-Regular.ttf".As<FileName>();

		if (File.Exists(materialIconsPath.ToString()))
		{
			ImGuiIOPtr io = ImGui.GetIO();
			byte[] fontData = File.ReadAllBytes(materialIconsPath.ToString());
			unsafe
			{
				_ = FontHelper.AddCustomFont(io, fontData, 16f, FontHelper.GetMaterialIconRanges(), mergeWithPrevious: true);
			}
		}
	}

	private static void OnRender(float dt)
	{
		// Keep the native window styling in sync with the overlay-demo toggle. Calling these
		// every frame is cheap — the underlying window is only restyled when something changes.
		if (overlayEnabled)
		{
			ImGuiApp.EnableOverlay(overlayOpacity, overlayClickThrough);
			ImGuiApp.SetOverlayGeometry(overlayCorner, offsetX: 24, offsetY: 24, width: 380, height: 320);
		}
		else
		{
			ImGuiApp.DisableOverlay();
		}

		// Update all demo tabs
		foreach (IDemoTab demo in demoTabs)
		{
			demo.Update(dt);
		}

		// In overlay mode show a compact control strip instead of the full tabbed UI.
		if (overlayEnabled)
		{
			RenderOverlayControls();
		}
		else
		{
			RenderMainDemoWindow();
		}

		// Show about window if requested
		if (showAbout)
		{
			RenderAboutWindow();
		}

		// DrawDeferredDocked creates a dockspace over the main viewport and draws registered
		// DockedWindows, plus every dialog, message box and popup. It is mutually exclusive with
		// DrawDeferred, which it already includes.
		ImGuiWidgets.DrawDeferredDocked();
	}

	// Demonstrates the canonical overlay API: toggle, opacity, click-through, and corner anchor.
	private static void RenderOverlayControls()
	{
		ImGui.TextUnformatted("Overlay mode");
		ImGui.Separator();

		_ = DemoProbe.SliderFloat("Opacity", ref overlayOpacity, 0.2f, 1.0f, "%.2f");
		_ = DemoProbe.Checkbox("Click-through", ref overlayClickThrough);

		int corner = (int)overlayCorner;
		if (ImGui.Combo("Corner", ref corner, "Top-left\0Top-right\0Bottom-left\0Bottom-right\0"))
		{
			overlayCorner = (OverlayCorner)corner;
		}

		if (overlayClickThrough)
		{
			ImGui.TextDisabled("Click-through is on — toggle it from the View menu to interact.");
		}

		if (DemoProbe.Button("Exit overlay"))
		{
			overlayEnabled = false;
		}
	}

	private static void RenderMainDemoWindow()
	{
		// Create tabs for different demo sections
		if (ImGui.BeginTabBar("DemoTabs", ImGuiTabBarFlags.None))
		{
			// Render all demo tabs
			foreach (IDemoTab demo in demoTabs)
			{
				demo.Render();
			}
			ImGui.EndTabBar();
		}
	}

	private static void RenderAboutWindow()
	{
		ImGui.Begin("About ImGuiApp Demo", ref showAbout);
		ImGui.SeparatorText("ImGuiApp Demo Application");
		ImGui.Text("This demo showcases extensive ImGui.NET features including:");
		ImGui.BulletText("Basic and advanced widgets");
		ImGui.BulletText("Layout systems (columns, tables, tabs)");
		ImGui.BulletText("Custom graphics and drawing");
		ImGui.BulletText("Data visualization and plotting");
		ImGui.BulletText("Input handling and interaction");
		ImGui.BulletText("Animations and effects");
		ImGui.BulletText("File operations and utilities");
		ImGui.BulletText("3D manipulation gizmos (ImGuizmo)");
		ImGui.BulletText("Node-based editing (ImNodes)");
		ImGui.BulletText("Advanced plotting (ImPlot)");
		ImGui.SeparatorText("Built with");
		ImGui.BulletText("Hexa.NET.ImGui");
		ImGui.BulletText("Hexa.NET.ImGuizmo - 3D manipulation gizmos");
		ImGui.BulletText("Hexa.NET.ImNodes - Node editor system");
		ImGui.BulletText("Hexa.NET.ImPlot - Advanced plotting library");
		ImGui.BulletText("Hexa.NET.SDL3 - Windowing and input");
		ImGui.BulletText("Hexa.NET.OpenGL - Rendering");
		ImGui.BulletText("ktsu.ImGuiApp Framework");
		ImGui.End();
	}

	private static void OnAppMenu()
	{
		if (DemoProbe.BeginMenu("View"))
		{
			DemoProbe.MenuItem("Overlay mode", string.Empty, ref overlayEnabled);
			if (overlayEnabled)
			{
				DemoProbe.MenuItem("Overlay click-through", string.Empty, ref overlayClickThrough);
			}
			ImGui.EndMenu();
		}

		if (DemoProbe.BeginMenu("Help"))
		{
			DemoProbe.MenuItem("About", string.Empty, ref showAbout);
			ImGui.EndMenu();
		}
	}
}
