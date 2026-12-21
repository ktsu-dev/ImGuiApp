// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests;

using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

using Hexa.NET.ImGui;

using ktsu.ImGui.App.ImGuiController;
using ktsu.ImGui.App.Testing;
using ktsu.ImGui.App.Windowing;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using Moq;

/// <summary>
/// Covers the desktop controller's typed-character queue: SDL raises typed text one UTF-16 unit at
/// a time, and a character outside the BMP must still reach ImGui as one codepoint
/// (ktsu-dev/ImGuiApp#802).
/// </summary>
[TestClass]
public sealed class TypedCharacterQueueTests
{
	[TestInitialize]
	public void Setup() => ImGuiApp.Reset();

	[TestCleanup]
	public void Cleanup() => ImGuiApp.Reset();

	/// <summary>
	/// Builds a controller with only its input state, which is all <see cref="ImGuiController.UpdateImGuiInput"/>
	/// reads; the GL constructor needs a real context.
	/// </summary>
	private static ImGuiController InputOnlyController()
	{
		ImGuiController controller = (ImGuiController)RuntimeHelpers.GetUninitializedObject(typeof(ImGuiController));
		typeof(ImGuiController)
			.GetField(nameof(ImGuiController._pressedChars), BindingFlags.Instance | BindingFlags.NonPublic)!
			.SetValue(controller, new List<char>());
		controller._input = new Mock<IInputContext>().Object;
		controller._keyboard = new Mock<IKeyboard>().Object;
		return controller;
	}

	[TestMethod]
	[DataRow("\U0001F600", 0x1F600u, DisplayName = "emoji")]
	[DataRow("\u00E9", 0xE9u, DisplayName = "accented letter")]
	public void ATypedCharacter_ReachesImGuiAsOneCodepoint(string character, uint expected)
	{
		ImGuiController controller = InputOnlyController();
		List<uint> queued = [];
		int frame = 0;

		using ImGuiAppHarness harness = ImGuiAppHarness.Start(
			new ImGuiAppConfig
			{
				OnRender = _ =>
				{
					frame++;
					if (frame == 1)
					{
						foreach (char unit in character)
						{
							controller.OnKeyChar(controller._keyboard!, unit);
						}

						controller.UpdateImGuiInput();
					}
					else if (frame == 2)
					{
						ImGuiIOPtr io = ImGui.GetIO();
						for (int i = 0; i < io.InputQueueCharacters.Size; i++)
						{
							queued.Add(io.InputQueueCharacters[i]);
						}
					}
				},
			},
			new HarnessOptions { Width = 300, Height = 200 });

		harness.Step(2);

		CollectionAssert.AreEqual(new[] { expected }, queued);
		Assert.IsEmpty(controller._pressedChars, "The queue is drained once handed to ImGui.");
	}
}
