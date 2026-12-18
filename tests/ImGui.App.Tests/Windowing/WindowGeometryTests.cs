// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests.Windowing;

using ktsu.ImGui.App.Windowing;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Covers the size, position and bounds arithmetic the window placement code relies on.
/// </summary>
[TestClass]
public sealed class WindowGeometryTests
{
	[TestMethod]
	public void VectorsAddAndSubtractComponentwise()
	{
		Vector2D<int> a = new(10, 20);
		Vector2D<int> b = new(3, 4);

		Assert.AreEqual(new Vector2D<int>(13, 24), a + b);
		Assert.AreEqual(new Vector2D<int>(7, 16), a - b);
		Assert.AreEqual(a + b, Vector2D<int>.Add(a, b));
		Assert.AreEqual(a - b, Vector2D<int>.Subtract(a, b));
	}

	[TestMethod]
	public void DividingAVector_DividesBothComponents()
	{
		Vector2D<int> size = new(1280, 721);

		Assert.AreEqual(new Vector2D<int>(640, 360), size / 2);
		Assert.AreEqual(size / 2, Vector2D<int>.Divide(size, 2));
	}

	[TestMethod]
	public void AVector_PrintsAsAnglePair() =>
		Assert.AreEqual("<160, 140>", new Vector2D<int>(160, 140).ToString());

	[TestMethod]
	public void ARectangle_KnowsItsFarCornerAndCenter()
	{
		Rectangle<int> bounds = new(100, 50, 800, 600);

		Assert.AreEqual(new Vector2D<int>(900, 650), bounds.Max);
		Assert.AreEqual(new Vector2D<int>(500, 350), bounds.Center);
	}

	[TestMethod]
	public void ARectangle_ContainsPointsOnItsEdgesAndNotBeyond()
	{
		Rectangle<int> bounds = new(0, 0, 1600, 1000);

		Assert.IsTrue(bounds.Contains(new Vector2D<int>(0, 0)));
		Assert.IsTrue(bounds.Contains(new Vector2D<int>(1600, 1000)));
		Assert.IsTrue(bounds.Contains(new Vector2D<int>(800, 500)));
		Assert.IsFalse(bounds.Contains(new Vector2D<int>(-1, 500)));
		Assert.IsFalse(bounds.Contains(new Vector2D<int>(800, 1001)));
	}

	[TestMethod]
	public void ARectangle_PrintsItsOriginAndSize() =>
		Assert.AreEqual("{Origin: <0, 0>, Size: <1600, 1000>}", new Rectangle<int>(0, 0, 1600, 1000).ToString());
}
