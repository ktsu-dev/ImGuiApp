// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.examples.ImGuiStylerDemo.UITests;

using System;
using System.Linq;
using System.Numerics;

using Hexa.NET.ImGui;

using ktsu.ImGui.App;
using ktsu.ImGui.App.Testing;
using ktsu.ImGui.App.Testing.Support;
using ktsu.ImGui.Color;
using ktsu.ImGui.Styler;
using ktsu.Semantics.Color;
using ktsu.ThemeProvider;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Covers the allocation-free <c>ScopedColor.Push</c> / <c>ScopedThemeColor.Push</c> /
/// <c>ScopedTheme.Push</c> paths added following the #816 pattern: each scope must change the
/// style colour while alive, restore it on dispose, do nothing when disabled, and never allocate
/// on the managed heap. The class-based constructors are exercised alongside to prove the
/// original API still behaves and allocates more.
/// </summary>
[TestClass]
public sealed class ScopedColorRefTests
{
	private ImGuiAppHarness harness = null!;

	/// <summary>Gets or sets the context MSTest supplies for the running test.</summary>
	public TestContext TestContext { get; set; } = null!;

	[TestInitialize]
	public void SetUp()
	{
		harness = ImGuiAppHarness.Start(
			new ImGuiAppConfig
			{
				Title = nameof(ScopedColorRefTests),
				SaveIniSettings = false,
				OnRender = _ => { },
			},
			new HarnessOptions { Width = 800, Height = 600 });

		harness.Step(2);
	}

	[TestCleanup]
	public void TearDown()
	{
		TestContext.KeepFailureFrame(harness);
		harness?.Dispose();
	}

	private static Vector4 StyleColor(ImGuiCol col) => ImGui.GetStyle().Colors[(int)col];

	[TestMethod]
	public void ScopedColor_Push_ChangesTheColourInsideTheScopeAndRestoresItOnDispose()
	{
		Vector4 original = StyleColor(ImGuiCol.Button);

		using (ScopedColor.Push(ImGuiCol.Button, new ImColor() { Value = new Vector4(1f, 0f, 0f, 1f) }))
		{
			Assert.AreEqual(new ImColor() { Value = new Vector4(1f, 0f, 0f, 1f) }.Value, StyleColor(ImGuiCol.Button));
		}

		Assert.AreEqual(original, StyleColor(ImGuiCol.Button));
	}

	[TestMethod]
	public void ScopedColor_Push_AcceptsSemanticColorAndSrgbOverloads()
	{
		Vector4 original = StyleColor(ImGuiCol.Text);

		Color semantic = Color.FromHex("#ff6b6b");
		using (ScopedColor.Push(ImGuiCol.Text, semantic))
		{
			Assert.AreEqual(semantic.ToImColor().Value, StyleColor(ImGuiCol.Text));
		}

		Assert.AreEqual(original, StyleColor(ImGuiCol.Text));

		Srgb srgb = new(0f, 1f, 0f);
		using (ScopedColor.Push(ImGuiCol.Text, srgb))
		{
			Assert.AreEqual(srgb.ToImColor(1f).Value, StyleColor(ImGuiCol.Text));
		}

		Assert.AreEqual(original, StyleColor(ImGuiCol.Text));
	}

	[TestMethod]
	public void ScopedColor_Push_DoesNotAllocateOnTheManagedHeap()
	{
		const int iterations = 10_000;

		for (int i = 0; i < iterations; i++)
		{
			using (ScopedColor.Push(ImGuiCol.Button, new ImColor() { Value = new Vector4(1f, 0f, 0f, 1f) }))
			{
			}
		}

		long before = GC.GetAllocatedBytesForCurrentThread();
		for (int i = 0; i < iterations; i++)
		{
			using (ScopedColor.Push(ImGuiCol.Button, new ImColor() { Value = new Vector4(1f, 0f, 0f, 1f) }))
			{
			}
		}

		long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

		// A per-scope allocation must fail this; a small constant for one-time runtime work does not.
		Assert.IsTrue(allocated <= 1_024, $"ScopedColor.Push allocated {allocated} bytes across {iterations} scopes; it must not allocate per scope.");

		long classBefore = GC.GetAllocatedBytesForCurrentThread();
		for (int i = 0; i < iterations; i++)
		{
			using (new ScopedColor(ImGuiCol.Button, new ImColor() { Value = new Vector4(1f, 0f, 0f, 1f) }))
			{
			}
		}

		long classAllocated = GC.GetAllocatedBytesForCurrentThread() - classBefore;
		Assert.IsTrue(classAllocated > allocated, $"The class-based ScopedColor allocated {classAllocated} bytes against {allocated} for the ref struct; the allocation-free path should allocate less.");
	}

	[TestMethod]
	public void ScopedThemeColor_Push_ChangesTheDerivedColoursAndRestoresThem()
	{
		Vector4 original = StyleColor(ImGuiCol.Text);
		Vector4 originalButton = StyleColor(ImGuiCol.Button);

		using (ScopedThemeColor.Push(new ImColor() { Value = new Vector4(1f, 0f, 0f, 1f) }))
		{
			Assert.AreNotEqual(original, StyleColor(ImGuiCol.Text));
		}

		Assert.AreEqual(original, StyleColor(ImGuiCol.Text));
		Assert.AreEqual(originalButton, StyleColor(ImGuiCol.Button));
	}

	[TestMethod]
	public void ScopedThemeColor_PushDisabled_LeavesTheColoursUntouched()
	{
		Vector4 original = StyleColor(ImGuiCol.Text);

		using (ScopedThemeColor.Push(new ImColor() { Value = new Vector4(1f, 0f, 0f, 1f) }, enabled: false))
		{
			Assert.AreEqual(original, StyleColor(ImGuiCol.Text));
		}

		Assert.AreEqual(original, StyleColor(ImGuiCol.Text));
	}

	[TestMethod]
	public void ScopedTheme_Push_AppliesTheThemeMappingAndRestoresItOnDispose()
	{
		ISemanticTheme theme = Theme.CreateAllThemeInstances()[0];
		IReadOnlyDictionary<ImGuiCol, Vector4> mapping = Theme.GetColorMapping(theme);
		Assert.IsTrue(mapping.Count > 0, "The theme produced no colour mapping to apply.");

		ImGuiCol probe = mapping.Keys.First();
		Vector4 original = StyleColor(probe);

		using (ScopedTheme.Push(theme))
		{
			Assert.AreEqual(mapping[probe], StyleColor(probe));
		}

		Assert.AreEqual(original, StyleColor(probe));
	}

	[TestMethod]
	public void ScopedTheme_Push_DoesNotAllocateOnTheManagedHeap()
	{
		ISemanticTheme theme = Theme.CreateAllThemeInstances()[0];
		const int iterations = 1_000;

		for (int i = 0; i < iterations; i++)
		{
			using (ScopedTheme.Push(theme))
			{
			}
		}

		long before = GC.GetAllocatedBytesForCurrentThread();
		for (int i = 0; i < iterations; i++)
		{
			using (ScopedTheme.Push(theme))
			{
			}
		}

		long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

		// The theme's colour mapping is cached by ScopedTheme, so the scope itself must not allocate
		// per use once the cache is warm.
		Assert.IsTrue(allocated <= 1_024, $"ScopedTheme.Push allocated {allocated} bytes across {iterations} scopes; it must not allocate per scope once the mapping cache is warm.");
	}

	[TestMethod]
	public void ClassConstructors_StillWork()
	{
		Vector4 originalButton = StyleColor(ImGuiCol.Button);
		Vector4 originalText = StyleColor(ImGuiCol.Text);

		using (new ScopedColor(ImGuiCol.Button, new ImColor() { Value = new Vector4(0f, 1f, 0f, 1f) }))
		{
			Assert.AreEqual(new ImColor() { Value = new Vector4(0f, 1f, 0f, 1f) }.Value, StyleColor(ImGuiCol.Button));
		}

		Assert.AreEqual(originalButton, StyleColor(ImGuiCol.Button));

		// The derived text colour of a blue base happens to be white, the harness default, so
		// assert on Button, which takes the base colour directly.
		using (new ScopedThemeColor(new ImColor() { Value = new Vector4(0f, 0f, 1f, 1f) }, enabled: true))
		{
			Assert.AreEqual(new ImColor() { Value = new Vector4(0f, 0f, 1f, 1f) }.Value, StyleColor(ImGuiCol.Button));
		}

		Assert.AreEqual(originalButton, StyleColor(ImGuiCol.Button));

		ISemanticTheme theme = Theme.CreateAllThemeInstances()[0];
		using (new ScopedTheme(theme))
		{
		}
	}
}