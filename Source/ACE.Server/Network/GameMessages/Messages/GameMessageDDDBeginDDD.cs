using System.Collections.Generic;

using ACE.DatLoader;
using ACE.Networking.Common.Messages.Structures;
using ACE.Server.Managers;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageDDDBeginDDD;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageDDDBeginDDD : GameMessage
    {
        /// <param name="totalMissingIterations">Not used: the message has the number that missingIterations holds.</param>
        public GameMessageDDDBeginDDD(uint totalMissingIterations, uint totalFileSize, Dictionary<DatDatabaseType, Dictionary<uint, List<uint>>> missingIterations)
            : base(GameMessageOpcode.DDD_BeginDDD, GameMessageGroup.DatabaseQueue, Build(totalFileSize, missingIterations))
        {
        }

        private static byte[] Build(uint totalFileSize, Dictionary<DatDatabaseType, Dictionary<uint, List<uint>>> missingIterations)
        {
            var list = new List<MissingIteration>();

            // PCAPs show iterations list order was Portal, Language, Cell
            AddIterations(list, missingIterations, DatDatabaseType.Portal, 0, 1);
            AddIterations(list, missingIterations, DatDatabaseType.Language, 1, 3);
            AddIterations(list, missingIterations, DatDatabaseType.Cell, 1, 2);
            AddIterations(list, missingIterations, DatDatabaseType.HighRes, DDDManager.HiFi_String_As_Int, 1);

            return BuildMessage(new Definition(totalFileSize, list));
        }

        private static void AddIterations(List<MissingIteration> list, Dictionary<DatDatabaseType, Dictionary<uint, List<uint>>> missingIterations, DatDatabaseType datDatabaseType, int fileType, int fileId)
        {
            if (!missingIterations.TryGetValue(datDatabaseType, out var iterations))
                return;

            // PCAPs show Cell updates were purges only, while the other two were downloads
            var isPurge = datDatabaseType == DatDatabaseType.Cell;

            foreach (var iteration in iterations)
                list.Add(new MissingIteration(fileType, fileId, iteration.Key, isPurge ? null : iteration.Value, isPurge ? iteration.Value : null));
        }
    }
}
