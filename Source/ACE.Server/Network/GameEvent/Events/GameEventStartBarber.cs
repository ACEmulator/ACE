using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventStartBarber;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventStartBarber : GameEventMessage
    {
        public const uint EmpyreanMaleMotionDID   = 0x0900020E;
        public const uint EmpyreanFemaleMotionDID = 0x0900020D;

        public GameEventStartBarber(Session session)
            : base(GameEventType.StartBarber, GameMessageGroup.UIQueue, session, Build(session))
        {
        }

        private static byte[] Build(Session session)
        {
            var player = session.Player;

            // option1 - specifies the toggle option for some races, such as floating empyrean or flaming head on undead
            // 0 = using the "default" animation (normal running for most, float for empyrean)
            // 1 = using the "bound/running" animation for empyrean
            var option1 = player.MotionTableId == EmpyreanFemaleMotionDID || player.MotionTableId == EmpyreanMaleMotionDID ? 1 : 0;

            return BuildEvent(session, new Definition(
                player.PaletteBaseDID ?? 0,
                player.HeadObjectDID ?? 0,
                player.Character.HairTexture,
                player.Character.DefaultHairTexture,
                player.EyesTextureDID ?? 0,
                player.DefaultEyesTextureDID ?? 0,
                player.NoseTextureDID ?? 0,
                player.DefaultNoseTextureDID ?? 0,
                player.MouthTextureDID ?? 0,
                player.DefaultMouthTextureDID ?? 0,
                player.SkinPaletteDID ?? 0,
                player.HairPaletteDID ?? 0,
                player.EyesPaletteDID ?? 0,
                player.SetupTableId,
                option1,
                0));    // option2 - seems to be unused
        }
    }
}
