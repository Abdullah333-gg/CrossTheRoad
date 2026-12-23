using Graphics;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace GameWorld;

/// <summary>
/// مسؤول عن رسم العالم فقط. مفيهوش أي منطق للعبة.
/// </summary>
public class SceneRenderer
{
    private static readonly float[] Sides = { -1f, 1f };
    private static readonly float[] WheelOffsets = { -0.58f, 0.58f };

    private static readonly Vector3 Black = new(0.025f, 0.025f, 0.03f);
    private static readonly Vector3 Glass = new(0.25f, 0.65f, 0.8f);
    private static readonly Vector3 Skin = new(1f, 0.72f, 0.5f);
    private static readonly Vector3 Dark = new(0.06f, 0.06f, 0.09f);
    private static readonly Vector3 Sidewalk = new(0.62f, 0.63f, 0.64f);

    public void Draw(ShapeRenderer renderer, WorldScene world)
    {
        bool night = world.IsNight;
        var sky = night ? new Vector3(0.04f, 0.06f, 0.16f) : new Vector3(0.48f, 0.72f, 0.9f);
        GL.ClearColor(sky.X, sky.Y, sky.Z, 1f);
        renderer.Tint = night ? new Vector3(0.45f, 0.5f, 0.75f) : Vector3.One;

        DrawGround(renderer);
        DrawEnvironment(renderer);
        DrawRoad(renderer);

        DrawRiver(renderer, world);
        DrawGoalLine(renderer);

        foreach (Car car in world.Cars)
            DrawCar(renderer, car);

        // الكشافات بتنور بالليل
        renderer.Tint = Vector3.One;

        if (night)
        {
            foreach (Car car in world.Cars)
            {
                float x = car.X + car.Direction * (car.Length / 2f + 0.8f);
                renderer.DrawEllipse(new Vector3(x, 0.13f, car.Z), 0.7f, 0.35f, new Vector3(1f, 0.9f, 0.45f));
            }
        }

        if (world.Heart is Vector3 heart)
        {
            var red = new Vector3(1f, 0.1f, 0.2f);
            renderer.DrawCube(heart + new Vector3(-0.14f, 0.14f, 0f), new Vector3(0.26f, 0.26f, 0.2f), red);
            renderer.DrawCube(heart + new Vector3(0.14f, 0.14f, 0f), new Vector3(0.26f, 0.26f, 0.2f), red);
            renderer.DrawCube(heart + new Vector3(0f, -0.08f, 0f), new Vector3(0.32f, 0.24f, 0.2f), red);
        }

        foreach (Vector3 coin in world.Coins)
        {
            renderer.DrawCircle(new Vector3(coin.X, 0.11f, coin.Z), 0.22f, Dark);
            renderer.DrawCoin(coin, 0.33f, world.Time * 3f, new Vector3(1f, 0.8f, 0.05f));
        }

        renderer.DrawEllipse(new Vector3(world.PlayerX, 0.17f, world.PlayerZ), 0.5f, 0.35f, Dark);

        // اللاعب بيرمش وهو محمي بعد الخبطة
        if (!world.IsProtected || (int)(world.Time * 10f) % 2 == 0)
            DrawPlayer(renderer, world);
    }

    private static void DrawGround(ShapeRenderer renderer)
    {
        renderer.DrawCube(
            new Vector3(0f, -0.25f, -1.5f),
            new Vector3(44f, 0.5f, 23f),
            new Vector3(0.18f, 0.48f, 0.19f));

        var grass = new Vector3(0.25f, 0.6f, 0.22f);
        var grassSize = new Vector3(0.18f, 0.025f, 0.12f);

        for (int i = -21; i <= 21; i++)
        {
            renderer.DrawCube(new Vector3(i, 0.015f, 6.6f), grassSize, grass);
            renderer.DrawCube(new Vector3(i, 0.015f, -10.8f), grassSize, grass);
        }
    }

    private static void DrawEnvironment(ShapeRenderer renderer)
    {
        var size = new Vector3(44f, 0.2f, 1.2f);

        renderer.DrawCube(new Vector3(0f, 0.05f, 5.2f), size, Sidewalk);
        renderer.DrawCube(new Vector3(0f, 0.05f, -5.2f), size, Sidewalk);

        for (int i = -20; i <= 20; i += 2)
        {
            DrawTree(renderer, i, 6.5f);
            DrawTree(renderer, i, -10.4f);
        }
    }

    private static void DrawTree(ShapeRenderer renderer, float x, float z)
    {
        renderer.DrawCube(
            new Vector3(x, 0.5f, z),
            new Vector3(0.25f, 1f, 0.25f),
            new Vector3(0.38f, 0.19f, 0.07f));

        renderer.DrawCube(
            new Vector3(x, 1.35f, z),
            new Vector3(1.1f, 1.1f, 1.1f),
            new Vector3(0.05f, 0.38f, 0.08f));

        renderer.DrawCube(
            new Vector3(x, 1.85f, z),
            new Vector3(0.7f, 0.65f, 0.7f),
            new Vector3(0.1f, 0.52f, 0.12f));
    }

    private static void DrawRoad(ShapeRenderer renderer)
    {
        renderer.DrawCube(
            new Vector3(0f, 0.02f, 0f),
            new Vector3(44f, 0.15f, 9.2f),
            new Vector3(0.12f, 0.13f, 0.15f));

        // حواف الطريق
        var edgeSize = new Vector3(44f, 0.04f, 0.08f);
        renderer.DrawCube(new Vector3(0f, 0.12f, 4.55f), edgeSize, Vector3.One);
        renderer.DrawCube(new Vector3(0f, 0.12f, -4.55f), edgeSize, Vector3.One);

        // خطوط الحارات
        var laneSize = new Vector3(1f, 0.035f, 0.09f);
        var laneColor = new Vector3(0.95f, 0.95f, 0.85f);

        for (int x = -20; x <= 20; x += 2)
        {
            renderer.DrawCube(new Vector3(x, 0.12f, 1.35f), laneSize, laneColor);
            renderer.DrawCube(new Vector3(x, 0.12f, -1.35f), laneSize, laneColor);
        }
    }

    private static void DrawRiver(ShapeRenderer renderer, WorldScene world)
    {
        renderer.DrawCube(new Vector3(0f, 0f, GameConfig.RiverMidZ),
            new Vector3(44f, 0.06f, 2.4f), new Vector3(0.05f, 0.4f, 0.85f));

        foreach (Vector3 log in world.Logs())
        {
            renderer.DrawCube(log, new Vector3(GameConfig.LogLength, 0.18f, 0.95f),
                new Vector3(0.5f, 0.28f, 0.1f));
        }
    }

    private static void DrawGoalLine(ShapeRenderer renderer)
    {
        var yellow = new Vector3(1f, 0.9f, 0.1f);
        for (int i = 0; i < 6; i++)
        {
            float z = GameConfig.GoalZ + i * 0.025f;
            renderer.DrawLine(new Vector3(-22f, 0.17f, z), new Vector3(22f, 0.17f, z), yellow);
        }
    }

    private static void DrawCar(ShapeRenderer renderer, Car car)
    {
        float length = car.Length;
        float width = car.Width;

        renderer.DrawEllipse(new Vector3(car.X, 0.1f, car.Z), length * 0.65f, width * 0.75f, Dark);

        // العربية بتترسم وهي باصة يمين، واللي رايحة شمال بتتعمل لها Reflection
        Matrix4 parent = Matrix4.CreateScale(car.Direction, 1f, 1f) *
            Matrix4.CreateTranslation(car.X, 0f, car.Z);

        // العجل (بيلف)
        foreach (float side in Sides)
        {
            foreach (float offset in WheelOffsets)
            {
                renderer.DrawCube(
                    new Vector3(offset, 0.32f, side * (width / 2f)),
                    new Vector3(0.4f, 0.4f, 0.16f),
                    Black, parent, car.WheelAngle);

                renderer.DrawCube(
                    new Vector3(offset, 0.32f, side * (width / 2f + 0.085f)),
                    new Vector3(0.24f, 0.07f, 0.025f),
                    new Vector3(0.65f, 0.65f, 0.68f), parent, car.WheelAngle);
            }
        }

        // الهيكل
        renderer.DrawCube(
            new Vector3(0f, 0.65f, 0f),
            new Vector3(length, 0.55f, width),
            car.Color, parent);

        // الكابينة
        renderer.DrawCube(
            new Vector3(-0.05f, 1.05f, 0f),
            new Vector3(car.CabinLength, car.CabinHeight, width * 0.78f),
            car.Color * 0.85f, parent);

        // الشبابيك
        float glassWidth = width * 0.8f + 0.015f;

        renderer.DrawCube(
            new Vector3(0.2f, 1.07f, 0f),
            new Vector3(0.35f, 0.36f, glassWidth),
            Glass, parent);

        renderer.DrawCube(
            new Vector3(-0.3f, 1.07f, 0f),
            new Vector3(0.28f, 0.36f, glassWidth),
            Glass, parent);

        // الكشافات الأمامية والأضواء الخلفية
        float frontX = length / 2f + 0.015f;
        float rearX = -frontX;

        var headlightColor = new Vector3(1f, 0.95f, 0.55f);
        var headlightSize = new Vector3(0.06f, 0.18f, 0.22f);

        var rearColor = new Vector3(0.9f, 0.03f, 0.03f);
        var rearSize = new Vector3(0.06f, 0.17f, 0.2f);

        foreach (float side in Sides)
        {
            renderer.DrawCube(
                new Vector3(frontX, 0.72f, side * 0.28f),
                headlightSize, headlightColor, parent);

            renderer.DrawCube(
                new Vector3(rearX, 0.72f, side * 0.28f),
                rearSize, rearColor, parent);
        }

        // الصدّام
        renderer.DrawCube(
            new Vector3(length / 2f + 0.06f, 0.48f, 0f),
            new Vector3(0.12f, 0.14f, width * 0.85f),
            Black, parent);
    }

    private static void DrawPlayer(ShapeRenderer renderer, WorldScene world)
    {
        float x = world.PlayerX;
        float z = world.PlayerZ;

        Vector3 bodyColor = world.State switch
        {
            GameState.Lost => new Vector3(1f, 0.05f, 0.05f),
            GameState.Won => new Vector3(0f, 0.9f, 0.8f),
            _ => new Vector3(0.08f, 0.25f, 0.95f)
        };

        // الرجلين
        renderer.DrawCube(new Vector3(x - 0.16f, 0.35f, z), new Vector3(0.2f, 0.65f, 0.23f), Dark);
        renderer.DrawCube(new Vector3(x + 0.16f, 0.35f, z), new Vector3(0.2f, 0.65f, 0.23f), Dark);

        // الجسم
        renderer.DrawCube(new Vector3(x, 0.95f, z), new Vector3(0.65f, 0.85f, 0.45f), bodyColor);

        // الإيدين
        renderer.DrawCube(new Vector3(x - 0.4f, 0.95f, z), new Vector3(0.18f, 0.65f, 0.2f), Skin);
        renderer.DrawCube(new Vector3(x + 0.4f, 0.95f, z), new Vector3(0.18f, 0.65f, 0.2f), Skin);

        // الراس
        renderer.DrawCube(new Vector3(x, 1.65f, z), new Vector3(0.48f, 0.48f, 0.45f), Skin);

        // الشعر
        renderer.DrawCube(new Vector3(x, 1.91f, z), new Vector3(0.5f, 0.12f, 0.47f), Dark);
    }
}