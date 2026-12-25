using System;
using System.Collections.Generic;

using ACE.Common;
using ACE.Database.Models.Shard;
using ACE.Networking.Common.Messages.Structures;
using ACE.Server.Managers;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageCharacterList;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageCharacterList : GameMessage
    {
        public GameMessageCharacterList(List<Character> characters, Session session)
            : base(GameMessageOpcode.CharacterList, GameMessageGroup.UIQueue, Build(characters, session))
        {
        }

        private static byte[] Build(List<Character> characters, Session session)
        {
            var identities = new List<CharacterIdentity>();

            foreach (var character in characters)
            {
                var name = character.Name;

                if (ConfigManager.Config.Server.Accounts.OverrideCharacterPermissions && session.AccessLevel > ACE.Entity.Enum.AccessLevel.Advocate)
                    name = "+" + name;
                else if (!ConfigManager.Config.Server.Accounts.OverrideCharacterPermissions && character.IsPlussed)
                    name = "+" + name;

                // TODO: handle this better for char_delete_time=0
                var secondsGreyedOut = character.DeleteTime != 0ul ? (uint)Math.Max(1, Time.GetUnixTime() - character.DeleteTime) : 0u;

                identities.Add(new CharacterIdentity(character.Id, name, secondsGreyedOut));
            }

            return BuildMessage(new Definition(
                0,
                identities,
                null,
                (uint)PropertyManager.GetLong("max_chars_per_account").Item,
                session.Account,
                PropertyManager.GetBool("use_turbine_chat").Item,
                HasThroneOfDestiny: true));
        }
    }
}
