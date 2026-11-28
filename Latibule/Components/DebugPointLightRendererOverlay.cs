using System.Drawing;
using Engine;
using Engine.Core;
using Engine.Core.ComponentSystem;
using Engine.Core.Types;
using Engine.Data;
using Engine.Data.Textures;
using Engine.Physics;
using Engine.Rendering;
using Engine.Rendering.Renderer;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;

namespace Latibule.Components;

public class DebugPointLightRendererOverlay : BaseComponent
{
    private Texture2D _pointLightTexture;
    private BoxOutlineRenderer _outlineRenderer;

    public override void OnLoad(GameObject gameObject)
    {
        base.OnLoad(gameObject);
        RenderLayer = RenderLayer.Transparent;
        _pointLightTexture = Asseteer.GetTexture(EngineTextures.Icon.pointlight);
        _outlineRenderer = new BoxOutlineRenderer();
    }

    public override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);
        if (!EngineStates.EnabledDebugOverlays[DebugOverlayType.PointLights]) return;

        foreach (var light in LatibuleEngine.Map.Lights)
        {
            if (light is null) continue;
            var box = Box.CreateFromCenterAndSize(light.Position, new Vector3(0.25f));
            _outlineRenderer.Render(box, Color.DeepPink);

            var _icon = new BillboardImageRenderer(new Transform(light.Position, new Vector3(0.25f)), _pointLightTexture);
            _icon.Render();

            // var _pointLightText = new WorldTextRenderer(new Transform(light.Position), new WorldTextRendererOptions()
            // {
            //     text = "LIGHT",
            //     fontSize = 24,
            //     color = FSColor.DeepPink,
            //     billboard = BillboardEnum.Full,
            //     fontSystemEffect = FontSystemEffect.Stroked,
            //     effectAmount = 2
            // });
            // _pointLightText.Render();
        }
    }

    public override void Dispose()
    {
        base.Dispose();
    }
}