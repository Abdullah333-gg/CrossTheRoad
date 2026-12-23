using System;
using System.Collections.Generic;
using System.IO;
using OpenTK.Mathematics;

namespace GameWorld;

/// <summary>
/// منطق اللعبة فقط (اللاعب، العربيات، التصادم، الفوز والخسارة).
/// الرسم موجود في SceneRenderer.
/// </summary>
public class WorldScene
{
    private readonly Car[] cars =
    {
        new Car(-12f, 2.7f, 2.4f, new Vector3(0.9f, 0.08f, 0.08f), CarType.Sedan),
        new Car(0f, 2.7f, 2.4f, new Vector3(0.05f, 0.25f, 0.9f), CarType.Hatchback),
        new Car(12f, 2.7f, 2.4f, new Vector3(0.9f, 0.9f, 0.9f), CarType.Pickup),
        new Car(-8f, 0f, -3.2f, new Vector3(1f, 0.65f, 0.02f), CarType.Pickup),
        new Car(4f, 0f, -3.2f, new Vector3(0.1f, 0.65f, 0.25f), CarType.Sedan),
        new Car(16f, 0f, -3.2f, new Vector3(0.9f, 0.3f, 0.55f), CarType.Hatchback),
        new Car(-14f, -2.7f, 3.8f, new Vector3(0.55f, 0.12f, 0.8f), CarType.Truck),
        new Car(-2f, -2.7f, 3.8f, new Vector3(0.08f, 0.75f, 0.8f), CarType.Pickup),
        new Car(10f, -2.7f, 3.8f, new Vector3(0.95f, 0.4f, 0.05f), CarType.Sedan),
    };

    private readonly List<Vector3> coins = new();
    private float protection;

    public IReadOnlyList<Car> Cars => cars;
    public IReadOnlyList<Vector3> Coins => coins;

    public int Score { get; private set; }
    public int Lives { get; private set; } = GameConfig.StartLives;
    public int Level { get; private set; } = 1;
    public float Time { get; private set; }
    public bool IsProtected => protection > 0f;

    public WorldScene() => SpawnCoins();

    public float PlayerX { get; private set; } = GameConfig.PlayerStartX;
    public float PlayerZ { get; private set; } = GameConfig.PlayerStartZ;

    public GameState State { get; private set; } = GameState.Menu;
    public bool IsOver => State is GameState.Won or GameState.Lost;
    public bool IsNight => Level % 2 == 0;
    public Vector3? Heart { get; private set; }
    public int HighScore { get; private set; } = LoadHighScore();

    private static readonly string ScoreFile = Path.Combine(AppContext.BaseDirectory, "highscore.txt");
    private float logTime;

    public bool IsPlaying => State == GameState.Playing;

    /// <summary>تحريك اللاعب. بتتنادى مرة واحدة في الفريم بالإزاحة النهائية.</summary>
    public void MovePlayer(float dx, float dz)
    {
        if (!IsPlaying)
            return;

        PlayerX = Math.Clamp(PlayerX + dx,
            -GameConfig.WorldHalfWidth, GameConfig.WorldHalfWidth);

        PlayerZ = Math.Clamp(PlayerZ + dz,
            GameConfig.MinZ, GameConfig.WorldHalfDepth);

        CheckCollision();

        CheckRiver(0f);
        CollectCoins();

        if (IsPlaying && PlayerZ <= GameConfig.GoalZ)
            FinishLevel();
    }

    public void UpdateCars(float deltaTime)
    {
        if (!IsPlaying)
            return;

        Time += deltaTime;
        protection = Math.Max(0f, protection - deltaTime);

        float speedScale = 1f + (Level - 1) * GameConfig.SpeedStep;

        foreach (Car car in cars)
            car.Update(deltaTime, speedScale);

        logTime += deltaTime * speedScale;
        CheckCollision();
        CheckRiver(deltaTime * speedScale);
    }

    public void TogglePause()
    {
        if (State == GameState.Playing)
            State = GameState.Paused;
        else if (State == GameState.Paused)
            State = GameState.Playing;
    }

    private void SpawnCoins()
    {
        coins.Clear();
        foreach (float z in new[] { 2.7f, 0f, -2.7f })
            coins.Add(new Vector3(Random.Shared.Next(-6, 7), 0.55f, z));

        // القلب بيظهر أحيانًا على الرصيف البعيد من الطريق
        Heart = Random.Shared.Next(2) == 0
            ? new Vector3(Random.Shared.Next(-6, 7), 0.6f, -5.2f)
            : null;
    }

    private void CollectCoins()
    {
        if (!IsPlaying)
            return;

        int taken = coins.RemoveAll(c =>
            Math.Abs(PlayerX - c.X) < 0.6f && Math.Abs(PlayerZ - c.Z) < 0.6f);
        if (taken > 0)
        {
            AddScore(taken * 10);
            Sound.Coin();
        }

        if (Heart is Vector3 h && Math.Abs(PlayerX - h.X) < 0.6f && Math.Abs(PlayerZ - h.Z) < 0.6f)
        {
            Lives = Math.Min(Lives + 1, GameConfig.MaxLives);
            Heart = null;
            Sound.Coin();
        }
    }

    private void FinishLevel()
    {
        AddScore(100);
        Sound.Win();

        if (Level == GameConfig.MaxLevel)
        {
            State = GameState.Won;
            return;
        }

        Level++;
        ReturnToStart();
        SpawnCoins();
    }

    private void ReturnToStart()
    {
        PlayerX = GameConfig.PlayerStartX;
        PlayerZ = GameConfig.PlayerStartZ;
    }

    private void CheckCollision()
    {
        if (IsProtected)
            return;

        foreach (Car car in cars)
        {
            bool hitX = Math.Abs(PlayerX - car.X) <
                        (GameConfig.PlayerWidth + car.Length) / 2f;

            bool hitZ = Math.Abs(PlayerZ - car.Z) <
                        (GameConfig.PlayerDepth + car.Width) / 2f;

            if (hitX && hitZ)
            {
                LoseLife();
                return;
            }
        }
    }

    private static float LogSpeed(int lane) => lane == 0 ? 1.4f : -1.8f;

    /// <summary>أماكن الخشب بتتحسب من الزمن.</summary>
    public IEnumerable<Vector3> Logs()
    {
        for (int lane = 0; lane < 2; lane++)
        {
            for (int i = 0; i < 5; i++)
            {
                float x = (i * 7.2f + LogSpeed(lane) * logTime + 18f) % 36f;
                if (x < 0f)
                    x += 36f;

                yield return new Vector3(x - 18f, 0.08f, lane == 0 ? -6.4f : -7.6f);
            }
        }
    }

    private void CheckRiver(float time)
    {
        if (!IsPlaying || PlayerZ >= GameConfig.RiverNearZ || PlayerZ <= GameConfig.RiverFarZ)
            return;

        int lane = PlayerZ > GameConfig.RiverMidZ ? 0 : 1;

        foreach (Vector3 log in Logs())
        {
            bool sameLane = (log.Z > GameConfig.RiverMidZ ? 0 : 1) == lane;

            if (sameLane && Math.Abs(PlayerX - log.X) < GameConfig.LogLength / 2f)
            {
                // اللاعب بيتحرك مع الخشبة
                PlayerX += LogSpeed(lane) * time;

                if (Math.Abs(PlayerX) > GameConfig.WorldHalfWidth)
                    LoseLife();

                return;
            }
        }

        LoseLife();
    }

    private void LoseLife()
    {
        Lives--;
        Sound.Hit();

        if (Lives <= 0)
        {
            State = GameState.Lost;
            return;
        }

        ReturnToStart();
        protection = GameConfig.ProtectionTime;
    }

    private void AddScore(int points)
    {
        Score += points;

        if (Score <= HighScore)
            return;

        HighScore = Score;

        try { File.WriteAllText(ScoreFile, HighScore.ToString()); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static int LoadHighScore()
    {
        try
        {
            return int.TryParse(File.ReadAllText(ScoreFile), out int value) ? value : 0;
        }
        catch (IOException) { return 0; }
        catch (UnauthorizedAccessException) { return 0; }
    }

    public void Reset()
    {
        ReturnToStart();

        foreach (Car car in cars)
            car.Reset();

        Score = 0;
        Lives = GameConfig.StartLives;
        Level = 1;
        protection = 0f;
        logTime = 0f;
        SpawnCoins();

        State = GameState.Playing;
    }
}