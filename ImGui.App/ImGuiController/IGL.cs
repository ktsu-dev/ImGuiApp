// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.ImGuiController;

using System.Diagnostics.CodeAnalysis;
using ktsu.ImGui.App.Windowing;
using Hexa.NET.OpenGL;
using Color = System.Drawing.Color;

/// <summary>
/// Interface that abstracts OpenGL functionality for testing purposes.
/// </summary>
internal interface IGL : IDisposable
{
	/// <summary>
	/// Gets an integer parameter value.
	/// </summary>
	/// <param name="pname">The parameter name.</param>
	/// <param name="data">The output parameter value.</param>
	public void GetInteger(GLEnum pname, out int data);

	/// <summary>
	/// Gets a float parameter value.
	/// </summary>
	/// <param name="pname">The parameter name.</param>
	/// <returns>The parameter value.</returns>
	public float GetFloat(GLEnum pname);

	/// <summary>
	/// Enables a GL capability.
	/// </summary>
	/// <param name="cap">The capability to enable.</param>
	public void Enable(GLEnum cap);

	/// <summary>
	/// Disables a GL capability.
	/// </summary>
	/// <param name="cap">The capability to disable.</param>
	public void Disable(GLEnum cap);

	/// <summary>
	/// Sets the blend equation.
	/// </summary>
	/// <param name="mode">The blend equation mode.</param>
	public void BlendEquation(GLEnum mode);

	/// <summary>
	/// Sets the blend function parameters.
	/// </summary>
	public void BlendFuncSeparate(GLBlendingFactor srcRGB, GLBlendingFactor dstRGB, GLBlendingFactor srcAlpha, GLBlendingFactor dstAlpha);

	/// <summary>
	/// Sets the viewport dimensions.
	/// </summary>
	public void Viewport(Vector2D<int> size);

	/// <summary>
	/// Sets the clear color.
	/// </summary>
	public void ClearColor(Color color);

	/// <summary>
	/// Clears the specified buffer bits.
	/// </summary>
	public void Clear(uint mask);

	/// <summary>
	/// Binds a texture to the specified target.
	/// </summary>
	public void BindTexture(GLEnum target, uint texture);

	/// <summary>
	/// Deletes a texture.
	/// </summary>
	public void DeleteTexture(uint texture);

	/// <summary>
	/// Generates a new texture.
	/// </summary>
	public uint GenTexture();

	/// <summary>
	/// Sets a texture parameter.
	/// </summary>
	public void TexParameter(GLEnum target, GLEnum pname, int param);

	/// <summary>
	/// Sets a pixel storage mode.
	/// </summary>
	/// <param name="pname">The parameter to set.</param>
	/// <param name="param">The value to set it to.</param>
	public void PixelStore(GLEnum pname, int param);

	/// <summary>
	/// Reports any outstanding OpenGL error against a label.
	/// </summary>
	/// <param name="title">A label identifying the call being checked.</param>
	public void CheckError(string title);

	/// <summary>
	/// Specifies a two-dimensional texture image.
	/// </summary>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here.", Justification = "Required for native OpenGL interop; pointer is scoped to the call and not retained.")]
	[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters", Justification = "Mirrors the native OpenGL glTexImage2D signature; the parameter list is fixed by the GL API.")]
	public unsafe void TexImage2D(GLEnum target, int level, int internalformat, uint width, uint height, int border, GLEnum format, GLEnum type, void* pixels);

	/// <summary>
	/// Replaces a rectangular sub-region of an existing two-dimensional texture image.
	/// </summary>
	/// <remarks>
	/// Unlike <see cref="TexImage2D"/> this reuses the existing storage rather than reallocating it,
	/// which is what makes repeated uploads to a live texture cheap.
	/// </remarks>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here.", Justification = "Required for native OpenGL interop; pointer is scoped to the call and not retained.")]
	[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters", Justification = "Mirrors the native OpenGL glTexSubImage2D signature; the parameter list is fixed by the GL API.")]
	public unsafe void TexSubImage2D(GLEnum target, int level, int xoffset, int yoffset, uint width, uint height, GLEnum format, GLEnum type, void* pixels);
}
