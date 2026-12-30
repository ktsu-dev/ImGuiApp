// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App;

using System.Numerics;

/// <summary>
/// Files dropped onto the window from the file manager.
/// </summary>
public static partial class ImGuiApp
{
	/// <summary>
	/// Forwards the window's file-drop event to <see cref="ImGuiAppConfig.OnFilesDropped"/>.
	/// </summary>
	internal static void SetupWindowFileDropHandler() =>
		window!.FileDrop += (paths, position) => DeliverDroppedFiles(paths, DropPosition(position));

	/// <summary>
	/// Hands dropped paths to the application, skipping a drop that carried nothing.
	/// </summary>
	/// <param name="paths">The paths the windowing backend reported.</param>
	/// <param name="position">Where the files were dropped, in ImGui's screen coordinates.</param>
	internal static void DeliverDroppedFiles(string[]? paths, Vector2 position)
	{
		if (paths is null || paths.Length == 0 || Config.OnFilesDropped is null)
		{
			return;
		}

		// A drop is the user doing something, so a throttled application should wake for it.
		OnUserInput();
		Config.OnFilesDropped(paths, position);
	}

	/// <summary>
	/// Converts where the drop landed, as the window reports it, to ImGui's coordinates.
	/// </summary>
	/// <remarks>
	/// The position comes from the drop event itself, not from the mouse. The SDL3 mouse position
	/// is the last move event's, and the window receives no move events while another application
	/// owns the drag, so it would name where the pointer last moved inside the window instead.
	/// </remarks>
	/// <param name="windowPosition">The drop position in window coordinates.</param>
	/// <returns>The drop position in framebuffer pixels.</returns>
	internal static Vector2 DropPosition(Vector2 windowPosition) => windowPosition * WindowToFramebufferScale;
}
