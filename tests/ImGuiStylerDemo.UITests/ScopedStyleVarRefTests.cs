// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.examples.ImGuiStylerDemo.UITests;

using System;
using System.Numerics;

using Hexa.NET.ImGui;

using ktsu.ImGui.App;
using ktsu.ImGui.App.Testing;
using ktsu.ImGui.App.Testing.Support;
using ktsu.ImGui.Styler;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Covers the allocation-free <c>ScopedStyleVar.Push</c> / <see cref="ScopedStyleVarRef"/>
/// path added for #816: the scope must change the style while alive, restore it on dispose,
/// do nothing when disabled, nest correctly, and never allocate on the managed heap.
/// The class-based <see cref="ScopedStyleVar"/> constructors are exercised alongside to
/// prove the original API still behaves.
/// </summary>
[TestClass]
public sealed class ScopedStyleVarRefTests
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
				Title = nameof(ScopedStyleVarRefTests),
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

	[TestMethod]
	public void PushScalar_ChangesTheStyleInsideTheScopeAndRestoresItOnDispose()
	{
		float original = ImGui.GetStyle().FrameRounding;

		using (ScopedStyleVar.Push(ImGuiStyleVar.FrameRounding, 7f))
		{
			Assert.AreEqual(7f, ImGui.GetStyle().FrameRounding);
		}

		Assert.AreEqual(original, ImGui.GetStyle().FrameRounding);
	}

	[TestMethod]
	public void PushVector_ChangesTheStyleInsideTheScopeAndRestoresItOnDispose()
	{
		Vector2 original = ImGui.GetStyle().ItemSpacing;

		using (ScopedStyleVar.Push(ImGuiStyleVar.ItemSpacing, new Vector2(11f, 13f)))
		{
			Assert.AreEqual(new Vector2(11f, 13f), ImGui.GetStyle().ItemSpacing);
		}

		Assert.AreEqual(original, ImGui.GetStyle().ItemSpacing);
	}

	[TestMethod]
	public void PushDisabled_LeavesTheStyleUntouched()
	{
		float original = ImGui.GetStyle().FrameRounding;
		Vector2 originalVector = ImGui.GetStyle().ItemSpacing;

		using (ScopedStyleVar.Push(ImGuiStyleVar.FrameRounding, 7f, enabled: false))
		{
			Assert.AreEqual(original, ImGui.GetStyle().FrameRounding);
		}

		using (ScopedStyleVar.Push(ImGuiStyleVar.ItemSpacing, new Vector2(11f, 13f), enabled: false))
		{
			Assert.AreEqual(originalVector, ImGui.GetStyle().ItemSpacing);
		}

		Assert.AreEqual(original, ImGui.GetStyle().FrameRounding);
		Assert.AreEqual(originalVector, ImGui.GetStyle().ItemSpacing);
	}

	[TestMethod]
	public void NestedScopes_RestoreInOrder()
	{
		float original = ImGui.GetStyle().FrameRounding;

		using (ScopedStyleVar.Push(ImGuiStyleVar.FrameRounding, 7f))
		{
			using (ScopedStyleVar.Push(ImGuiStyleVar.FrameRounding, 9f))
			{
				Assert.AreEqual(9f, ImGui.GetStyle().FrameRounding);
			}

			Assert.AreEqual(7f, ImGui.GetStyle().FrameRounding);
		}

		Assert.AreEqual(original, ImGui.GetStyle().FrameRounding);
	}

	[TestMethod]
	public void Push_DoesNotAllocateOnTheManagedHeap()
	{
		const int iterations = 10_000;

		// Warm up so any one-time JIT or thread-initialisation work is not counted.
		for (int i = 0; i < iterations; i++)
		{
			using (ScopedStyleVar.Push(ImGuiStyleVar.FrameRounding, 7f))
			{
			}
		}

		long before = GC.GetAllocatedBytesForCurrentThread();
		for (int i = 0; i < iterations; i++)
		{
			using (ScopedStyleVar.Push(ImGuiStyleVar.FrameRounding, 7f))
			{
			}
		}

		long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

		// The issue #816 benchmark measured 32 B per scope for the class-based API, which would be
		// ~320 KB over 10,000 scopes. A per-scope allocation must fail this; a small constant for
		// one-time runtime work does not.
		Assert.IsTrue(allocated <= 1_024, $"ScopedStyleVar.Push allocated {allocated} bytes across {iterations} scopes; it must not allocate per scope (#816).");

		long classBefore = GC.GetAllocatedBytesForCurrentThread();
		for (int i = 0; i < iterations; i++)
		{
			using (new ScopedStyleVar(ImGuiStyleVar.FrameRounding, 7f))
			{
			}
		}

		long classAllocated = GC.GetAllocatedBytesForCurrentThread() - classBefore;
		Assert.IsTrue(classAllocated > allocated, $"The class-based ScopedStyleVar allocated {classAllocated} bytes against {allocated} for the ref struct; the allocation-free path (#816) should allocate less.");
	}

	[TestMethod]
	public void ClassConstructor_StillWorks()
	{
		float original = ImGui.GetStyle().FrameRounding;

		using (new ScopedStyleVar(ImGuiStyleVar.FrameRounding, 3f))
		{
			Assert.AreEqual(3f, ImGui.GetStyle().FrameRounding);
		}

		Assert.AreEqual(original, ImGui.GetStyle().FrameRounding);

		Vector2 originalVector = ImGui.GetStyle().ItemSpacing;

		using (new ScopedStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(5f, 6f)))
		{
			Assert.AreEqual(new Vector2(5f, 6f), ImGui.GetStyle().ItemSpacing);
		}

		Assert.AreEqual(originalVector, ImGui.GetStyle().ItemSpacing);
	}
}
