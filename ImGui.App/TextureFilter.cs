// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App;

/// <summary>How a texture looks when it is drawn at a size other than its own.</summary>
public enum TextureFilter
{
	/// <summary>Neighboring pixels blend into each other, which suits photographs, renders and text. The default.</summary>
	Smooth,

	/// <summary>
	/// Enlarged pixels stay sharp squares. Drawn smaller than its own size the texture is still
	/// smoothed, because skipping pixels would break the picture up.
	/// </summary>
	/// <remarks>Enlarge by a whole number to give every pixel the same size on screen.</remarks>
	PixelArt,
}
