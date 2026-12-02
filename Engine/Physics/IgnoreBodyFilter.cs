using JoltPhysicsSharp;

namespace Engine.Physics;

public sealed class IgnoreBodyFilter(BodyID ignored) : BodyFilter
{
    protected override bool ShouldCollide(BodyID bodyID) => bodyID != ignored;
    protected override bool ShouldCollideLocked(Body body) => body.ID != ignored;
}