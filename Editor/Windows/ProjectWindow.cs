using System.Reflection;
using Editor.Core.Types;
using Engine;
using Engine.Core;
using Engine.Core.ComponentSystem;
using Engine.Core.Types;
using ImGuiNET;
using OpenTK.Windowing.Common;

namespace Editor.Windows;

public sealed class ProjectWindow : IEditorWindow, IDisposable
{
    public string Title => "Project";
    public EditorWindowSlot Slot => EditorWindowSlot.BottomFullWidth;

    private List<Type> prefabs = [];

    public ProjectWindow()
    {
        foreach (var gameObject in Assembly.GetExecutingAssembly().GetTypes()
                     .Where(t => t.GetInterfaces().Contains(typeof(IPrefab)))
                     .ToList())
        {
            Logger.LogWarning($"Loaded prefab: {gameObject.Name}");
            prefabs.Add(gameObject);
        }
    }

    public void Render(FrameEventArgs e)
    {
        ImGui.BeginChild("##editor-project-prefabs", new System.Numerics.Vector2(0, -ImGui.GetFrameHeightWithSpacing()));
        foreach (var prefab in prefabs)
        {
            if (ImGui.Button(prefab.Name))
            {
                // TODO: needs constructor params, implement a modal where you can input params etc to create it
                var go = Activator.CreateInstance(prefab) as GameObject;
                go?.Transform.Position = LatibuleEngine.Camera.Position;
                LatibuleEngine.Map.AddObject(go);
            }
        }
        ImGui.EndChild();
    }

    public void Update(FrameEventArgs e)
    {
    }

    public void Dispose()
    {
    }
}