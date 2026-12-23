namespace GameWorld;

/// <summary>
/// كل الأرقام الثابتة في اللعبة في مكان واحد.
/// </summary>
public static class GameConfig
{
    // اللاعب
    public const float PlayerStartX = 0f;
    public const float PlayerStartZ = 5.5f;
    public const float PlayerWidth = 0.55f;
    public const float PlayerDepth = 0.55f;
    public const float PlayerSpeed = 5f;

    // حدود العالم
    public const float WorldHalfWidth = 8f;
    public const float WorldHalfDepth = 6.5f;

    // خط الفوز
    public const float GoalZ = -8.7f;
    public const float MinZ = -9.3f;

    // النهر والخشب
    public const float RiverNearZ = -5.8f;
    public const float RiverMidZ = -7f;
    public const float RiverFarZ = -8.2f;
    public const float LogLength = 4.2f;
    public const int MaxLives = 5;

    // العربيات
    public const float CarWrapX = 18f;

    // الأرواح والمستويات
    public const int StartLives = 3;
    public const int MaxLevel = 5;
    public const float SpeedStep = 0.2f;
    public const float ProtectionTime = 1.5f;

    // أقصى زمن للفريم الواحد (يمنع الـ Tunneling وقت التهنيج)
    public const float MaxFrameTime = 0.1f;

    // الكاميرا
    public const float MinViewWidth = 20f;
    public const float MinViewHeight = 18f;
}