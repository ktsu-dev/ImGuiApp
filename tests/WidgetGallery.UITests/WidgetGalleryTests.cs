// Copyright (c) 2023-2026 ktsu-dev contributors

[assembly: Microsoft.VisualStudio.TestTools.UnitTesting.DoNotParallelize]

namespace ktsu.ImGui.WidgetGallery.UITests;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using ktsu.ImGui.Styler;
using ktsu.ImGui.WidgetGallery.Catalog;
using ktsu.ThemeProvider;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Drives the gallery tool end to end, so a tile that throws, asserts natively or leaves a dialog
/// open fails here rather than the next time someone regenerates the README images.
/// </summary>
[TestClass]
public sealed class WidgetGalleryTests
{
	private static readonly string[] SwitchTiles = ["switch.png", "toggleswitch.png"];

	private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

	private string output = string.Empty;

	[TestInitialize]
	public void SetUp()
	{
		output = Path.Join(Path.GetTempPath(), "ktsu-widget-gallery-tests", Guid.NewGuid().ToString("N"));
	}

	[TestCleanup]
	public void TearDown()
	{
		if (Directory.Exists(output))
		{
			Directory.Delete(output, recursive: true);
		}
	}

	[TestMethod]
	public void Check_FindsATileForEveryWidget()
	{
		Assert.AreEqual(0, Program.Run(["--check"]));
	}

	[TestMethod]
	public void Help_Succeeds()
	{
		Assert.AreEqual(0, Program.Run(["--help"]));
	}

	[TestMethod]
	public void AnUnrecognisedArgument_IsRefused()
	{
		Assert.AreEqual(2, Program.Run(["--out"]));
		Assert.AreEqual(2, Program.Run(["gallery"]));
	}

	[TestMethod]
	public void TryParse_SeparatesOptionsFromFlags()
	{
		Assert.IsTrue(Program.TryParse(["--check", "--out", "dir", "--themes", "--width", "800"], out Dictionary<string, string> options, out HashSet<string> flags));
		Assert.AreEqual("dir", options["--out"]);
		Assert.AreEqual("800", options["--width"]);
		Assert.IsTrue(flags.SetEquals(["--check", "--themes"]));
	}

	[TestMethod]
	public void Only_CapturesTheMatchingTilesAndNoComposites()
	{
		Assert.AreEqual(0, Program.Run(["--out", output, "--only", "Switch"]));

		string[] tiles = [.. Directory.GetFiles(Path.Join(output, "widgets")).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal)];
		Assert.AreSequenceEqual(SwitchTiles, tiles);
		Assert.IsFalse(File.Exists(Path.Join(output, "widgets.png")));
		Assert.IsFalse(Directory.Exists(Path.Join(output, "themes")));
		Assert.IsFalse(File.Exists(Path.Join(output, "themes.png")));
	}

	[TestMethod]
	public void Themes_WritesAPreviewForEveryThemeAndTheSheet()
	{
		Assert.AreEqual(0, Program.Run(["--out", output, "--themes"]));

		foreach (ThemeRegistry.ThemeInfo theme in ThemeGallery.OrderedThemes)
		{
			AssertIsPng(Path.Join(output, "themes", GalleryEntry.MakeSlug(theme.Name) + ".png"));
		}

		AssertIsPng(Path.Join(output, "themes.png"));
		Assert.IsFalse(Directory.Exists(Path.Join(output, "widgets")));
	}

	[TestMethod]
	public void Themes_DrawEachPreviewInItsOwnTheme()
	{
		GallerySettings settings = new() { OutputDirectory = output };
		IReadOnlyList<ThemeRegistry.ThemeInfo> themes = ThemeGallery.OrderedThemes;
		ThemeRegistry.ThemeInfo dark = themes.First(theme => theme.IsDark);
		ThemeRegistry.ThemeInfo light = themes.First(theme => !theme.IsDark);

		CompositeTile darkTile = ThemeGallery.Capture(dark, settings);
		CompositeTile lightTile = ThemeGallery.Capture(light, settings);

		Assert.AreEqual(ThemeGallery.DarkSection, darkTile.Section);
		Assert.AreEqual(ThemeGallery.LightSection, lightTile.Section);
		Assert.AreEqual(dark.Name, darkTile.Caption);
		Assert.IsFalse(
			darkTile.Pixels.Pixels.SequenceEqual(lightTile.Pixels.Pixels),
			$"'{dark.Name}' and '{light.Name}' rendered identical previews, so the theme was not applied.");
	}

	[TestMethod]
	public void OrderedThemes_ListsDarkThemesBeforeLightOnes()
	{
		IReadOnlyList<ThemeRegistry.ThemeInfo> themes = ThemeGallery.OrderedThemes;
		int firstLight = themes.ToList().FindIndex(theme => !theme.IsDark);

		Assert.AreEqual(Theme.AllThemes.Count, themes.Count);
		Assert.IsTrue(firstLight > 0);
		Assert.IsTrue(themes.Skip(firstLight).All(theme => !theme.IsDark));
	}

	[TestMethod]
	public void Render_WritesEveryTileAndEveryComposite()
	{
		Assert.AreEqual(0, Program.Run(["--out", output, "--width", "900"]));

		IReadOnlyList<GalleryEntry> catalog = GalleryCatalog.Build();

		foreach (GalleryEntry entry in catalog)
		{
			AssertIsPng(Path.Join(output, "widgets", entry.Slug + ".png"));
		}

		AssertIsPng(Path.Join(output, "widgets.png"));

		foreach (GalleryCategory category in catalog.Where(entry => entry.InComposite).Select(entry => entry.Category).Distinct())
		{
			AssertIsPng(Path.Join(output, "widgets-" + GalleryEntry.MakeSlug(GallerySettings.CategoryTitle(category)) + ".png"));
		}

		AssertIsPng(Path.Join(output, "themes.png"));
	}

	private static void AssertIsPng(string path)
	{
		Assert.IsTrue(File.Exists(path), $"{path} was not written.");
		byte[] header = new byte[8];
		using FileStream stream = File.OpenRead(path);
		Assert.AreEqual(header.Length, stream.Read(header));
		Assert.AreSequenceEqual(PngSignature, header);
	}
}
