// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.WidgetGallery;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;

using Hexa.NET.ImGui;

using ktsu.ImGui.App;
using ktsu.ImGui.App.Testing;
using ktsu.ImGui.Bulkhead;
using ktsu.ImGui.Examples.Monsoon;
using ktsu.ImGui.Examples.Phosphor;
using ktsu.ImGui.Examples.Sortie;
using ktsu.ImGui.Monsoon;
using ktsu.ImGui.Phosphor;
using ktsu.ImGui.Sortie;

/// <summary>
/// Photographs the demo of each themed widget package (Bulkhead, Sortie, Phosphor and Monsoon), which
/// draws that package's theme and every one of its widgets on one screen.
/// </summary>
/// <remarks>
/// The Sortie, Phosphor and Monsoon demos are driven through the same <c>BuildConfig</c> their UI
/// tests use, so a picture shows exactly what running the demo shows, in the application's own font.
/// The Bulkhead demo spreads its widgets over three sidebar sections, so Bulkhead gets a screen of its
/// own here that draws every widget at once.
/// </remarks>
internal static class LookGallery
{
	/// <summary>The size Sortie and Phosphor are photographed at, which their layouts fill.</summary>
	private static readonly Vector2 FullScreen = new(1400, 900);

	/// <summary>
	/// Frames drawn before the picture is taken: enough for the Phosphor terminal to type its boot log
	/// and the radar and oscilloscope to move off their starting positions.
	/// </summary>
	private const int SettleFrames = 240;

	/// <summary>Gets every look, in the order the README shows them.</summary>
	internal static IReadOnlyList<Look> Looks { get; } =
	[
		new("bulkhead", "ImGui.Bulkhead", new Vector2(1100, 460), () => new ImGuiAppConfig
		{
			Title = "ImGui.Bulkhead",
			OnStart = BulkheadStyle.Apply,
			OnRender = _ => DrawBulkhead(),
		}),
		new("sortie-standby", "ImGui.Sortie, standby", FullScreen, () =>
		{
			ImGuiSortieDemo.ResetState();
			return ImGuiSortieDemo.BuildConfig();
		}),
		new("sortie-emergency", "ImGui.Sortie, emergency", FullScreen, () =>
		{
			ImGuiSortieDemo.ResetState();
			return ImGuiSortieDemo.BuildConfig();
		})
		{
			AfterStart = () => ImGuiSortieDemo.SetCondition(SortieCondition.Emergency),
		},
		new("phosphor-green", "ImGui.Phosphor, green", FullScreen, () =>
		{
			ImGuiPhosphorDemo.ResetState();
			ImGuiPhosphorDemo.Tint = PhosphorTint.Green;
			return ImGuiPhosphorDemo.BuildConfig();
		}),
		new("phosphor-amber", "ImGui.Phosphor, amber", FullScreen, () =>
		{
			ImGuiPhosphorDemo.ResetState();
			ImGuiPhosphorDemo.Tint = PhosphorTint.Amber;
			return ImGuiPhosphorDemo.BuildConfig();
		}),

		// Monsoon's panels stretch to the bottom of the screen, so a shorter screen keeps them from
		// being mostly empty.
		new("monsoon", "ImGui.Monsoon", new Vector2(1200, 580), () =>
		{
			ImGuiMonsoonDemo.ResetState();
			return ImGuiMonsoonDemo.BuildConfig();
		}),
	];

	/// <summary>Photographs every look into <c>looks/</c> under the output directory.</summary>
	/// <param name="settings">How the gallery is being rendered.</param>
	/// <returns>True when every look was captured.</returns>
	public static bool Render(GallerySettings settings)
	{
		string directory = Path.Join(settings.OutputDirectory, "looks");
		Directory.CreateDirectory(directory);

		List<string> failures = [];
		Stopwatch clock = Stopwatch.StartNew();

		foreach (Look look in Looks)
		{
			Console.Write($"  {look.Caption,-28}");

			try
			{
				Bitmap32 pixels = Program.Quietly(() => Capture(look, settings));
				pixels.SavePng(Path.Join(directory, look.Slug + ".png"));
				Console.WriteLine($"{pixels.Width}x{pixels.Height}");
			}
			catch (Exception exception) when (exception is InvalidOperationException or HarnessFrameException)
			{
				failures.Add(look.Caption);
				Console.WriteLine($"FAILED: {exception.Message}");
			}
		}

		Console.WriteLine($"Captured {Looks.Count - failures.Count} of {Looks.Count} looks in {clock.Elapsed.TotalSeconds:F1}s into {directory}");

		foreach (string failure in failures)
		{
			Console.Error.WriteLine($"Failed to capture '{failure}'.");
		}

		return failures.Count == 0;
	}

	/// <summary>Runs one demo in a fresh harness and returns its screen.</summary>
	/// <param name="look">The look to photograph.</param>
	/// <param name="settings">How the gallery is being rendered.</param>
	/// <returns>The whole screen.</returns>
	internal static Bitmap32 Capture(Look look, GallerySettings settings)
	{
		ImGuiAppConfig demo = look.BuildConfig();

		// The application font first, then whatever the demo does on start, which is where each one
		// applies its theme. The demos set nothing beyond a title and these two callbacks. The main
		// menu bar is left off: none of the demos has a menu of its own, so it would hold only the
		// built-in Accessibility and Debug menus. ImGuiApp draws no menu bar when OnAppMenu is null.
		ImGuiAppConfig config = new()
		{
			Title = demo.Title,
			OnRender = demo.OnRender,
			OnAppMenu = null!,
			BuiltInMenus = ImGuiAppMenus.None,
			OnStart = () =>
			{
				settings.LoadFonts();
				demo.OnStart();
				look.AfterStart?.Invoke();
			},
			SaveIniSettings = false,
		};

		int width = (int)look.Size.X;
		int height = (int)look.Size.Y;

		try
		{
			using ImGuiAppHarness harness = ImGuiAppHarness.Start(config, new HarnessOptions { Width = width, Height = height });

			// Park the pointer off screen so nothing is drawn hovered.
			harness.Mouse.MoveTo(-100f, -100f);
			harness.Step(SettleFrames);

			return TileCapture.Crop(harness.Target, new Rectangle(0, 0, width, height), 0);
		}
		finally
		{
			// The demos keep their state in statics, and Monsoon's motion setting is global, so put
			// both back for whatever runs next in this process.
			ImGuiSortieDemo.ResetState();
			ImGuiPhosphorDemo.ResetState();
			ImGuiMonsoonDemo.ResetState();
			MonsoonEffects.Motion = MonsoonMotion.Full;
		}
	}

	/// <summary>
	/// Draws every <c>ktsu.ImGui.Bulkhead</c> widget on one panel: the sidebar of buttons, headers,
	/// toggles, bars, gauges, capped buttons and an elbow. The demo shows the same widgets one sidebar
	/// section at a time.
	/// </summary>
	private static void DrawBulkhead()
	{
		using BulkheadPanel panel = ImGuiBulkhead.Panel("Main Console", Vector2.Zero);

		using (panel.Sidebar())
		{
			float sidebarWidth = ImGui.GetContentRegionAvail().X;
			Vector2 buttonSize = new(sidebarWidth, ImGui.GetFrameHeight() * 1.5f);
			ImGuiBulkhead.Button("Status", buttonSize, BulkheadPalette.Sunflower, BulkheadCaps.None);
			ImGuiBulkhead.Button("Power", buttonSize, BulkheadPalette.Periwinkle, BulkheadCaps.None);
			ImGuiBulkhead.Button("Comms", buttonSize, BulkheadPalette.Mauve, BulkheadCaps.None);
		}

		using (panel.Content())
		{
			float frame = ImGui.GetFrameHeight();
			float width = ImGui.GetContentRegionAvail().X;
			float barHeight = frame * 0.6f;

			ImGuiBulkhead.Header("Status");
			ImGui.Spacing();
			bool shields = true;
			bool sensors = false;
			ImGuiBulkhead.Toggle("Shields", ref shields);
			ImGui.SameLine();
			ImGuiBulkhead.Toggle("Sensors", ref sensors);
			ImGui.Spacing();
			ImGuiBulkhead.Bar("hull", new Vector2(width * 0.7f, barHeight), BulkheadPalette.Ice, BulkheadCaps.Start, "Hull 98%");
			ImGuiBulkhead.Bar("deflector", new Vector2(width * 0.45f, barHeight), BulkheadPalette.Seafoam, BulkheadCaps.Start, "Deflector");
			ImGuiBulkhead.Bar("warning", new Vector2(width * 0.25f, barHeight), BulkheadPalette.Ember, BulkheadCaps.Both, "Alert");

			ImGui.Spacing();
			ImGuiBulkhead.Header("Power", 0f, BulkheadPalette.Periwinkle);
			ImGui.Spacing();
			ImGuiBulkhead.Gauge("output", 0.62f);
			ImGui.SameLine();
			ImGui.TextUnformatted("62%");
			ImGuiBulkhead.Button("Raise", default, BulkheadPalette.Amber, BulkheadCaps.Start);
			ImGui.SameLine();
			ImGuiBulkhead.Button("Lower", default, BulkheadPalette.Apricot, BulkheadCaps.End);
			ImGuiBulkhead.Gauge("reserve", 0.3f, default, 8, BulkheadPalette.Sunflower);

			ImGui.Spacing();
			ImGuiBulkhead.Header("Comms", 0f, BulkheadPalette.Mauve);
			ImGui.Spacing();
			ImGuiBulkhead.Elbow("relay", new Vector2(frame * 8f, frame * 3f), BulkheadCorner.TopLeft, frame * 2f, barHeight, BulkheadPalette.Periwinkle, "Relay");
			ImGui.SameLine();
			ImGuiBulkhead.Button("Hail");
		}
	}

	/// <summary>One themed package's screen, as the gallery photographs it.</summary>
	/// <param name="Slug">The picture's file name, without the extension.</param>
	/// <param name="Caption">What the picture shows, for the tool's progress output.</param>
	/// <param name="Size">The screen's size, in pixels.</param>
	/// <param name="BuildConfig">Resets the demo and returns the configuration it runs on.</param>
	internal sealed record Look(string Slug, string Caption, Vector2 Size, Func<ImGuiAppConfig> BuildConfig)
	{
		/// <summary>Gets what to do after the demo's own start, to show it in a state other than its first.</summary>
		public Action? AfterStart { get; init; }
	}
}
