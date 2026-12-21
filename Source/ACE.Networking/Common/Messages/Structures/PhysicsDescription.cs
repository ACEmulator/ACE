using System.Collections.Generic;
using System.Numerics;

using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Where an object is, what it is doing and how it behaves as a body. It comes in the creation of an object.<para />
    /// A value that is null is not sent, and the flags that tell the client which values follow are made from which of them are set.<para />
    /// retail: PhysicsDesc::Pack, PhysicsDesc::UnPack
    /// </summary>
    public readonly record struct PhysicsDescription : IMessageStructure<PhysicsDescription>
    {
        /// <summary>
        /// The flags, the state and the sequences, with the padding after them.
        /// </summary>
        public static int MinSize => 28;

        public PhysicsState State { get; init; }

        /// <summary>
        /// What the object is doing.
        /// </summary>
        public MovementData? Movement { get; init; }

        /// <summary>
        /// Whether the movement is the object's own doing, and not the server's. Sent with <see cref="Movement"/>.
        /// </summary>
        public bool IsMovementAutonomous { get; init; }

        /// <summary>
        /// How an object that has no movement is placed: the frame of its animation that it is shown in.
        /// It is sent only when <see cref="Movement"/> is not.
        /// </summary>
        public Placement? Placement { get; init; }

        /// <summary>
        /// Where the object is. An object that is carried or worn has none.
        /// </summary>
        public WorldPosition? Position { get; init; }

        /// <summary>
        /// The table of its animations, in the dat files.
        /// </summary>
        public uint? MotionTableId { get; init; }

        public uint? SoundTableId { get; init; }

        /// <summary>
        /// The table of its effects, in the dat files.
        /// </summary>
        public uint? PhysicsScriptTableId { get; init; }

        /// <summary>
        /// Its model, in the dat files.
        /// </summary>
        public uint? SetupId { get; init; }

        /// <summary>
        /// The object that this one is held by, as a weapon is by a hand.
        /// </summary>
        public uint? ParentId { get; init; }

        /// <summary>
        /// Where on its parent the object is held. Sent with <see cref="ParentId"/>.
        /// </summary>
        public ParentLocation ParentLocation { get; init; }

        /// <summary>
        /// The objects that this one holds.
        /// </summary>
        public IReadOnlyList<ChildObject> Children { get; init; }

        /// <summary>
        /// The size of the object against its model's. The client takes 1 when it isn't sent.
        /// </summary>
        public float? Scale { get; init; }

        /// <summary>
        /// The client takes 0.95 when it isn't sent.
        /// </summary>
        public float? Friction { get; init; }

        /// <summary>
        /// The client takes 0.05 when it isn't sent.
        /// </summary>
        public float? Elasticity { get; init; }

        /// <summary>
        /// From 0, solid, to 1, not to be seen.
        /// </summary>
        public float? Translucency { get; init; }

        /// <summary>
        /// In metres a second.
        /// </summary>
        public Vector3? Velocity { get; init; }

        public Vector3? Acceleration { get; init; }

        /// <summary>
        /// How fast the object turns, in radians a second about each axis.
        /// </summary>
        public Vector3? AngularVelocity { get; init; }

        /// <summary>
        /// The effect that the object plays by itself.
        /// </summary>
        public PlayScript? DefaultScript { get; init; }

        public float? DefaultScriptIntensity { get; init; }

        /// <summary>
        /// The numbers that the object's later updates are told apart by. They are always sent.
        /// </summary>
        public ObjectSequences Sequences { get; init; }

        /// <summary>
        /// The writer must be at a multiple of 4 bytes into its message.
        /// </summary>
        public void Write(ref MessageWriter writer)
        {
            // The flag for the sequences is never set, by retail's servers or by anyone since, though the sequences are always sent
            var flags = PhysicsDescriptionFlag.None;

            if (Movement != null)
                flags |= PhysicsDescriptionFlag.Movement;
            else if (Placement != null)
                flags |= PhysicsDescriptionFlag.AnimationFrame;

            if (Position != null)
                flags |= PhysicsDescriptionFlag.Position;

            if (MotionTableId != null)
                flags |= PhysicsDescriptionFlag.MTable;

            if (SoundTableId != null)
                flags |= PhysicsDescriptionFlag.STable;

            if (PhysicsScriptTableId != null)
                flags |= PhysicsDescriptionFlag.PeTable;

            if (SetupId != null)
                flags |= PhysicsDescriptionFlag.CSetup;

            if (ParentId != null)
                flags |= PhysicsDescriptionFlag.Parent;

            if (Children != null)
                flags |= PhysicsDescriptionFlag.Children;

            if (Scale != null)
                flags |= PhysicsDescriptionFlag.ObjScale;

            if (Friction != null)
                flags |= PhysicsDescriptionFlag.Friction;

            if (Elasticity != null)
                flags |= PhysicsDescriptionFlag.Elasticity;

            if (Translucency != null)
                flags |= PhysicsDescriptionFlag.Translucency;

            if (Velocity != null)
                flags |= PhysicsDescriptionFlag.Velocity;

            if (Acceleration != null)
                flags |= PhysicsDescriptionFlag.Acceleration;

            if (AngularVelocity != null)
                flags |= PhysicsDescriptionFlag.Omega;

            if (DefaultScript != null)
                flags |= PhysicsDescriptionFlag.DefaultScript;

            if (DefaultScriptIntensity != null)
                flags |= PhysicsDescriptionFlag.DefaultScriptIntensity;

            writer.WriteUInt32((uint)flags);
            writer.WriteUInt32((uint)State);

            if (Movement != null)
            {
                // The movement is sent with its length before it, which is known only once it is written
                var lengthAt = writer.Length;

                writer.WriteUInt32(0);
                Movement.GetValueOrDefault().Write(ref writer);
                writer.WriteUInt32At(lengthAt, (uint)(writer.Length - lengthAt - 4));
                writer.WriteUInt32((uint)(IsMovementAutonomous ? 1 : 0));
            }
            else if (Placement != null)
                writer.WriteUInt32((uint)Placement.GetValueOrDefault());

            if (Position != null)
                writer.WritePosition(Position.GetValueOrDefault());

            if (MotionTableId != null)
                writer.WriteUInt32(MotionTableId.GetValueOrDefault());

            if (SoundTableId != null)
                writer.WriteUInt32(SoundTableId.GetValueOrDefault());

            if (PhysicsScriptTableId != null)
                writer.WriteUInt32(PhysicsScriptTableId.GetValueOrDefault());

            if (SetupId != null)
                writer.WriteUInt32(SetupId.GetValueOrDefault());

            if (ParentId != null)
            {
                writer.WriteUInt32(ParentId.GetValueOrDefault());
                writer.WriteUInt32((uint)ParentLocation);
            }

            if (Children != null)
                writer.WriteList(Children);

            if (Scale != null)
                writer.WriteSingle(Scale.GetValueOrDefault());

            if (Friction != null)
                writer.WriteSingle(Friction.GetValueOrDefault());

            if (Elasticity != null)
                writer.WriteSingle(Elasticity.GetValueOrDefault());

            if (Translucency != null)
                writer.WriteSingle(Translucency.GetValueOrDefault());

            if (Velocity != null)
                writer.WriteVector3(Velocity.GetValueOrDefault());

            if (Acceleration != null)
                writer.WriteVector3(Acceleration.GetValueOrDefault());

            if (AngularVelocity != null)
                writer.WriteVector3(AngularVelocity.GetValueOrDefault());

            if (DefaultScript != null)
                writer.WriteUInt32((uint)DefaultScript.GetValueOrDefault());

            if (DefaultScriptIntensity != null)
                writer.WriteSingle(DefaultScriptIntensity.GetValueOrDefault());

            Sequences.Write(ref writer);
            writer.Align();
        }

        /// <summary>
        /// The reader must be at a multiple of 4 bytes into its message.
        /// </summary>
        public static PhysicsDescription Read(ref MessageReader reader)
        {
            var flags = (PhysicsDescriptionFlag)reader.ReadUInt32();
            var state = (PhysicsState)reader.ReadUInt32();

            MovementData? movement = null;
            Placement? placement = null;
            var isMovementAutonomous = false;

            if ((flags & PhysicsDescriptionFlag.Movement) != 0)
            {
                var length = reader.ReadUInt32();

                // retail: the movement and what follows it are there only when its length is not zero
                if (length != 0)
                {
                    var start = reader.Position;

                    movement = MovementData.Read(ref reader);

                    if (reader.Position - start != length)
                        reader.Fail();

                    isMovementAutonomous = reader.ReadUInt32() != 0;
                }
            }
            else if ((flags & PhysicsDescriptionFlag.AnimationFrame) != 0)
                placement = (Placement)reader.ReadUInt32();

            var position = (flags & PhysicsDescriptionFlag.Position) != 0 ? reader.ReadPosition() : (WorldPosition?)null;
            var motionTableId = (flags & PhysicsDescriptionFlag.MTable) != 0 ? reader.ReadUInt32() : (uint?)null;
            var soundTableId = (flags & PhysicsDescriptionFlag.STable) != 0 ? reader.ReadUInt32() : (uint?)null;
            var physicsScriptTableId = (flags & PhysicsDescriptionFlag.PeTable) != 0 ? reader.ReadUInt32() : (uint?)null;
            var setupId = (flags & PhysicsDescriptionFlag.CSetup) != 0 ? reader.ReadUInt32() : (uint?)null;
            uint? parentId = null;
            var parentLocation = default(ParentLocation);

            if ((flags & PhysicsDescriptionFlag.Parent) != 0)
            {
                parentId = reader.ReadUInt32();
                parentLocation = (ParentLocation)reader.ReadUInt32();
            }

            var children = (flags & PhysicsDescriptionFlag.Children) != 0 ? reader.ReadList<ChildObject>() : null;
            var scale = (flags & PhysicsDescriptionFlag.ObjScale) != 0 ? reader.ReadSingle() : (float?)null;
            var friction = (flags & PhysicsDescriptionFlag.Friction) != 0 ? reader.ReadSingle() : (float?)null;
            var elasticity = (flags & PhysicsDescriptionFlag.Elasticity) != 0 ? reader.ReadSingle() : (float?)null;
            var translucency = (flags & PhysicsDescriptionFlag.Translucency) != 0 ? reader.ReadSingle() : (float?)null;
            var velocity = (flags & PhysicsDescriptionFlag.Velocity) != 0 ? reader.ReadVector3() : (Vector3?)null;
            var acceleration = (flags & PhysicsDescriptionFlag.Acceleration) != 0 ? reader.ReadVector3() : (Vector3?)null;
            var angularVelocity = (flags & PhysicsDescriptionFlag.Omega) != 0 ? reader.ReadVector3() : (Vector3?)null;
            var defaultScript = (flags & PhysicsDescriptionFlag.DefaultScript) != 0 ? (PlayScript)reader.ReadUInt32() : (PlayScript?)null;
            var defaultScriptIntensity = (flags & PhysicsDescriptionFlag.DefaultScriptIntensity) != 0 ? reader.ReadSingle() : (float?)null;

            var sequences = ObjectSequences.Read(ref reader);

            reader.Align();

            return new PhysicsDescription
            {
                State = state,
                Movement = movement,
                IsMovementAutonomous = isMovementAutonomous,
                Placement = placement,
                Position = position,
                MotionTableId = motionTableId,
                SoundTableId = soundTableId,
                PhysicsScriptTableId = physicsScriptTableId,
                SetupId = setupId,
                ParentId = parentId,
                ParentLocation = parentLocation,
                Children = children,
                Scale = scale,
                Friction = friction,
                Elasticity = elasticity,
                Translucency = translucency,
                Velocity = velocity,
                Acceleration = acceleration,
                AngularVelocity = angularVelocity,
                DefaultScript = defaultScript,
                DefaultScriptIntensity = defaultScriptIntensity,
                Sequences = sequences,
            };
        }
    }
}
