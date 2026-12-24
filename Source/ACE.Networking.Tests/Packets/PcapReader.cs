using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;

namespace ACE.Networking.Tests.Packets
{
    /// <summary>
    /// Reads the IPv4 UDP datagrams out of a classic pcap file.
    /// </summary>
    internal static class PcapReader
    {
        public static IEnumerable<CapturedDatagram> Read(string path)
        {
            var data = File.ReadAllBytes(path);

            if (data.Length < 24)
                throw new InvalidDataException($"{path} is too short to be a pcap file.");

            var magic = BinaryPrimitives.ReadUInt32LittleEndian(data);

            if (magic != 0xA1B2C3D4 && magic != 0xA1B23C4D)
                throw new InvalidDataException($"{path} is not a little-endian pcap file.");

            var linkType = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(20));
            var offset = 24;

            while (offset + 16 <= data.Length)
            {
                var length = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + 8));
                var frame = offset + 16;

                // A capture that was cut off in the middle of a record ends there
                if (length < 0 || length > data.Length - frame)
                    yield break;

                offset = frame + length;

                // Ethernet, raw IP, or Linux cooked
                int ip;

                if (linkType == 1)
                {
                    if (length < 14 || BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(frame + 12)) != 0x0800)
                        continue;

                    ip = frame + 14;
                }
                else if (linkType == 101 || linkType == 12)
                    ip = frame;
                else if (linkType == 113)
                    ip = frame + 16;
                else
                    throw new InvalidDataException($"{path} has link type {linkType}, which this reader doesn't know.");

                // An IPv4 header and a UDP header at the least, and UDP as the protocol
                if (offset - ip < 28 || data[ip] >> 4 != 4 || data[ip + 9] != 17)
                    continue;

                var udp = ip + (data[ip] & 0x0F) * 4;

                if (udp + 8 > offset)
                    continue;

                var payloadLength = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(udp + 4)) - 8;

                if (payloadLength < 0 || udp + 8 + payloadLength > offset)
                    continue;

                yield return new CapturedDatagram
                {
                    SourcePort = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(udp)),
                    DestinationPort = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(udp + 2)),
                    Payload = data.AsSpan(udp + 8, payloadLength).ToArray(),
                };
            }
        }
    }
}
