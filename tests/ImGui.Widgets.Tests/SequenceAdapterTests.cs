// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Widgets.Tests;

using System.Collections.Generic;
using System.Text;

using ktsu.ImGui.Color;
using ktsu.Semantics.Color;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using HexaImGui = Hexa.NET.ImGui.ImGui;

/// <summary>
/// Drives the sequencer adapter the way Hexa's <c>ImSequencer</c> does. Upstream calls
/// <c>Get</c> with three different subsets of its out-parameters set to null; a guard that
/// regresses writes through null, which is a native crash rather than a test failure, so each
/// combination is pinned here. The label tests cover the multi-byte and buffer-growth paths that
/// the ASCII-only UI tests never reach.
/// </summary>
[TestClass]
public sealed unsafe class SequenceAdapterTests
{
	private const int TypeSentinel = -12345;
	private const uint ColorSentinel = 0xDEADBEEF;

	private static readonly Srgb ItemColor = new(0.25f, 0.5f, 0.75f);

	[TestMethod]
	public void Get_TypeOnly_WritesTypeAndLeavesRangesUntouched()
	{
		// ImSequencer.cs:362 — Get(i, null, null, &type, null)
		StubSource source = new([(10, 20, 3), (30, 40, 7)]);
		ImGuiWidgets.SequenceRange[] buffer = Buffer(source);
		ImGuiWidgets.SequenceAdapter adapter = new(source);
		int type = TypeSentinel;

		fixed (ImGuiWidgets.SequenceRange* pinned = buffer)
		{
			adapter.Bind(pinned, source.ItemCount);
			adapter.Get(1, null, null, &type, null);
			adapter.Unbind();
		}

		Assert.AreEqual(7, type);
		Assert.AreEqual(30, buffer[1].Start);
		Assert.AreEqual(40, buffer[1].End);
	}

	[TestMethod]
	public void Get_StartEndAndColor_PointsIntoBufferAndLeavesTypeUnwritten()
	{
		// ImSequencer.cs:431 — Get(i, &start, &end, null, &color)
		StubSource source = new([(10, 20, 3), (30, 40, 7)]);
		ImGuiWidgets.SequenceRange[] buffer = Buffer(source);
		ImGuiWidgets.SequenceAdapter adapter = new(source);
		int* start = null;
		int* end = null;
		uint color = ColorSentinel;
		uint expectedColor;

		// The color conversion reads the current style, as it does inside a real frame, so it needs a context.
		Hexa.NET.ImGui.ImGuiContextPtr context = HexaImGui.CreateContext();
		try
		{
			expectedColor = ItemColor.ToImGuiU32();

			fixed (ImGuiWidgets.SequenceRange* pinned = buffer)
			{
				adapter.Bind(pinned, source.ItemCount);
				adapter.Get(1, &start, &end, null, &color);

				Assert.IsTrue(start == &pinned[1].Start, "start should point at the entry's Start");
				Assert.IsTrue(end == &pinned[1].End, "end should point at the entry's End");
				Assert.AreEqual(30, *start);
				Assert.AreEqual(40, *end);
				adapter.Unbind();
			}
		}
		finally
		{
			HexaImGui.DestroyContext(context);
		}

		Assert.AreEqual(expectedColor, color);
	}

	[TestMethod]
	public void Get_DragPathStartAndEndOnly_PointsIntoBufferSoEditsLand()
	{
		// ImSequencer.cs:531 — Get(MovingEntry, &start, &end, null, null)
		StubSource source = new([(10, 20, 3), (30, 40, 7)]);
		ImGuiWidgets.SequenceRange[] buffer = Buffer(source);
		source.GetItemCalls = 0;
		ImGuiWidgets.SequenceAdapter adapter = new(source);
		int* start = null;
		int* end = null;

		fixed (ImGuiWidgets.SequenceRange* pinned = buffer)
		{
			adapter.Bind(pinned, source.ItemCount);
			adapter.Get(0, &start, &end, null, null);
			*start = 11;
			*end = 22;
			adapter.Unbind();
		}

		Assert.AreEqual(11, buffer[0].Start);
		Assert.AreEqual(22, buffer[0].End);
		Assert.AreEqual(0, source.GetItemCalls, "the drag path asks for no type or color, so the source should not be read");
	}

	[TestMethod]
	public void Get_DragPathOutOfRangeIndex_RedirectsToZeroedScratchSlot()
	{
		StubSource source = new([(10, 20, 3), (30, 40, 7)]);
		ImGuiWidgets.SequenceRange[] buffer = Buffer(source);
		buffer[2] = new() { Start = 99, End = 99 };
		ImGuiWidgets.SequenceAdapter adapter = new(source);
		int* start = null;
		int* end = null;
		int type = TypeSentinel;
		uint color = ColorSentinel;

		fixed (ImGuiWidgets.SequenceRange* pinned = buffer)
		{
			adapter.Bind(pinned, source.ItemCount);
			adapter.Get(5, &start, &end, &type, &color);

			Assert.IsTrue(start == &pinned[2].Start, "an out-of-range start should land in the scratch slot");
			Assert.IsTrue(end == &pinned[2].End, "an out-of-range end should land in the scratch slot");
			Assert.AreEqual(0, *start);
			Assert.AreEqual(0, *end);
			adapter.Unbind();
		}

		Assert.AreEqual(TypeSentinel, type);
		Assert.AreEqual(ColorSentinel, color);
		Assert.AreEqual(10, buffer[0].Start);
		Assert.AreEqual(40, buffer[1].End);
	}

	[TestMethod]
	public void Get_Unbound_WritesNothing()
	{
		StubSource source = new([(10, 20, 3)]);
		ImGuiWidgets.SequenceAdapter adapter = new(source);
		int* start = null;
		int* end = null;
		int type = TypeSentinel;
		uint color = ColorSentinel;

		adapter.Get(0, &start, &end, &type, &color);

		Assert.AreEqual(nint.Zero, (nint)start);
		Assert.AreEqual(nint.Zero, (nint)end);
		Assert.AreEqual(TypeSentinel, type);
		Assert.AreEqual(ColorSentinel, color);
	}

	[TestMethod]
	[DataRow("Überblick")]
	[DataRow("日本")]
	[DataRow("")]
	public void GetItemLabel_EncodesUtf8WithTerminator(string label)
	{
		StubSource source = new([(10, 20, 0)]) { Labels = [label] };
		ImGuiWidgets.SequenceAdapter adapter = new(source);

		byte[] actual = adapter.GetItemLabel(0).ToArray();

		CollectionAssert.AreEqual(Terminated(label), actual);
	}

	[TestMethod]
	public void GetItemLabel_LongerLabelAfterShorter_GrowsBufferAndStaysTerminated()
	{
		// The adapter starts with a 128-byte buffer; 100 three-byte characters need 301 bytes.
		string longLabel = new('日', 100);
		StubSource source = new([(10, 20, 0), (30, 40, 0), (50, 60, 0)]) { Labels = ["Intro", longLabel, "Ü"] };
		ImGuiWidgets.SequenceAdapter adapter = new(source);

		byte[] first = adapter.GetItemLabel(0).ToArray();
		byte[] grown = adapter.GetItemLabel(1).ToArray();
		byte[] afterGrowth = adapter.GetItemLabel(2).ToArray();

		CollectionAssert.AreEqual(Terminated("Intro"), first);
		CollectionAssert.AreEqual(Terminated(longLabel), grown);
		CollectionAssert.AreEqual(Terminated("Ü"), afterGrowth, "a shorter label after growth must not carry the longer label's bytes");
	}

	[TestMethod]
	public void GetItemTypeName_EncodesUtf8WithTerminator()
	{
		StubSource source = new([(10, 20, 0)]) { TypeNames = ["Größe", "音"] };
		ImGuiWidgets.SequenceAdapter adapter = new(source);

		CollectionAssert.AreEqual(Terminated("Größe"), adapter.GetItemTypeName(0).ToArray());
		CollectionAssert.AreEqual(Terminated("音"), adapter.GetItemTypeName(1).ToArray());
	}

	private static byte[] Terminated(string value) => [.. Encoding.UTF8.GetBytes(value), 0];

	/// <summary>Builds a range buffer with one scratch slot past the real entries, as Sequencer does.</summary>
	private static ImGuiWidgets.SequenceRange[] Buffer(StubSource source)
	{
		ImGuiWidgets.SequenceRange[] buffer = new ImGuiWidgets.SequenceRange[source.ItemCount + 1];
		ImGuiWidgets.FillRanges(source, buffer.AsSpan(0, source.ItemCount));
		return buffer;
	}

	private sealed class StubSource(IReadOnlyList<(int Start, int End, int Type)> items) : ImGuiWidgets.SequenceSource
	{
		public IReadOnlyList<string> Labels { get; init; } = [];

		public IReadOnlyList<string> TypeNames { get; init; } = [];

		public int GetItemCalls { get; set; }

		public override int FrameMin => 0;

		public override int FrameMax => 100;

		public override int ItemCount => items.Count;

		public override IReadOnlyList<string> ItemTypeNames => TypeNames;

		public override SequenceItem GetItem(int index)
		{
			GetItemCalls++;
			return new(items[index].Start, items[index].End, items[index].Type, ItemColor);
		}

		public override string GetItemLabel(int index) => Labels[index];

		public override void SetItemRange(int index, int start, int end)
		{
		}
	}
}
