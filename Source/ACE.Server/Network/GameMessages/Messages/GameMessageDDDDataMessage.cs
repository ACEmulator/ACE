
using System;

using ACE.DatLoader;
using ACE.Server.Managers;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageDDDDataMessage;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageDDDDataMessage : GameMessage
    {
        public GameMessageDDDDataMessage(uint datFileId, DatDatabaseType datDatabaseType)
            : base(GameMessageOpcode.DDD_DataMessage, GameMessageGroup.DatabaseQueue, Build(datFileId, datDatabaseType))
        {
        }

        private static byte[] Build(uint datFileId, DatDatabaseType datDatabaseType)
        {
            var datFileType = 0;
            var datFileID = 0;

            switch (datDatabaseType)
            {
                case DatDatabaseType.Portal:

                    datFileType = 0;
                    datFileID = 1;

                    break;

                case DatDatabaseType.Cell:

                    datFileType = 1;
                    datFileID = 2;

                    break;

                case DatDatabaseType.Language:

                    datFileType = 1;
                    datFileID = 3;

                    break;

                case DatDatabaseType.HighRes:

                    datFileType = DDDManager.HiFi_String_As_Int; // HiFi
                    datFileID = 1;

                    break;
            }

            var datFileContents = DDDManager.TryGetDatFileContentsForTransmission(datFileId, datDatabaseType, out var datFile, out var isCompressed);

            if (datFileContents == null)
            {
                // do something here?
                return BitConverter.GetBytes((uint)GameMessageOpcode.DDD_DataMessage);
            }

            return BuildMessage(new Definition(
                datFileType,
                datFileID,
                (uint)datFile.GetFileType(datDatabaseType),
                datFile.ObjectId,
                datFile.Iteration,
                isCompressed,
                3,
                datFileContents));
        }
    }
}
