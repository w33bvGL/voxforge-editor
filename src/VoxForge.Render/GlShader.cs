using System.Numerics;
using Silk.NET.OpenGL;

namespace VoxForge.Render;

/// <summary>Thin wrapper around a compiled+linked GL program with cached uniform locations.</summary>
internal sealed unsafe class GlShader : IDisposable
{
    private readonly GL _gl;
    private readonly uint _program;
    private readonly Dictionary<string, int> _uniforms = [];

    public GlShader(GL gl, string vertexSource, string fragmentSource)
    {
        _gl = gl;
        var vs = Compile(ShaderType.VertexShader, vertexSource);
        var fs = Compile(ShaderType.FragmentShader, fragmentSource);

        _program = _gl.CreateProgram();
        _gl.AttachShader(_program, vs);
        _gl.AttachShader(_program, fs);
        _gl.LinkProgram(_program);
        _gl.GetProgram(_program, ProgramPropertyARB.LinkStatus, out var linked);
        if (linked == 0)
            throw new InvalidOperationException($"Shader link failed: {_gl.GetProgramInfoLog(_program)}");

        _gl.DetachShader(_program, vs);
        _gl.DetachShader(_program, fs);
        _gl.DeleteShader(vs);
        _gl.DeleteShader(fs);
    }

    public void Use() => _gl.UseProgram(_program);

    public void SetMatrix(string name, Matrix4x4 value) =>
        _gl.UniformMatrix4(Location(name), 1, false, (float*)&value);

    public void SetVector3(string name, Vector3 value) =>
        _gl.Uniform3(Location(name), value.X, value.Y, value.Z);

    public void SetInt(string name, int value) => _gl.Uniform1(Location(name), value);

    public void SetFloat(string name, float value) => _gl.Uniform1(Location(name), value);

    private int Location(string name)
    {
        if (!_uniforms.TryGetValue(name, out var loc))
            _uniforms[name] = loc = _gl.GetUniformLocation(_program, name);
        return loc;
    }

    private uint Compile(ShaderType type, string source)
    {
        var handle = _gl.CreateShader(type);
        _gl.ShaderSource(handle, source);
        _gl.CompileShader(handle);
        _gl.GetShader(handle, ShaderParameterName.CompileStatus, out var ok);
        if (ok == 0)
            throw new InvalidOperationException($"{type} compile failed: {_gl.GetShaderInfoLog(handle)}");
        return handle;
    }

    public void Dispose() => _gl.DeleteProgram(_program);
}
