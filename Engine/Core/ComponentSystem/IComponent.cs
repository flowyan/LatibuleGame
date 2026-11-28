using Engine.Rendering;
using OpenTK.Windowing.Common;

namespace Engine.Core.ComponentSystem;

public interface IComponent : IDisposable
{
    public GameObject Parent { get; internal set; }
    public RenderLayer RenderLayer { get; }

    public void OnLoad(GameObject parent);

    public void OnUpdateFrame(FrameEventArgs args);

    public void OnRenderFrame(FrameEventArgs args);

    void IDisposable.Dispose()
    {
        GC.SuppressFinalize(this);
    }
}