using System;
using GameWorld;
using Graphics;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Core;

public class Game : GameWindow
{
    private const string GameTitle = "Cross The Road 3D";

    private ShapeRenderer renderer = null!;
    private SceneRenderer sceneRenderer = null!;
    private WorldScene world = null!;

    private bool isRestartKeyReleased = true;
    private float zoom = 1f;

    public Game(
        GameWindowSettings gameSettings,
        NativeWindowSettings nativeSettings)
        : base(gameSettings, nativeSettings)
    {
    }

    protected override void OnLoad()
    {
        base.OnLoad();

        GL.ClearColor(0.48f, 0.72f, 0.9f, 1f);

        GL.Enable(EnableCap.DepthTest);
        GL.DepthFunc(DepthFunction.Lequal);

        renderer = new ShapeRenderer();
        sceneRenderer = new SceneRenderer();
        world = new WorldScene();

        WindowState = WindowState.Maximized;
        Title = GameTitle;
        VSync = VSyncMode.On;
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
        GL.Viewport(0, 0, e.Width, e.Height);
    }

    protected override void OnUpdateFrame(FrameEventArgs e)
    {
        base.OnUpdateFrame(e);

        // اللعبة بتتوقف لما النافذة تفقد التركيز
        if (!IsFocused)
            return;

        HandleRestart();

        if (KeyboardState.IsKeyPressed(Keys.P))
            world.TogglePause();

        if (KeyboardState.IsKeyPressed(Keys.Escape))
            Close();

        UpdateGameTitle();

        if (!world.IsPlaying)
            return;

        // تحديد أقصى زمن للفريم عشان العربيات واللاعب ميعدّوش من بعض وقت التهنيج
        float deltaTime = Math.Min((float)e.Time, GameConfig.MaxFrameTime);

        world.UpdateCars(deltaTime);
        HandlePlayerMovement(deltaTime);
        UpdateGameTitle();
    }

    // الضغط على أزرار شاشة النهاية
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Button != MouseButton.Left)
            return;

        // تحويل مكان الماوس لنفس إحداثيات الـ Hud
        float aspect = ClientSize.X / (float)Math.Max(ClientSize.Y, 1);
        float x = (MousePosition.X / ClientSize.X - 0.5f) * 100f * aspect;
        float y = (0.5f - MousePosition.Y / ClientSize.Y) * 100f;

        if (world.State == GameState.Playing)
        {
            if (Hud.IsPauseButton(x, y))
                world.TogglePause();
        }
        else if (Hud.IsExitButton(x, y))
        {
            Close();
        }
        else if (Hud.IsPlayButton(x, y))
        {
            if (world.State == GameState.Paused)
                world.TogglePause();
            else
                world.Reset();
        }
    }

    // عجلة الماوس: تقريب وتبعيد الكاميرا
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        zoom = Math.Clamp(zoom - e.OffsetY * 0.05f, 0.6f, 1f);
    }

    private void HandlePlayerMovement(float deltaTime)
    {
        Vector2 direction = Vector2.Zero;

        if (KeyboardState.IsKeyDown(Keys.Up) || KeyboardState.IsKeyDown(Keys.W))
            direction.Y -= 1f;

        if (KeyboardState.IsKeyDown(Keys.Down) || KeyboardState.IsKeyDown(Keys.S))
            direction.Y += 1f;

        if (KeyboardState.IsKeyDown(Keys.Right) || KeyboardState.IsKeyDown(Keys.D))
            direction.X += 1f;

        if (KeyboardState.IsKeyDown(Keys.Left) || KeyboardState.IsKeyDown(Keys.A))
            direction.X -= 1f;

        if (direction == Vector2.Zero)
            return;

        // تطبيع الاتجاه عشان الحركة القطرية متبقاش أسرع
        direction.Normalize();

        float distance = GameConfig.PlayerSpeed * deltaTime;

        world.MovePlayer(direction.X * distance, direction.Y * distance);
    }

    private void HandleRestart()
    {
        if (!KeyboardState.IsKeyDown(Keys.R))
        {
            isRestartKeyReleased = true;
            return;
        }

        if (world.IsOver && isRestartKeyReleased)
        {
            world.Reset();
            isRestartKeyReleased = false;
        }
    }

    private void UpdateGameTitle()
    {
        string stats = $"Level {world.Level}/{GameConfig.MaxLevel} | Lives {world.Lives} | Score {world.Score}";

        string title = world.State switch
        {
            GameState.Lost => $"GAME OVER | Score {world.Score} | Press R",
            GameState.Won => $"YOU WIN | Score {world.Score} | Press R",
            GameState.Paused => $"PAUSED (P) | {stats}",
            _ => $"{GameTitle} | {stats}"
        };

        if (Title != title)
            Title = title;
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
        base.OnRenderFrame(e);

        GL.Clear(
            ClearBufferMask.ColorBufferBit |
            ClearBufferMask.DepthBufferBit);

        float aspect = Size.X / (float)Math.Max(Size.Y, 1);

        // الكاميرا من فوق بزاوية
        Matrix4 view = Matrix4.LookAt(
            new Vector3(0f, 19f, 7.5f),
            new Vector3(0f, 0f, -1.5f),
            Vector3.UnitY);

        // نضمن إن العرض والارتفاع الأدنى دايمًا ظاهرين مهما كان شكل الشاشة
        float viewWidth = GameConfig.MinViewWidth;
        float viewHeight = viewWidth / aspect;

        if (viewHeight < GameConfig.MinViewHeight)
        {
            viewHeight = GameConfig.MinViewHeight;
            viewWidth = viewHeight * aspect;
        }

        Matrix4 projection = Matrix4.CreateOrthographic(
            viewWidth * zoom, viewHeight * zoom, 0.1f, 100f);

        renderer.BeginFrame(view, projection);
        sceneRenderer.Draw(renderer, world);
        renderer.EndFrame();

        Hud.Draw(renderer, world, aspect);

        SwapBuffers();
    }

    protected override void OnUnload()
    {
        renderer?.Dispose();
        base.OnUnload();
    }
}