using Engine.Core;
using Engine.Core.Types;
using Engine.Data;
using JetBrains.Annotations;

namespace Engine.Commands;

[UsedImplicitly]
public class PlaySound : ICommand
{
    public string Name { get; } = "playsound";
    public List<string> Aliases { get; } = ["play_sound"];
    public string Usage { get; } = "playsound <soundpath>";

    public Task Execute(string[] args)
    {
        if (args.Length == 1)
        {
            DevConsole.CommandLog($"[ERROR] {Name}: missing argument");
            return Task.CompletedTask;
        }

        var soundPath = args[1];
        Asseteer.PlaySoundByString(soundPath);
        DevConsole.CommandLog($"Playing '{soundPath}'");
        return Task.CompletedTask;
    }
}