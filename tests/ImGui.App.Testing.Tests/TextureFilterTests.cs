// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Testing.Tests;

using System;
using System.Numerics;

using Hexa.NET.ImGui;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>Draws a texture at sizes other than its own under each <see cref="TextureFilter"/>.</summary>
[TestClass]
public sealed class TextureFilterTests
{
	private const int Side = 4;

	private static readonly Vector2 Origin = new(10f, 10f);

	/// <summary>A checkerboard of opaque red and blue pixels, the hardest picture to enlarge without blending.</summary>
	private static byte[] Checkerboard(int side)
	{
		byte[] rgba = new byte[side * side * 4];
		for (int i = 0; i < side * side; i++)
		{
			bool isRed = ((i % side) + (i / side)) % 2 == 0;
			rgba[i * 4] = isRed ? (byte)255 : (byte)0;
			rgba[(i * 4) + 2] = isRed ? (byte)0 : (byte)255;
			rgba[(i * 4) + 3] = 255;
		}

		return rgba;
	}

	private static int BlendedPixels(CapturedFrame frame, float drawnSide)
	{
		int blended = 0;
		for (int y = 0; y < (int)drawnSide; y++)
		{
			for (int x = 0; x < (int)drawnSide; x++)
			{
				Rgba32 pixel = frame.GetPixel((int)Origin.X + x, (int)Origin.Y + y);
				if (pixel != new Rgba32(255, 0, 0, 255) && pixel != new Rgba32(0, 0, 255, 255))
				{
					blended++;
				}
			}
		}

		return blended;
	}

	private static CapturedFrame Draw(float drawnSide, Func<ImGuiAppTextureInfo> create)
	{
		ImGuiAppTextureInfo? texture = null;
		using ImGuiAppHarness harness = ImGuiAppHarness.Start(
			new ImGuiAppConfig
			{
				Title = "Texture filter",
				OnRender = _ =>
				{
					texture ??= create();
					ImGui.GetForegroundDrawList().AddImage(texture.TextureRef, Origin, Origin + new Vector2(drawnSide));
				},
			},
			new HarnessOptions { Width = 120, Height = 120 });
		harness.Step(2);
		return harness.Capture();
	}

	private static ImGuiAppTextureInfo PixelArt(int side)
	{
		ImGuiAppTextureInfo texture = ImGuiApp.CreateTexture(Checkerboard(side), side, side);
		ImGuiApp.SetTextureFilter(texture, TextureFilter.PixelArt);
		return texture;
	}

	[TestMethod]
	public void ATextureIsSmoothUnlessAskedOtherwise() =>
		Assert.IsGreaterThan(1000, BlendedPixels(Draw(64f, () => ImGuiApp.CreateTexture(Checkerboard(Side), Side, Side)), 64f));

	[TestMethod]
	public void EnlargedPixelArt_HasOnlyThePicturesOwnColors_InSquaresOfOneSize()
	{
		CapturedFrame frame = Draw(64f, () => PixelArt(Side));

		Assert.AreEqual(0, BlendedPixels(frame, 64f));
		for (int row = 0; row < Side; row++)
		{
			for (int column = 0; column < Side; column++)
			{
				Rgba32 expected = (row + column) % 2 == 0 ? new Rgba32(255, 0, 0, 255) : new Rgba32(0, 0, 255, 255);
				Assert.AreEqual(expected, frame.GetPixel(10 + (column * 16), 10 + (row * 16)), "A square starts here.");
				Assert.AreEqual(expected, frame.GetPixel(10 + (column * 16) + 15, 10 + (row * 16) + 15), "The square ends here.");
			}
		}
	}

	/// <summary>Taking the nearest pixel here would keep some of the picture's rows and lose others.</summary>
	[TestMethod]
	public void PixelArtDrawnSmaller_IsStillSmoothed() =>
		Assert.IsGreaterThan(500, BlendedPixels(Draw(40f, () => PixelArt(64)), 40f));

	[TestMethod]
	public void PixelArt_StaysSharp_WhenItsPixelsAreReplaced() =>
		Assert.AreEqual(0, BlendedPixels(
			Draw(64f, () =>
			{
				ImGuiAppTextureInfo texture = PixelArt(Side);
				ImGuiApp.UpdateTexture(texture, Checkerboard(Side), Side, Side);
				return texture;
			}),
			64f));

	[TestMethod]
	public void PixelArt_CanBeSmoothAgain() =>
		Assert.IsGreaterThan(1000, BlendedPixels(
			Draw(64f, () =>
			{
				ImGuiAppTextureInfo texture = PixelArt(Side);
				ImGuiApp.SetTextureFilter(texture, TextureFilter.Smooth);
				return texture;
			}),
			64f));

	[TestMethod]
	public void HalfFloatPixelArt_StaysSharp() =>
		Assert.AreEqual(0, BlendedPixels(
			Draw(64f, () =>
			{
				Half[] pixels = Array.ConvertAll(Checkerboard(Side), channel => (Half)(channel / 255f));
				ImGuiAppTextureInfo texture = ImGuiApp.CreateTexture(pixels, Side, Side);
				ImGuiApp.SetTextureFilter(texture, TextureFilter.PixelArt);
				ImGuiApp.UpdateTexture(texture, pixels, Side, Side);
				return texture;
			}),
			64f));
}
