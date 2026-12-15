using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The game client's physics constants.
    /// </summary>
    public static class PhysicsGlobals
    {
        /// <summary>
        /// The client's tolerance: two lengths closer than this are the same.
        /// </summary>
        public const float Epsilon = 0.0002f;

        public const float EpsilonSq = Epsilon * Epsilon;

        public const float Gravity = -9.8f;

        public const float DefaultFriction = 0.95f;

        public const float DefaultElasticity = 0.05f;

        public const float DefaultTranslucency = 0.0f;

        public const float DefaultMass = 1.0f;

        public const float DefaultScale = 1.0f;

        public const PhysicsState DefaultState = PhysicsState.EdgeSlide | PhysicsState.LightingOn | PhysicsState.Gravity | PhysicsState.ReportCollisions;

        public const float MaxElasticity = 0.1f;

        public const float MaxVelocity = 50.0f;

        public const float MaxVelocitySquared = MaxVelocity * MaxVelocity;

        public const float SmallVelocity = 0.25f;

        public const float SmallVelocitySquared = SmallVelocity * SmallVelocity;

        /// <summary>
        /// The shortest time that is worth a step: one frame at 30 a second.
        /// </summary>
        public const float MinQuantum = 1.0f / 30.0f;

        /// <summary>
        /// The longest step. The client's is 0.2 s. ACE's server has run with 0.1 s since it found turns in a move-to to misbehave at 0.2.
        /// </summary>
        public const float MaxQuantum = 0.1f;

        /// <summary>
        /// A time since the last update so long that the client drops it and takes no step.
        /// </summary>
        public const float HugeQuantum = 2.0f;

        /// <summary>
        /// The least a surface's normal may point up for a falling object to land on it.
        /// </summary>
        public const float LandingZ = 0.0871557f;

        /// <summary>
        /// The least a surface's normal may point up for the surface to be walked on.
        /// </summary>
        public const float FloorZ = 0.66417414618662751f;

        public const float DummySphereRadius = 0.1f;

        public const float DefaultStepHeight = 0.01f;
    }
}
