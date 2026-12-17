// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.ImGuiController;

using System;
using System.Diagnostics.CodeAnalysis;

using Hexa.NET.OpenGL;

/// <summary>
/// Specifies the texture coordinate axes for texture wrapping.
/// </summary>
public enum TextureCoordinate
{
	/// <summary>
	/// No texture coordinate.
	/// </summary>
	None = 0,

	/// <summary>
	/// The S coordinate (corresponds to the x-axis in texture space).
	/// </summary>
	S = (int)GLTextureParameterName.WrapS,

	/// <summary>
	/// The T coordinate (corresponds to the y-axis in texture space).
	/// </summary>
	T = (int)GLTextureParameterName.WrapT,

	/// <summary>
	/// The R coordinate (corresponds to the z-axis in texture space).
	/// </summary>
	R = (int)GLTextureParameterName.WrapR
}

[ExcludeFromCodeCoverage(Justification = "Creates and fills a texture on a live OpenGL context, which unit tests do not have. Only GLRendererWrapper, which is excluded for the same reason, creates one.")]
internal sealed class Texture : IDisposable
{
	public const GLSizedInternalFormat Srgb8Alpha8 = (GLSizedInternalFormat)GLEnum.Srgb8Alpha8;
	public const GLSizedInternalFormat Rgb32F = (GLSizedInternalFormat)GLEnum.Rgb32F;

	public const GLEnum MaxTextureMaxAnisotropy = (GLEnum)0x84FF;

	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "MaxAniso is a lazily-initialized cache of a GPU capability query; it requires a GL context and cannot be readonly.")]
	public static float? MaxAniso;
	internal readonly GL _gl;
	public readonly uint GlTexture;
	public readonly uint Width, Height;
	public readonly uint MipmapLevels;
	public readonly GLSizedInternalFormat InternalFormat;
	internal bool _disposed;

	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for OpenGL texture upload via native pointer; pointer comes from caller-owned memory and is not retained.")]
	[SuppressMessage("Major Code Smell", "S3010:Static fields should not be updated in constructors", Justification = "MaxAniso is a one-time GPU capability cache that requires an active GL context; static initialization is not possible.")]
	public unsafe Texture(GL gl, int width, int height, IntPtr data, bool generateMipmaps = false, bool srgb = false, GLPixelFormat pxFormat = GLPixelFormat.Bgra)
	{
		_gl = gl;
		if (MaxAniso is null)
		{
			gl.GetFloatv((GLGetPName)MaxTextureMaxAnisotropy, out float maxAniso);
			MaxAniso = maxAniso;
		}

		Width = (uint)width;
		Height = (uint)height;
		InternalFormat = srgb ? Srgb8Alpha8 : GLSizedInternalFormat.Rgba8;
		MipmapLevels = (uint)(!generateMipmaps ? 1 : (int)Math.Floor(Math.Log(Math.Max(Width, Height), 2)));

		GlTexture = _gl.GenTexture();
		Bind();

		_gl.TexStorage2D(GLTextureTarget.Texture2D, (int)MipmapLevels, InternalFormat, (int)Width, (int)Height);
		_gl.TexSubImage2D(GLTextureTarget.Texture2D, 0, 0, 0, (int)Width, (int)Height, pxFormat, GLPixelType.UnsignedByte, (void*)data);

		if (generateMipmaps)
		{
			_gl.GenerateTextureMipmap(GlTexture);
		}

		SetWrap(TextureCoordinate.S, GLTextureWrapMode.ClampToEdge);
		SetWrap(TextureCoordinate.T, GLTextureWrapMode.ClampToEdge);

		// Set default filtering to prevent sampling artifacts
		if (generateMipmaps)
		{
			SetMinFilter(GLTextureMinFilter.LinearMipmapLinear);
			SetMagFilter(GLTextureMagFilter.Linear);
		}
		else
		{
			SetMinFilter(GLTextureMinFilter.Nearest);
			SetMagFilter(GLTextureMagFilter.Nearest);
		}

		_gl.TexParameteri(GLTextureTarget.Texture2D, GLTextureParameterName.MaxLevel, (int)MipmapLevels - 1);
	}

	public void Bind() => _gl.BindTexture(GLTextureTarget.Texture2D, GlTexture);

	public void SetMinFilter(GLTextureMinFilter filter) => _gl.TexParameteri(GLTextureTarget.Texture2D, GLTextureParameterName.MinFilter, (int)filter);

	public void SetMagFilter(GLTextureMagFilter filter) => _gl.TexParameteri(GLTextureTarget.Texture2D, GLTextureParameterName.MagFilter, (int)filter);

	public void SetAnisotropy(float level)
	{
		const GLTextureParameterName textureMaxAnisotropy = (GLTextureParameterName)0x84FE;
		_gl.TexParameterf(GLTextureTarget.Texture2D, textureMaxAnisotropy, Util.Clamp(level, 1, MaxAniso.GetValueOrDefault()));
	}

	public void SetLod(int @base, int min, int max)
	{
		_gl.TexParameteri(GLTextureTarget.Texture2D, GLTextureParameterName.LodBias, @base);
		_gl.TexParameteri(GLTextureTarget.Texture2D, GLTextureParameterName.MinLod, min);
		_gl.TexParameteri(GLTextureTarget.Texture2D, GLTextureParameterName.MaxLod, max);
	}

	public void SetWrap(TextureCoordinate coord, GLTextureWrapMode mode) => _gl.TexParameteri(GLTextureTarget.Texture2D, (GLTextureParameterName)coord, (int)mode);

	public void Dispose()
	{
		Dispose(true);
		GC.SuppressFinalize(this);
	}

	/// <summary>
	/// Protected implementation of Dispose pattern.
	/// </summary>
	/// <param name="disposing">true if disposing managed resources, false if called from finalizer</param>
	private void Dispose(bool disposing)
	{
		if (_disposed)
		{
			return;
		}

		if (disposing)
		{
			// Dispose managed resources
			_gl.DeleteTexture(GlTexture);
		}

		// Mark as disposed
		_disposed = true;
	}
}
