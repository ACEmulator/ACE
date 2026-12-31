using ACE.Entity;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Server.Network.Structure
{
    public static class CharacterCreateInfoExtensions
    {
        /// <summary>
        /// The character that a player made, as the game code takes it.
        /// </summary>
        public static CharacterCreateInfo ToCharacterCreateInfo(this in CharacterGenerationResult character)
        {
            var info = new CharacterCreateInfo
            {
                Heritage = character.Heritage,
                Gender = character.Gender,

                TemplateOption = character.Template,

                StrengthAbility = character.Strength,
                EnduranceAbility = character.Endurance,
                CoordinationAbility = character.Coordination,
                QuicknessAbility = character.Quickness,
                FocusAbility = character.Focus,
                SelfAbility = character.Self,

                CharacterSlot = character.Slot,
                ClassId = character.ClassId,

                Name = character.Name,

                StartArea = character.StartArea,

                IsAdmin = character.IsAdmin,
                IsSentinel = character.IsEnvoy,
            };

            info.SkillAdvancementClasses.AddRange(character.Skills);

            var from = character.Appearance;
            var to = info.Appearance;

            to.Eyes = from.Eyes;
            to.Nose = from.Nose;
            to.Mouth = from.Mouth;
            to.HairColor = from.HairColor;
            to.EyeColor = from.EyeColor;
            to.HairStyle = from.HairStyle;
            to.HeadgearStyle = from.HeadgearStyle;
            to.HeadgearColor = from.HeadgearColor;
            to.ShirtStyle = from.ShirtStyle;
            to.ShirtColor = from.ShirtColor;
            to.PantsStyle = from.TrousersStyle;
            to.PantsColor = from.TrousersColor;
            to.FootwearStyle = from.FootwearStyle;
            to.FootwearColor = from.FootwearColor;
            to.SkinHue = from.SkinShade;
            to.HairHue = from.HairShade;
            to.HeadgearHue = from.HeadgearShade;
            to.ShirtHue = from.ShirtShade;
            to.PantsHue = from.TrousersShade;
            to.FootwearHue = from.FootwearShade;

            return info;
        }
    }
}
