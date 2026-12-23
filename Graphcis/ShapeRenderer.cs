using System;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Graphics;

public class ShapeRenderer : IDisposable
{
    private const int CubeVertexCount = 36;

    // المكعب بيتبني مرة واحدة بس (Position + Normal لكل Vertex)
    private static readonly float[] CubeVertices =
    {
        // Front face
        -0.5f,-0.5f, 0.5f,  0,0,1,
         0.5f,-0.5f, 0.5f,  0,0,1,
         0.5f, 0.5f, 0.5f,  0,0,1,
        -0.5f,-0.5f, 0.5f,  0,0,1,
         0.5f, 0.5f, 0.5f,  0,0,1,
        -0.5f, 0.5f, 0.5f,  0,0,1,

        // Back face
        -0.5f,-0.5f,-0.5f,  0,0,-1,
         0.5f, 0.5f,-0.5f,  0,0,-1,
         0.5f,-0.5f,-0.5f,  0,0,-1,
        -0.5f,-0.5f,-0.5f,  0,0,-1,
        -0.5f, 0.5f,-0.5f,  0,0,-1,
         0.5f, 0.5f,-0.5f,  0,0,-1,

        // Left face
        -0.5f,-0.5f,-0.5f, -1,0,0,
        -0.5f,-0.5f, 0.5f, -1,0,0,
        -0.5f, 0.5f, 0.5f, -1,0,0,
        -0.5f,-0.5f,-0.5f, -1,0,0,
        -0.5f, 0.5f, 0.5f, -1,0,0,
        -0.5f, 0.5f,-0.5f, -1,0,0,

        // Right face
         0.5f,-0.5f,-0.5f, 1,0,0,
         0.5f, 0.5f, 0.5f, 1,0,0,
         0.5f,-0.5f, 0.5f, 1,0,0,
         0.5f,-0.5f,-0.5f, 1,0,0,
         0.5f, 0.5f,-0.5f, 1,0,0,
         0.5f, 0.5f, 0.5f, 1,0,0,

        // Top face
        -0.5f, 0.5f,-0.5f, 0,1,0,
        -0.5f, 0.5f, 0.5f, 0,1,0,
         0.5f, 0.5f, 0.5f, 0,1,0,
        -0.5f, 0.5f,-0.5f, 0,1,0,
         0.5f, 0.5f, 0.5f, 0,1,0,
         0.5f, 0.5f,-0.5f, 0,1,0,

        // Bottom face
        -0.5f,-0.5f,-0.5f, 0,-1,0,
         0.5f,-0.5f, 0.5f, 0,-1,0,
        -0.5f,-0.5f, 0.5f, 0,-1,0,
        -0.5f,-0.5f,-0.5f, 0,-1,0,
         0.5f,-0.5f,-0.5f, 0,-1,0,
         0.5f,-0.5f, 0.5f, 0,-1,0
    };

    private const int Segments = 32;
    private const int Stride = 9; // Position + Normal + Color

    private int vao, vbo, discVao, discVbo, lineVao, lineVbo;
    private int shaderProgram;

    private int modelLocation;
    private int viewLocation;
    private int projectionLocation;
    private int colorLocation;

    private bool disposed;

    /// <summary>لون الإضاءة العامة (بيتغير بالليل).</summary>
    public Vector3 Tint { get; set; } = Vector3.One;

    public ShapeRenderer()
    {
        // لون لكل Vertex: المكعب أغمق من تحت
        var cube = new float[CubeVertexCount * Stride];
        for (int i = 0; i < CubeVertexCount; i++)
        {
            Array.Copy(CubeVertices, i * 6, cube, i * Stride, 6);
            float shade = CubeVertices[i * 6 + 1] > 0 ? 1.05f : 0.8f;
            Array.Fill(cube, shade, i * Stride + 6, 3);
        }
        (vao, vbo) = CreateMesh(cube);

        // قرص نصف قطره 1: المركز وبعده نقط المحيط
        var disc = new float[(Segments + 2) * Stride];
        for (int i = 0; i < Segments + 2; i++)
        {
            float angle = (i - 1) * MathF.Tau / Segments;
            float r = i == 0 ? 0f : 1f;
            float shade = i == 0 ? 1.15f : 0.85f;
            new[] { r * MathF.Cos(angle), r * MathF.Sin(angle), 0f, 0f, 0f, 1f, shade, shade, shade }
                .CopyTo(disc, i * Stride);
        }
        (discVao, discVbo) = CreateMesh(disc);
        (lineVao, lineVbo) = CreateMesh(new float[2 * Stride]);

        CreateShader();
        GetUniformLocations();
    }

    private static (int, int) CreateMesh(float[] data)
    {
        int array = GL.GenVertexArray();
        int buffer = GL.GenBuffer();

        GL.BindVertexArray(array);
        GL.BindBuffer(BufferTarget.ArrayBuffer, buffer);
        GL.BufferData(BufferTarget.ArrayBuffer, data.Length * sizeof(float),
            data, BufferUsageHint.DynamicDraw);

        for (int i = 0; i < 3; i++)
        {
            GL.VertexAttribPointer(i, 3, VertexAttribPointerType.Float,
                false, Stride * sizeof(float), i * 3 * sizeof(float));
            GL.EnableVertexAttribArray(i);
        }

        GL.BindVertexArray(0);
        return (array, buffer);
    }

    private void CreateShader()
    {
        const string vertexSource = """
        #version 330 core

        layout(location = 0) in vec3 aPosition;
        layout(location = 1) in vec3 aNormal;
        layout(location = 2) in vec3 aColor;

        uniform mat4 model;
        uniform mat4 view;
        uniform mat4 projection;

        out vec3 Normal;
        out vec3 VertexColor;

        void main()
        {
            vec4 worldPosition = model * vec4(aPosition, 1.0);

            Normal = transpose(inverse(mat3(model))) * aNormal;
            VertexColor = aColor;

            gl_Position = projection * view * worldPosition;
        }
        """;

        const string fragmentSource = """
        #version 330 core

        in vec3 Normal;
        in vec3 VertexColor;

        uniform vec3 objectColor;

        out vec4 FragColor;

        void main()
        {
            vec3 lightDirection = normalize(vec3(-0.5, 1.0, 0.7));

            float diffuse = max(dot(normalize(Normal), lightDirection), 0.0);
            float lighting = 0.45 + diffuse * 0.65;

            FragColor = vec4(objectColor * VertexColor * lighting, 1.0);
        }
        """;

        int vertexShader = CompileShader(ShaderType.VertexShader, vertexSource);
        int fragmentShader = 0;

        try
        {
            fragmentShader = CompileShader(ShaderType.FragmentShader, fragmentSource);

            shaderProgram = GL.CreateProgram();

            GL.AttachShader(shaderProgram, vertexShader);
            GL.AttachShader(shaderProgram, fragmentShader);
            GL.LinkProgram(shaderProgram);

            GL.GetProgram(shaderProgram, GetProgramParameterName.LinkStatus, out int status);

            if (status == 0)
                throw new Exception(GL.GetProgramInfoLog(shaderProgram));
        }
        finally
        {
            GL.DeleteShader(vertexShader);

            if (fragmentShader != 0)
                GL.DeleteShader(fragmentShader);
        }
    }

    private static int CompileShader(ShaderType type, string source)
    {
        int shader = GL.CreateShader(type);

        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);

        GL.GetShader(shader, ShaderParameter.CompileStatus, out int status);

        if (status == 0)
        {
            string error = GL.GetShaderInfoLog(shader);
            GL.DeleteShader(shader);
            throw new Exception(error);
        }

        return shader;
    }

    private void GetUniformLocations()
    {
        modelLocation = GL.GetUniformLocation(shaderProgram, "model");
        viewLocation = GL.GetUniformLocation(shaderProgram, "view");
        projectionLocation = GL.GetUniformLocation(shaderProgram, "projection");
        colorLocation = GL.GetUniformLocation(shaderProgram, "objectColor");

        if (modelLocation == -1 ||
            viewLocation == -1 ||
            projectionLocation == -1 ||
            colorLocation == -1)
        {
            throw new Exception("Shader uniforms not found.");
        }
    }

    public void BeginFrame(Matrix4 view, Matrix4 projection)
    {
        ThrowIfDisposed();

        GL.UseProgram(shaderProgram);

        GL.UniformMatrix4(viewLocation, false, ref view);
        GL.UniformMatrix4(projectionLocation, false, ref projection);

    }

    private void Draw(int array, Matrix4 model, Vector3 color,
        PrimitiveType primitive, int first, int count)
    {
        ThrowIfDisposed();
        GL.BindVertexArray(array);
        GL.UniformMatrix4(modelLocation, false, ref model);
        GL.Uniform3(colorLocation, color * Tint);
        GL.DrawArrays(primitive, first, count);
    }

    public void DrawCube(Vector3 position, Vector3 size, Vector3 color) =>
        DrawCube(position, size, color, Matrix4.Identity);

    /// <summary>parent: تحويل إضافي للمجسم كله (انعكاس / نقل).</summary>
    public void DrawCube(Vector3 position, Vector3 size, Vector3 color, Matrix4 parent, float rotationZ = 0f) =>
        Draw(vao,
            Matrix4.CreateScale(size) * Matrix4.CreateRotationZ(rotationZ) *
            Matrix4.CreateTranslation(position) * parent,
            color, PrimitiveType.Triangles, 0, CubeVertexCount);

    public void DrawLine(Vector3 from, Vector3 to, Vector3 color)
    {
        float[] data =
        {
            from.X, from.Y, from.Z, 0, 1, 0, 1, 1, 1,
            to.X, to.Y, to.Z, 0, 1, 0, 1, 1, 1
        };
        GL.BindBuffer(BufferTarget.ArrayBuffer, lineVbo);
        GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, data.Length * sizeof(float), data);
        Draw(lineVao, Matrix4.Identity, color, PrimitiveType.Lines, 0, 2);
    }

    /// <summary>دايرة مسطحة على الأرض.</summary>
    public void DrawCircle(Vector3 center, float radius, Vector3 color) =>
        DrawEllipse(center, radius, radius, color);

    /// <summary>قطع ناقص مسطح على الأرض.</summary>
    public void DrawEllipse(Vector3 center, float radiusX, float radiusZ, Vector3 color) =>
        Draw(discVao,
            Matrix4.CreateScale(radiusX, radiusZ, 1f) *
            Matrix4.CreateRotationX(-MathHelper.PiOver2) *
            Matrix4.CreateTranslation(center),
            color, PrimitiveType.TriangleFan, 0, Segments + 2);

    /// <summary>عملة واقفة بتلف حوالين المحور الرأسي.</summary>
    public void DrawCoin(Vector3 center, float radius, float angle, Vector3 color)
    {
        Matrix4 model = Matrix4.CreateScale(radius, radius, 1f) *
            Matrix4.CreateRotationY(angle) * Matrix4.CreateTranslation(center);
        Draw(discVao, model, color, PrimitiveType.TriangleFan, 0, Segments + 2);
        Draw(discVao, model, Vector3.One, PrimitiveType.LineLoop, 1, Segments);
    }

    public void EndFrame()
    {
        GL.BindVertexArray(0);
        GL.UseProgram(0);
    }

    private void ThrowIfDisposed()
    {
        if (disposed)
            throw new ObjectDisposedException(nameof(ShapeRenderer));
    }

    public void Dispose()
    {
        if (disposed)
            return;

        foreach (int buffer in new[] { vbo, discVbo, lineVbo })
            GL.DeleteBuffer(buffer);

        foreach (int array in new[] { vao, discVao, lineVao })
            GL.DeleteVertexArray(array);

        if (shaderProgram != 0)
            GL.DeleteProgram(shaderProgram);

        disposed = true;
        GC.SuppressFinalize(this);
    }
}