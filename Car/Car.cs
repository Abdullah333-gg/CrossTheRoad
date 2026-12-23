using System;
using OpenTK.Mathematics;

namespace GameWorld;

public enum CarType
{
    Sedan,
    Hatchback,
    Pickup,
    Truck
}

public class Car
{
    private readonly float startX;

    public float X { get; private set; }
    public float Z { get; }
    public float Speed { get; }
    public float WheelAngle { get; private set; }
    public Vector3 Color { get; }
    public CarType Type { get; }

    /// <summary>اتجاه الحركة بيتحدد من إشارة السرعة (1 = يمين، -1 = شمال).</summary>
    public float Direction => Speed >= 0f ? 1f : -1f;

    // الأبعاد في مكان واحد، فالرسم والتصادم دايمًا متطابقين
    public float Length => Type == CarType.Truck ? 2.2f : 1.8f;
    public float Width => Type == CarType.Truck ? 1.05f : 0.9f;
    public float CabinLength => Type == CarType.Hatchback ? 0.85f : 0.95f;
    public float CabinHeight => Type == CarType.Truck ? 0.7f : 0.55f;

    public Car(float x, float z, float speed, Vector3 color, CarType type)
    {
        X = startX = x;
        Z = z;
        Speed = speed;
        Color = color;
        Type = type;
    }

    public void Update(float deltaTime, float speedScale)
    {
        X += Speed * speedScale * deltaTime;
        WheelAngle -= Math.Abs(Speed) * speedScale * deltaTime / 0.2f;

        // بنطرح طول اللفة كله عشان المسافة بين العربيات تفضل ثابتة
        if (X > GameConfig.CarWrapX)
            X -= 2f * GameConfig.CarWrapX;
        else if (X < -GameConfig.CarWrapX)
            X += 2f * GameConfig.CarWrapX;
    }

    public void Reset() => X = startX;
}