using Engine.Core;
using Engine.Core.Types;
using Engine.Data;
using Engine.Data.Sound;
using JetBrains.Annotations;

namespace Engine.Commands;

[UsedImplicitly]
public class ListSounds : ICommand
{
    public string Name { get; } = "sounds";
    public List<string> Aliases { get; } = [];
    public string Usage { get; } = "sounds";

    public Task Execute(string[] args)
    {
        var list = "";
        foreach (var s in Asseteer.LoadedSoundsList)
        {
            list += $"- {s.Key}";
            list += "\n";
        }

        DevConsole.CommandLog(list);
        return Task.CompletedTask;
    }
}