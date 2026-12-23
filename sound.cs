using System;
using System.Threading.Tasks;

namespace GameWorld;

/// <summary>أصوات بسيطة بالـ Beep (ويندوز بس).</summary>
public static class Sound
{
    public static void Coin() => Play((1200, 80));
    public static void Hit() => Play((250, 250));
    public static void Win() => Play((700, 100), (900, 100), (1200, 180));

    private static void Play(params (int Frequency, int Duration)[] notes) =>
        Task.Run(() =>
        {
            if (!OperatingSystem.IsWindows())
                return;

            foreach (var note in notes)
                Console.Beep(note.Frequency, note.Duration);
        });
}
