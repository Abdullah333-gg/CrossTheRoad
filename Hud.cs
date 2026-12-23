using System.Collections.Generic;
using Graphics;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace GameWorld;

/// <summary>السكور والمستوى والأرواح فوق الشاشة.</summary>
public static class Hud
{
    // كل حرف أو رقم 3×5 مربعات (كل 3 خانات = صف)
    private static readonly Dictionary<char, string> Font = new()
    {
        ['0'] = "111101101101111",
        ['1'] = "010110010010111",
        ['2'] = "111001111100111",
        ['3'] = "111001111001111",
        ['4'] = "101101111001001",
        ['5'] = "111100111001111",
        ['6'] = "111100111101111",
        ['7'] = "111001001001001",
        ['8'] = "111101111101111",
        ['9'] = "111101111001111",
        ['S'] = "111100111001111",
        ['C'] = "111100100100111",
        ['O'] = "111101101101111",
        ['R'] = "110101110101101",
        ['E'] = "111100111100111",
        ['L'] = "100100100100111",
        ['V'] = "101101101101010",
        ['D'] = "110101101101110",
        ['A'] = "010101111101101",
        ['G'] = "111100101101111",
        ['I'] = "111010010010111",
        ['M'] = "101111111101101",
        ['N'] = "110101101101101",
        ['P'] = "111101111100100",
        ['T'] = "111010010010010",
        ['U'] = "101101101101111",
        ['W'] = "101101111111101",
        ['X'] = "101101010101101",
        ['H'] = "101101111101101",
        ['Y'] = "101101010010010"
    };

    // أماكن الزرارين (نفس الأرقام للرسم وللضغط)
    private const float PlayY = -1f;
    private const float ExitY = -12f;
    private const float ButtonWidth = 50f;
    private const float ButtonHeight = 9f;

    private const float PauseX = 25f;

    public static bool IsPauseButton(float x, float y) =>
        System.MathF.Abs(x - PauseX) <= 11f && System.MathF.Abs(y - 45.5f) <= 3.5f;

    public static bool IsPlayButton(float x, float y) => IsInside(x, y, PlayY);
    public static bool IsExitButton(float x, float y) => IsInside(x, y, ExitY);

    private static bool IsInside(float x, float y, float buttonY) =>
        System.MathF.Abs(x) <= ButtonWidth / 2f &&
        System.MathF.Abs(y - buttonY) <= ButtonHeight / 2f;

    private static void DrawButton(ShapeRenderer renderer, string text,
        float y, Vector3 color)
    {
        renderer.DrawCube(new Vector3(0f, y, -1f),
            new Vector3(ButtonWidth, ButtonHeight, 0.5f), color);
        DrawCentered(renderer, text, y + 2f, 1f, Vector3.One);
    }

    public static void Draw(ShapeRenderer renderer, WorldScene world, float aspect)
    {
        // كاميرا مستقلة، فالـ zoom مش بيأثر على الكتابة
        float height = 100f;
        float width = height * aspect;

        GL.Clear(ClearBufferMask.DepthBufferBit);
        renderer.BeginFrame(Matrix4.Identity,
            Matrix4.CreateOrthographic(width, height, -10f, 10f));

        renderer.DrawCube(new Vector3(0f, 45.5f, -5f),
            new Vector3(width, 9f, 1f), new Vector3(0.05f, 0.05f, 0.08f));

        DrawText(renderer, $"SCORE {world.Score}", -width / 2f + 3f, 48f);
        DrawText(renderer, $"HI {world.HighScore}", -width / 2f + 3f, 39f);

        if (world.State == GameState.Playing)
        {
            renderer.DrawCube(new Vector3(PauseX, 45.5f, -1f),
                new Vector3(22f, 7f, 0.5f), new Vector3(0.2f, 0.35f, 0.7f));
            DrawText(renderer, "PAUSE", PauseX - 9.5f, 47.5f);
        }

        DrawText(renderer, $"LEVEL {world.Level}", width / 2f - 30f, 48f);

        for (int i = 0; i < world.Lives; i++)
        {
            renderer.DrawCube(new Vector3((i - (world.Lives - 1) / 2f) * 5f, 45.5f, 0f),
                new Vector3(4f, 4f, 1f), new Vector3(1f, 0.1f, 0.15f));
        }

        if (world.State != GameState.Playing)
        {
            var (title, button) = world.State switch
            {
                GameState.Won => ("YOU WIN", "PLAY AGAIN"),
                GameState.Lost => ("GAME OVER", "PLAY AGAIN"),
                GameState.Paused => ("PAUSE", "RESUME"),
                _ => ("CROSS THE ROAD", "START")
            };

            renderer.DrawCube(new Vector3(0f, 0f, -2f),
                new Vector3(96f, 40f, 1f), new Vector3(0.05f, 0.05f, 0.08f));

            DrawCentered(renderer, title, 15f, 1.6f, new Vector3(1f, 0.85f, 0.2f));
            DrawButton(renderer, button, PlayY, new Vector3(0.1f, 0.55f, 0.2f));
            DrawButton(renderer, "EXIT", ExitY, new Vector3(0.7f, 0.12f, 0.12f));
        }

        renderer.EndFrame();
    }

    private static void DrawCentered(ShapeRenderer renderer, string text,
        float top, float size, Vector3 color)
    {
        float textWidth = (text.Length * 4 - 1) * size;
        DrawText(renderer, text, -textWidth / 2f, top, size, color);
    }

    private static void DrawText(ShapeRenderer renderer, string text, float left, float top,
        float size = 1f, Vector3? color = null)
    {
        foreach (char letter in text)
        {
            if (Font.TryGetValue(letter, out string? pixels))
            {
                for (int i = 0; i < pixels.Length; i++)
                {
                    if (pixels[i] == '1')
                    {
                        renderer.DrawCube(
                            new Vector3(left + i % 3 * size, top - i / 3 * size, 0f),
                            Vector3.One * size, color ?? Vector3.One);
                    }
                }
            }

            left += 4f * size;
        }
    }
}
