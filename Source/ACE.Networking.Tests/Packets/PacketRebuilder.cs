using System;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Packets
{
    /// <summary>
    /// Writes a parsed packet again with <see cref="PacketWriter"/>, from nothing but what <see cref="InboundPacket"/> read.<para />
    /// When the result is the datagram that was parsed, the reader and the writer agree on every byte of it.
    /// </summary>
    internal static class PacketRebuilder
    {
        /// <summary>
        /// The writer has no method for LogonServerAddr and EmptyHeader1, which nobody sends.
        /// It takes a login request only alone, and no packet over the size that a sender keeps to.
        /// </summary>
        public static bool CanRebuild(in InboundPacket packet)
        {
            if (packet.Has(PacketHeaderFlags.LogonServerAddr | PacketHeaderFlags.EmptyHeader1))
                return false;

            const PacketHeaderFlags packetFlags = PacketHeaderFlags.Retransmission | PacketHeaderFlags.EncryptedChecksum;

            if (packet.Has(PacketHeaderFlags.LoginRequest) && (packet.Flags & ~packetFlags) != PacketHeaderFlags.LoginRequest)
                return false;

            return packet.Size <= WireFormat.MaxPayloadSize;
        }

        public static byte[] Rebuild(in InboundPacket packet)
        {
            if (!CanRebuild(packet))
                throw new NotSupportedException($"A packet of {packet.Size} bytes with the flags {packet.Flags} can't be written again.");

            var buffer = new byte[WireFormat.MaxDatagramSize];
            var writer = new PacketWriter(buffer);

            if (packet.Has(PacketHeaderFlags.ServerSwitch))
                writer.WriteServerSwitch(packet.ServerSwitchSequence, packet.ServerSwitchType);

            if (packet.Has(PacketHeaderFlags.Referral))
                writer.WriteReferral(packet.Referral);

            if (packet.Has(PacketHeaderFlags.RequestRetransmit))
                writer.WriteRetransmitRequest(ToArray(packet.RetransmitRequest));

            if (packet.Has(PacketHeaderFlags.RejectRetransmit))
                writer.WriteRetransmitReject(ToArray(packet.RetransmitReject));

            if (packet.Has(PacketHeaderFlags.AckSequence))
                writer.WriteAck(packet.AckSequence);

            if (packet.Has(PacketHeaderFlags.Disconnect))
                writer.WriteDisconnect();

            if (packet.Has(PacketHeaderFlags.LoginRequest))
                writer.WriteLoginRequest(packet.LoginRequest);

            if (packet.Has(PacketHeaderFlags.WorldLoginRequest))
                writer.WriteWorldLoginRequest(packet.WorldLoginRequest);

            if (packet.Has(PacketHeaderFlags.ConnectRequest))
                writer.WriteConnectRequest(packet.ConnectRequest);

            if (packet.Has(PacketHeaderFlags.ConnectResponse))
                writer.WriteConnectResponse(packet.ConnectResponse);

            if (packet.Has(PacketHeaderFlags.NetError))
                writer.WriteNetError(packet.NetErrorStringId, packet.NetErrorTableId);

            if (packet.Has(PacketHeaderFlags.NetErrorDisconnect))
                writer.WriteNetErrorDisconnect(packet.NetErrorDisconnectStringId, packet.NetErrorDisconnectTableId);

            if (packet.Has(PacketHeaderFlags.CICMDCommand))
                writer.WriteCommand(packet.Command, packet.CommandParameter);

            if (packet.Has(PacketHeaderFlags.TimeSync))
                writer.WriteTimeSync(packet.TimeSync);

            if (packet.Has(PacketHeaderFlags.EchoRequest))
                writer.WriteEchoRequest(packet.EchoRequestTime);

            if (packet.Has(PacketHeaderFlags.EchoResponse))
                writer.WriteEchoResponse(packet.EchoResponseTime, packet.EchoResponseHoldingTime);

            if (packet.Has(PacketHeaderFlags.Flow))
                writer.WriteFlow(packet.FlowBytes, packet.FlowInterval);

            foreach (var fragment in packet.GetFragments())
                writer.WriteFragment(fragment.Sequence, fragment.Id, fragment.Count, fragment.Index, fragment.Queue, fragment.Data);

            uint? key = packet.Has(PacketHeaderFlags.EncryptedChecksum) ? packet.ChecksumKey : null;

            var length = writer.Finish(packet.Sequence, packet.Id, packet.Time, packet.Iteration, key, packet.Has(PacketHeaderFlags.Retransmission));

            return buffer.AsSpan(0, length).ToArray();
        }

        public static uint[] ToArray(SequenceList list)
        {
            var sequences = new uint[list.Count];

            for (var i = 0; i < sequences.Length; i++)
                sequences[i] = list[i];

            return sequences;
        }
    }
}
