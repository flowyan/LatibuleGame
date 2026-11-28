using Engine.Core.ComponentSystem;
using Engine.Data;
using Engine.Data.Shaders;
using Engine.Rendering.Helpers;
using Engine.Rendering.Renderer;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;

namespace Engine.Components;

public class ShapeRendererComponent(Shape shape) : BaseComponent
{
    private ShapeRenderer _renderer = null!;

    public override void OnLoad(GameObject gameObject)
    {
        base.OnLoad(gameObject);

        var shaderComponent = gameObject.Get<ShaderComponent>() ?? new ShaderComponent(Asseteer.GetShader(EngineShaders.DefaultShader));
        var textureComponent = gameObject.Get<TextureComponent>();

        _renderer = new ShapeRenderer(
            shaderComponent.Shader,
            shape,
            Parent.Transform,
            textureComponent?.Textures[0],
            textureComponent?.UVScale ?? Vector2.One,
            textureComponent?.UVRotation ?? 0f
        );
    }

    public override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);
        _renderer.Render();
    }

    public override void Dispose()
    {
        base.Dispose();
        _renderer.Dispose();
    }
}