// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.ImGuiController;

using System;
using System.Diagnostics.CodeAnalysis;

using Hexa.NET.OpenGL;

/// <summary>
/// Carries <see cref="IGL3D"/> calls to a real OpenGL context.
/// </summary>
/// <param name="gl">The context. Not owned: the application creates and disposes it.</param>
[ExcludeFromCodeCoverage(Justification = "One-line forwards to a live OpenGL context, which unit tests do not have. Every decision is in GLRenderer3D, which is covered against a stand-in for this seam.")]
internal sealed class GL3DWrapper(GL gl) : IGL3D
{
	private readonly GL gl = gl;

	public int GetInteger(GLEnum pname)
	{
		gl.GetIntegerv((GLGetPName)pname, out int data);
		return data;
	}

	public void GetInteger(GLEnum pname, Span<int> data) => gl.GetIntegerv((GLGetPName)pname, data);

	public void GetFloat(GLEnum pname, Span<float> data) => gl.GetFloatv((GLGetPName)pname, data);

	public bool IsEnabled(GLEnum cap) => gl.IsEnabled((GLEnableCap)cap);

	public void Enable(GLEnum cap) => gl.Enable((GLEnableCap)cap);

	public void Disable(GLEnum cap) => gl.Disable((GLEnableCap)cap);

	public uint GenTexture() => gl.GenTexture();

	public void BindTexture(GLEnum target, uint texture) => gl.BindTexture((GLTextureTarget)target, texture);

	public void TexParameter(GLEnum target, GLEnum pname, int param) => gl.TexParameteri((GLTextureTarget)target, (GLTextureParameterName)pname, param);

	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "A null pixel pointer asks OpenGL to allocate without uploading; nothing is read through it.")]
	public unsafe void TexImage2DEmpty(GLEnum target, GLEnum internalFormat, int width, int height) =>
		gl.TexImage2D((GLTextureTarget)target, 0, (GLInternalFormat)internalFormat, width, height, 0, GLPixelFormat.Rgba, GLPixelType.UnsignedByte, null);

	public void DeleteTexture(uint texture) => gl.DeleteTexture(texture);

	public void ActiveTexture(GLEnum unit) => gl.ActiveTexture((GLTextureUnit)unit);

	public void BindSampler(uint unit, uint sampler) => gl.BindSampler(unit, sampler);

	public uint GenFramebuffer() => gl.GenFramebuffer();

	public void BindFramebuffer(GLEnum target, uint framebuffer) => gl.BindFramebuffer((GLFramebufferTarget)target, framebuffer);

	public void FramebufferTexture2D(GLEnum target, GLEnum attachment, GLEnum textureTarget, uint texture) =>
		gl.FramebufferTexture2D((GLFramebufferTarget)target, (GLFramebufferAttachment)attachment, (GLTextureTarget)textureTarget, texture, 0);

	public void FramebufferRenderbuffer(GLEnum target, GLEnum attachment, uint renderbuffer) =>
		gl.FramebufferRenderbuffer((GLFramebufferTarget)target, (GLFramebufferAttachment)attachment, GLRenderbufferTarget.Renderbuffer, renderbuffer);

	public GLEnum CheckFramebufferStatus(GLEnum target) => gl.CheckFramebufferStatus((GLFramebufferTarget)target);

	public void DeleteFramebuffer(uint framebuffer) => gl.DeleteFramebuffer(framebuffer);

	public uint GenRenderbuffer() => gl.GenRenderbuffer();

	public void BindRenderbuffer(uint renderbuffer) => gl.BindRenderbuffer(GLRenderbufferTarget.Renderbuffer, renderbuffer);

	public void RenderbufferStorage(GLEnum internalFormat, int width, int height) =>
		gl.RenderbufferStorage(GLRenderbufferTarget.Renderbuffer, (GLInternalFormat)internalFormat, width, height);

	public void DeleteRenderbuffer(uint renderbuffer) => gl.DeleteRenderbuffer(renderbuffer);

	public void Viewport(int x, int y, int width, int height) => gl.Viewport(x, y, width, height);

	public void ClearColor(float red, float green, float blue, float alpha) => gl.ClearColor(red, green, blue, alpha);

	public void ClearDepth(float depth) => gl.ClearDepth(depth);

	public void Clear(GLClearBufferMask mask) => gl.Clear(mask);

	public void DepthMask(bool write) => gl.DepthMask(write);

	public void DepthFunc(GLEnum func) => gl.DepthFunc((GLDepthFunction)func);

	public void CullFace(GLEnum mode) => gl.CullFace((GLTriangleFace)mode);

	public void FrontFace(GLEnum mode) => gl.FrontFace((GLFrontFaceDirection)mode);

	public void BlendEquationSeparate(GLEnum modeRgb, GLEnum modeAlpha) => gl.BlendEquationSeparate((GLBlendEquationModeEXT)modeRgb, (GLBlendEquationModeEXT)modeAlpha);

	public void BlendFuncSeparate(GLBlendingFactor srcRgb, GLBlendingFactor dstRgb, GLBlendingFactor srcAlpha, GLBlendingFactor dstAlpha) =>
		gl.BlendFuncSeparate(srcRgb, dstRgb, srcAlpha, dstAlpha);

	public uint CreateProgram(string vertexSource, string fragmentSource)
	{
		uint vertex = CompileShader(GLShaderType.VertexShader, vertexSource);
		uint fragment = CompileShader(GLShaderType.FragmentShader, fragmentSource);

		uint program = gl.CreateProgram();
		gl.AttachShader(program, vertex);
		gl.AttachShader(program, fragment);
		gl.LinkProgram(program);
		gl.DetachShader(program, vertex);
		gl.DetachShader(program, fragment);
		gl.DeleteShader(vertex);
		gl.DeleteShader(fragment);

		gl.GetProgramiv(program, GLProgramPropertyARB.LinkStatus, out int linked);
		if (linked == 0)
		{
			string log = gl.GetProgramInfoLog(program);
			gl.DeleteProgram(program);
			throw new InvalidOperationException($"The 3D program did not link: {log}");
		}

		return program;
	}

	public int GetUniformLocation(uint program, string name) => gl.GetUniformLocation(program, name);

	public void UseProgram(uint program) => gl.UseProgram(program);

	public void DeleteProgram(uint program) => gl.DeleteProgram(program);

	public void Uniform1(int location, int value) => gl.Uniform1i(location, value);

	public void Uniform1(int location, float value) => gl.Uniform1f(location, value);

	public void Uniform3(int location, float x, float y, float z) => gl.Uniform3f(location, x, y, z);

	public void Uniform4(int location, float x, float y, float z, float w) => gl.Uniform4f(location, x, y, z, w);

	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "The span is pinned for the duration of the upload, which copies it.")]
	public unsafe void TexImage3D(GLEnum target, GLEnum internalFormat, int width, int height, int depth, GLEnum format, GLEnum type, ReadOnlySpan<byte> data)
	{
		fixed (byte* pixels = data)
		{
			gl.TexImage3D((GLTextureTarget)target, 0, (GLInternalFormat)internalFormat, width, height, depth, 0, (GLPixelFormat)format, (GLPixelType)type, pixels);
		}
	}

	public void PixelStore(GLEnum pname, int param) => gl.PixelStorei((GLPixelStoreParameter)pname, param);

	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "The matrix is pinned for the upload only and the pointer is not retained.")]
	public unsafe void UniformMatrix4(int location, ReadOnlySpan<float> value)
	{
		fixed (float* values = value)
		{
			gl.UniformMatrix4fv(location, 1, false, values);
		}
	}

	public uint GenBuffer() => gl.GenBuffer();

	public void BindBuffer(GLEnum target, uint buffer) => gl.BindBuffer((GLBufferTargetARB)target, buffer);

	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "The data is pinned for the upload only and the pointer is not retained.")]
	public unsafe void BufferData(GLEnum target, ReadOnlySpan<byte> data)
	{
		fixed (byte* bytes = data)
		{
			gl.BufferData((GLBufferTargetARB)target, data.Length, bytes, GLBufferUsageARB.StreamDraw);
		}
	}

	public void DeleteBuffer(uint buffer) => gl.DeleteBuffer(buffer);

	public uint GenVertexArray() => gl.GenVertexArray();

	public void BindVertexArray(uint vertexArray) => gl.BindVertexArray(vertexArray);

	public void DeleteVertexArray(uint vertexArray) => gl.DeleteVertexArray(vertexArray);

	public void EnableVertexAttribArray(uint index) => gl.EnableVertexAttribArray(index);

	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "OpenGL takes a byte offset into the bound buffer as a pointer; it is never dereferenced here.")]
	public unsafe void VertexAttribPointer(uint index, int size, GLEnum type, bool normalized, int stride, int offset) =>
		gl.VertexAttribPointer(index, size, (GLVertexAttribPointerType)type, normalized, stride, (void*)offset);

	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "A null offset means the start of the bound element buffer; it is never dereferenced here.")]
	public unsafe void DrawElements(GLEnum mode, int count) =>
		gl.DrawElements((GLPrimitiveType)mode, count, GLDrawElementsType.UnsignedInt, null);

	public void DrawArrays(GLEnum mode, int first, int count) => gl.DrawArrays((GLPrimitiveType)mode, first, count);

	private uint CompileShader(GLShaderType type, string source)
	{
		uint shader = gl.CreateShader(type);
		gl.ShaderSource(shader, source);
		gl.CompileShader(shader);

		gl.GetShaderiv(shader, GLShaderParameterName.CompileStatus, out int compiled);
		if (compiled == 0)
		{
			string log = gl.GetShaderInfoLog(shader);
			gl.DeleteShader(shader);
			throw new InvalidOperationException($"The 3D {type} did not compile: {log}");
		}

		return shader;
	}
}
