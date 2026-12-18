// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.ImGuiController;

using System.Diagnostics.CodeAnalysis;

using Hexa.NET.OpenGL;

using ktsu.ImGui.App.Windowing;

using Color = System.Drawing.Color;

/// <summary>
/// Wrapper class that implements IGL by delegating to a real GL instance.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "One-line forwards to a live OpenGL context, which unit tests do not have. Every decision is in the code that calls IGL, which is covered against stand-ins for this seam.")]
internal sealed class GLWrapper(GL gl) : IGL
{
	internal bool _disposed;

	/// <summary>
	/// Gets the underlying GL instance.
	/// </summary>
	public GL UnderlyingGL { get; } = Ensure.NotNull(gl);

	/// <inheritdoc/>
	public void GetInteger(GLEnum pname, out int data)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.GetIntegerv((GLGetPName)pname, out data);
	}

	/// <inheritdoc/>
	public float GetFloat(GLEnum pname)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.GetFloatv((GLGetPName)pname, out float data);
		return data;
	}

	/// <inheritdoc/>
	public void Enable(GLEnum cap)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.Enable((GLEnableCap)cap);
	}

	/// <inheritdoc/>
	public void Disable(GLEnum cap)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.Disable((GLEnableCap)cap);
	}

	/// <inheritdoc/>
	public void BlendEquation(GLEnum mode)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.BlendEquation((GLBlendEquationModeEXT)mode);
	}

	/// <inheritdoc/>
	public void BlendFuncSeparate(GLBlendingFactor srcRGB, GLBlendingFactor dstRGB, GLBlendingFactor srcAlpha, GLBlendingFactor dstAlpha)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.BlendFuncSeparate(srcRGB, dstRGB, srcAlpha, dstAlpha);
	}

	/// <inheritdoc/>
	public void Viewport(Vector2D<int> size)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.Viewport(0, 0, size.X, size.Y);
	}

	/// <inheritdoc/>
	public void ClearColor(Color color)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.ClearColor(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f);
	}

	/// <inheritdoc/>
	public void Clear(uint mask)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.Clear((GLClearBufferMask)mask);
	}

	/// <inheritdoc/>
	public void BindTexture(GLEnum target, uint texture)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.BindTexture((GLTextureTarget)target, texture);
	}

	/// <inheritdoc/>
	public void DeleteTexture(uint texture)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.DeleteTexture(texture);
	}

	/// <inheritdoc/>
	public uint GenTexture()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		return UnderlyingGL.GenTexture();
	}

	/// <inheritdoc/>
	public void TexParameter(GLEnum target, GLEnum pname, int param)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.TexParameteri((GLTextureTarget)target, (GLTextureParameterName)pname, param);
	}

	/// <inheritdoc/>
	public void PixelStore(GLEnum pname, int param)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.PixelStorei((GLPixelStoreParameter)pname, param);
	}

	/// <inheritdoc/>
	public void CheckError(string title)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.CheckGlError(title);
	}

	/// <inheritdoc/>
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here.", Justification = "Required for native ImGui/OpenGL interop; pointer is scoped to the call and not retained.")]
	public unsafe void TexImage2D(GLEnum target, int level, int internalformat, uint width, uint height, int border, GLEnum format, GLEnum type, void* pixels)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.TexImage2D((GLTextureTarget)target, level, (GLInternalFormat)internalformat, (int)width, (int)height, border, (GLPixelFormat)format, (GLPixelType)type, pixels);
	}

	/// <inheritdoc/>
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here.", Justification = "Required for native ImGui/OpenGL interop; pointer is scoped to the call and not retained.")]
	public unsafe void TexSubImage2D(GLEnum target, int level, int xoffset, int yoffset, uint width, uint height, GLEnum format, GLEnum type, void* pixels)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		UnderlyingGL.TexSubImage2D((GLTextureTarget)target, level, xoffset, yoffset, (int)width, (int)height, (GLPixelFormat)format, (GLPixelType)type, pixels);
	}

	/// <inheritdoc/>
	public void Dispose()
	{
		if (!_disposed)
		{
			UnderlyingGL.Dispose();
			_disposed = true;
		}
	}
}
