// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests;

using ktsu.ImGui.App.ImGuiController;
using ktsu.ImGui.App.Windowing;
using Hexa.NET.OpenGL;
using Color = System.Drawing.Color;

/// <summary>
/// A mock GL implementation that delegates to TestGL.
/// </summary>
internal sealed unsafe class MockGL(TestGL testGL) : IGL
{
	private readonly TestGL _testGL = testGL ?? throw new ArgumentNullException(nameof(testGL));
	private bool _disposed;

	private void ThrowIfDisposed()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
	}

	public void GetInteger(GLEnum pname, out int data)
	{
		ThrowIfDisposed();
		_testGL.GetInteger(pname, out data);
	}

	public float GetFloat(GLEnum pname)
	{
		ThrowIfDisposed();
		return _testGL.GetFloat(pname);
	}

	public void Enable(GLEnum cap)
	{
		ThrowIfDisposed();
		_testGL.Enable(cap);
	}

	public void Disable(GLEnum cap)
	{
		ThrowIfDisposed();
		_testGL.Disable(cap);
	}

	public void BlendEquation(GLEnum mode)
	{
		ThrowIfDisposed();
		_testGL.BlendEquation(mode);
	}

	public void BlendFuncSeparate(GLBlendingFactor srcRGB, GLBlendingFactor dstRGB, GLBlendingFactor srcAlpha, GLBlendingFactor dstAlpha)
	{
		ThrowIfDisposed();
		_testGL.BlendFuncSeparate(srcRGB, dstRGB, srcAlpha, dstAlpha);
	}

	public void Viewport(Vector2D<int> size)
	{
		ThrowIfDisposed();
		_testGL.Viewport(size);
	}

	public void ClearColor(Color color)
	{
		ThrowIfDisposed();
		_testGL.ClearColor(color);
	}

	public void Clear(uint mask)
	{
		ThrowIfDisposed();
		_testGL.Clear(mask);
	}

	public void BindTexture(GLEnum target, uint texture)
	{
		ThrowIfDisposed();
		_testGL.BindTexture(target, texture);
	}

	public void DeleteTexture(uint texture)
	{
		ThrowIfDisposed();
		_testGL.DeleteTexture(texture);
	}

	public uint GenTexture()
	{
		ThrowIfDisposed();
		return _testGL.GenTexture();
	}

	public void TexParameter(GLEnum target, GLEnum pname, int param)
	{
		ThrowIfDisposed();
		_testGL.TexParameter(target, pname, param);
	}

	public void PixelStore(GLEnum pname, int param)
	{
		ThrowIfDisposed();
		_testGL.PixelStore(pname, param);
	}

	public void CheckError(string title)
	{
		ThrowIfDisposed();
		_testGL.CheckError(title);
	}

	public void TexImage2D(GLEnum target, int level, int internalformat, uint width, uint height, int border, GLEnum format, GLEnum type, void* pixels)
	{
		ThrowIfDisposed();
		_testGL.TexImage2D(target, level, internalformat, width, height, border, format, type, pixels);
	}

	public void TexSubImage2D(GLEnum target, int level, int xoffset, int yoffset, uint width, uint height, GLEnum format, GLEnum type, void* pixels)
	{
		ThrowIfDisposed();
		_testGL.TexSubImage2D(target, level, xoffset, yoffset, width, height, format, type, pixels);
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_testGL.Dispose();
			_disposed = true;
		}
	}
}
