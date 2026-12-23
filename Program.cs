using System;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;

internal class Program
{
    private static void Main()
    {
        var settings = new NativeWindowSettings
        {
            ClientSize = new Vector2i(1000, 700),
            Title = "Cross The Road 3D",
            API = ContextAPI.OpenGL,
            APIVersion = new Version(3, 3),
            Profile = ContextProfile.Core
        };

        using var game = new Core.Game(GameWindowSettings.Default, settings);
        game.Run();
    }
}