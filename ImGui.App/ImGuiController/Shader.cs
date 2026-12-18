// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.ImGuiController;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

using Hexa.NET.OpenGL;

internal struct UniformFieldInfo
{
	public int Location;
	public string Name;
	public int Size;
	public GLUniformType Type;
}

[ExcludeFromCodeCoverage(Justification = "Compiles and links a program on a live OpenGL context, which unit tests do not have. Only GLRendererWrapper, which is excluded for the same reason, creates one.")]
internal sealed class Shader : IDisposable
{
	public uint Program { get; private set; }
	internal readonly Dictionary<string, int> _uniformToLocation = [];
	internal readonly Dictionary<string, int> _attribLocation = [];
	internal bool _initialized;
	internal readonly GL _gl;
	internal readonly (GLShaderType Type, string Path)[] _files;
	internal bool _disposed;

	public Shader(GL gl, string vertexShader, string fragmentShader)
	{
		_gl = gl;
		_files =
		[
			(GLShaderType.VertexShader, vertexShader),
			(GLShaderType.FragmentShader, fragmentShader),
		];
		Program = CreateProgram(_files);
	}
	public void UseShader() => _gl.UseProgram(Program);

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

		if (disposing && _initialized)
		{
			// Dispose managed resources
			_gl.DeleteProgram(Program);
			_initialized = false;
		}

		// Mark as disposed
		_disposed = true;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int GetUniformLocation(string uniform)
	{
		if (!_uniformToLocation.TryGetValue(uniform, out int location))
		{
			location = _gl.GetUniformLocation(Program, uniform);
			_uniformToLocation.Add(uniform, location);

			if (location == -1)
			{
				Debug.Print($"The uniform '{uniform}' does not exist in the shader!");
			}
		}

		return location;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int GetAttribLocation(string attrib)
	{
		if (!_attribLocation.TryGetValue(attrib, out int location))
		{
			location = _gl.GetAttribLocation(Program, attrib);
			_attribLocation.Add(attrib, location);

			if (location == -1)
			{
				Debug.Print($"The attrib '{attrib}' does not exist in the shader!");
			}
		}

		return location;
	}

	internal uint CreateProgram(params (GLShaderType Type, string source)[] shaderPaths)
	{
		uint program = _gl.CreateProgram();

		Span<uint> shaders = stackalloc uint[shaderPaths.Length];
		for (int i = 0; i < shaderPaths.Length; i++)
		{
			shaders[i] = CompileShader(shaderPaths[i].Type, shaderPaths[i].source);
		}

		foreach (uint shader in shaders)
		{
			_gl.AttachShader(program, shader);
		}

		_gl.LinkProgram(program);

		_gl.GetProgramiv(program, GLProgramPropertyARB.LinkStatus, out int success);
		if (success == 0)
		{
			string info = _gl.GetProgramInfoLog(program);
			Debug.WriteLine($"GL.LinkProgram had info log:\n{info}");
		}

		foreach (uint shader in shaders)
		{
			_gl.DetachShader(program, shader);
			_gl.DeleteShader(shader);
		}

		_initialized = true;

		return program;
	}

	internal uint CompileShader(GLShaderType type, string source)
	{
		uint shader = _gl.CreateShader(type);
		_gl.ShaderSource(shader, source);
		_gl.CompileShader(shader);

		_gl.GetShaderiv(shader, GLShaderParameterName.CompileStatus, out int success);
		if (success == 0)
		{
			string info = _gl.GetShaderInfoLog(shader);
			Debug.WriteLine($"GL.CompileShader for shader [{type}] had info log:\n{info}");
		}

		return shader;
	}
}
