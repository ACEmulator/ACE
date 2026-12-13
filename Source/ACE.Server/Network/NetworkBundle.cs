using ACE.Server.Network.GameMessages;
using System.Collections.Generic;

namespace ACE.Server.Network
{

    internal class NetworkBundle
    {
        private bool propChanged;

        public bool NeedsSending => propChanged || messages.Count > 0;

        public bool HasMoreMessages => messages.Count > 0;

        public int MessageCount => messages.Count;

        private Queue<GameMessage> messages = new Queue<GameMessage>();

        private float clientTime = -1f;
        public float ClientTime
        {
            get => clientTime;
            set
            {
                clientTime = value;
                propChanged = true;
            }
        }

        /// <summary>
        /// When the EchoRequest that set ClientTime arrived, as a Stopwatch timestamp.<para />
        /// The EchoResponse reports how long the request was held before the reply went out.
        /// </summary>
        public long ClientTimeReceived { get; set; }

        private bool timeSync;
        public bool TimeSync
        {
            get => timeSync;
            set
            {
                timeSync = value;
                propChanged = true;
            }
        }

        private bool ackSeq;
        public bool SendAck
        {
            get => ackSeq;
            set
            {
                ackSeq = value;
                propChanged = true;
            }
        }

        public bool EncryptedChecksum { get; set; }

        public int CurrentSize { get; private set; }

        public void Enqueue(GameMessage message)
        {
            CurrentSize += (int)message.Data.Length;
            messages.Enqueue(message);
        }

        public GameMessage Dequeue()
        {
            return messages.Dequeue();
        }

        /// <summary>
        /// Makes the bundle as a new one is, so that it can be used again
        /// </summary>
        public void Reset()
        {
            messages.Clear();

            propChanged = false;
            clientTime = -1f;
            ClientTimeReceived = 0;
            timeSync = false;
            ackSeq = false;
            EncryptedChecksum = false;
            CurrentSize = 0;
        }
    }
}
