// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.WidgetGallery;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;

using Hexa.NET.ImGui;

using ktsu.ImGui.App;
using ktsu.ImGui.App.Testing;
using ktsu.ImGui.Styler;
using ktsu.ThemeProvider;

/// <summary>
/// Renders one preview per built-in <c>ktsu.ImGui.Styler</c> theme, a small window of standard
/// controls drawn in that theme, and composites them into a sheet for the README.
/// </summary>
internal static class ThemeGallery
{
	/// <summary>The width of one preview, in pixels. Four fit across a 1200 pixel sheet.</summary>
	internal const int PreviewWidth = 272;

	/// <summary>The height of one preview, in pixels.</summary>
	internal const int PreviewHeight = 214;

	/// <summary>Frames drawn before the picture is taken, so the window's layout and focus settle.</summary>
	private const int SettleFrames = 4;

	/// <summary>The heading dark themes are grouped under.</summary>
	internal const string DarkSection = "Dark themes";

	/// <summary>The heading light themes are grouped under.</summary>
	internal const string LightSection = "Light themes";

	/// <summary>
	/// Gets every built-in theme in the order the sheet shows them: dark before light, then by family
	/// and name.
	/// </summary>
	internal static IReadOnlyList<ThemeRegistry.ThemeInfo> OrderedThemes =>
		[.. Theme.AllThemes
			.OrderBy(theme => theme.IsDark ? 0 : 1)
			.ThenBy(theme => theme.Family, StringComparer.OrdinalIgnoreCase)
			.ThenBy(theme => theme.Name, StringComparer.OrdinalIgnoreCase)];

	/// <summary>Renders every theme's preview and the sheet that collects them.</summary>
	/// <param name="settings">How the gallery is being rendered.</param>
	/// <returns>True when every preview was captured.</returns>
	public static bool Render(GallerySettings settings)
	{
		string previewDirectory = Path.Join(settings.OutputDirectory, "themes");
		Directory.CreateDirectory(previewDirectory);

		IReadOnlyList<ThemeRegistry.ThemeInfo> themes = OrderedThemes;
		List<CompositeTile> tiles = [];
		List<string> failures = [];
		Stopwatch clock = Stopwatch.StartNew();

		foreach (ThemeRegistry.ThemeInfo theme in themes)
		{
			Console.Write($"  {theme.Name,-28}");

			try
			{
				CompositeTile tile = Program.Quietly(() => Capture(theme, settings));
				tile.Pixels.SavePng(Path.Join(previewDirectory, GalleryEntry.MakeSlug(theme.Name) + ".png"));
				tiles.Add(tile);
				Console.WriteLine($"{tile.Pixels.Width}x{tile.Pixels.Height}");
			}
			catch (Exception exception) when (exception is InvalidOperationException or HarnessFrameException)
			{
				failures.Add(theme.Name);
				Console.WriteLine($"FAILED: {exception.Message}");
			}
		}

		Console.WriteLine($"Captured {tiles.Count} of {themes.Count} theme previews in {clock.Elapsed.TotalSeconds:F1}s into {previewDirectory}");

		if (tiles.Count > 0)
		{
			Program.WriteComposite(Path.Join(settings.OutputDirectory, "themes.png"), "ktsu.ImGui.Styler themes", tiles, settings);
		}

		foreach (string failure in failures)
		{
			Console.Error.WriteLine($"Failed to capture the '{failure}' theme.");
		}

		return failures.Count == 0;
	}

	/// <summary>Draws the preview window in one theme in a fresh harness and returns the picture.</summary>
	/// <param name="theme">The theme to draw in.</param>
	/// <param name="settings">How the gallery is being rendered.</param>
	/// <returns>The preview, captioned with the theme's name.</returns>
	internal static CompositeTile Capture(ThemeRegistry.ThemeInfo theme, GallerySettings settings)
	{
		ISemanticTheme instance = theme.CreateInstance();
		bool applied = false;
		Vector2 captionSize = default;
		float lineHeight = 0f;

		void Render()
		{
			// Applied from the first frame rather than OnStart, so nothing the application sets up
			// after start can overwrite the colours.
			if (!applied)
			{
				Theme.Apply(instance);
				applied = true;
			}

			DrawPreview(theme.Name);

			captionSize = ImGui.CalcTextSize(theme.Name);
			lineHeight = ImGui.GetTextLineHeight();
		}

		using ImGuiAppHarness harness = ImGuiAppHarness.Start(
			new ImGuiAppConfig
			{
				Title = theme.Name,
				OnRender = _ => Render(),
				OnStart = settings.LoadFonts,
				SaveIniSettings = false,
			},
			new HarnessOptions { Width = PreviewWidth, Height = PreviewHeight });

		// Park the pointer off screen so nothing is drawn hovered.
		harness.Mouse.MoveTo(-100f, -100f);
		harness.Step(SettleFrames);

		Bitmap32 pixels = TileCapture.Crop(harness.Target, new Rectangle(0, 0, PreviewWidth, PreviewHeight), 0);
		return new CompositeTile(theme.Name, theme.IsDark ? DarkSection : LightSection, pixels, captionSize, lineHeight);
	}

	/// <summary>
	/// Draws a window filling the viewport with one of each of the controls a theme colours most
	/// visibly: a focused title bar, tabs, a button, a checkbox, a slider, a text field, a combo, a
	/// progress bar, an open header with a selected row, and disabled text.
	/// </summary>
	/// <param name="title">The window's title.</param>
	private static void DrawPreview(string title)
	{
		ImGuiViewportPtr viewport = ImGui.GetMainViewport();
		ImGui.SetNextWindowPos(viewport.Pos);
		ImGui.SetNextWindowSize(viewport.Size);
		ImGui.SetNextWindowFocus();

		const ImGuiWindowFlags Flags = ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoCollapse
			| ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

		if (ImGui.Begin(title + "##theme-preview", Flags))
		{
			if (ImGui.BeginTabBar("##tabs"))
			{
				if (ImGui.BeginTabItem("Controls"))
				{
					DrawControls();
					ImGui.EndTabItem();
				}

				if (ImGui.BeginTabItem("Data"))
				{
					ImGui.EndTabItem();
				}

				ImGui.EndTabBar();
			}
		}

		ImGui.End();
	}

	private static void DrawControls()
	{
		float width = ImGui.GetContentRegionAvail().X;

		ImGui.Button("Button");
		ImGui.SameLine();
		bool check = true;
		ImGui.Checkbox("Checkbox", ref check);

		ImGui.SetNextItemWidth(width * 0.5f);
		float value = 0.6f;
		ImGui.SliderFloat("##slider", ref value, 0f, 1f, "%.2f");
		ImGui.SameLine();
		ImGui.SetNextItemWidth(-1f);
		int selected = 0;
		ImGui.Combo("##combo", ref selected, "Combo\0Second\0\0");

		ImGui.SetNextItemWidth(-1f);
		string text = "Text input";
		ImGui.InputText("##input", ref text, 64);

		ImGui.ProgressBar(0.7f, new Vector2(-1f, 0f));

		if (ImGui.CollapsingHeader("Header", ImGuiTreeNodeFlags.DefaultOpen))
		{
			ImGui.Selectable("Selected row", true);
			ImGui.TextDisabled("Disabled text");
		}
	}
}
