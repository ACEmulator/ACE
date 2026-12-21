using System;
using System.Buffers.Binary;

namespace ACE.Networking.Common.Packets
{
    /// <summary>
    /// What a login request carries: the client's version, then the account and what proves it.<para />
    /// The texts are the bytes of the packet, in the client's code page (Windows-1252).<para />
    /// retail: CLogonHeader::CreateFromData, NetAuthenticator::StreamPack
    /// </summary>
    public ref struct LoginRequestHeader
    {
        /// <summary>
        /// "1802" from the last retail client
        /// </summary>
        public ReadOnlySpan<byte> ClientVersion;

        public NetAuthType AuthType;
        public uint AuthFlags;
        public uint Timestamp;
        public ReadOnlySpan<byte> Account;

        /// <summary>
        /// Empty from a retail client
        /// </summary>
        public ReadOnlySpan<byte> AccountToLoginAs;

        /// <summary>
        /// The password of <see cref="NetAuthType.AccountPassword"/>, or the ticket of <see cref="NetAuthType.GlsTicket"/>. Empty with any other type.
        /// </summary>
        public ReadOnlySpan<byte> Secret;

        /// <summary>
        /// Reads the header. False when its lengths don't fit what is there.
        /// </summary>
        public static bool TryParse(ReadOnlySpan<byte> bytes, out LoginRequestHeader header)
        {
            header = default;

            if (!TryTakeString16(ref bytes, out header.ClientVersion) || bytes.Length < 16)
                return false;

            // The length of everything behind it
            if (BinaryPrimitives.ReadUInt32LittleEndian(bytes) != (uint)bytes.Length - 4)
                return false;

            header.AuthType = (NetAuthType)BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(4));
            header.AuthFlags = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(8));
            header.Timestamp = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(12));

            bytes = bytes.Slice(16);

            if (!TryTakeString16(ref bytes, out header.Account) || !TryTakeString16(ref bytes, out header.AccountToLoginAs))
                return false;

            if (header.AuthType != NetAuthType.AccountPassword && header.AuthType != NetAuthType.GlsTicket)
                return true;

            return TryTakeString32(ref bytes, out header.Secret) && bytes.IsEmpty;
        }

        /// <summary>
        /// Writes the header of a login with an account and a password, and returns its length.
        /// </summary>
        /// <exception cref="ArgumentException">It doesn't fit in <paramref name="destination"/>, which for a packet is <see cref="WireFormat.MaxPayloadSize"/> bytes.</exception>
        public static int Write(Span<byte> destination, ReadOnlySpan<byte> clientVersion, ReadOnlySpan<byte> account, ReadOnlySpan<byte> password, uint timestamp)
        {
            // A length under 128 is packed into one byte, and a longer one into two
            if (password.Length > 0x7FFF)
                throw new ArgumentException("The password is too long.", nameof(password));

            var passwordPrefix = password.Length < 0x80 ? 1 : 2;

            // The type, the flags, the timestamp, the account, an empty account to log in as, and the password with its two lengths
            var authSize = 12 + String16Size(account.Length) + String16Size(0) + 4 + passwordPrefix + password.Length;
            var total = String16Size(clientVersion.Length) + 4 + authSize;

            if (clientVersion.Length > ushort.MaxValue || account.Length > ushort.MaxValue || total > destination.Length)
                throw new ArgumentException("The login request is too long.", nameof(destination));

            destination.Slice(0, total).Clear();

            var offset = WriteString16(destination, clientVersion);

            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(offset), (uint)authSize);
            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(offset + 4), (uint)NetAuthType.AccountPassword);
            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(offset + 12), timestamp);
            offset += 16;

            offset += WriteString16(destination.Slice(offset), account);
            offset += String16Size(0);

            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(offset), (uint)(passwordPrefix + password.Length));
            offset += 4;

            if (passwordPrefix == 1)
                destination[offset++] = (byte)password.Length;
            else
            {
                destination[offset++] = (byte)(0x80 | (password.Length >> 8));
                destination[offset++] = (byte)password.Length;
            }

            password.CopyTo(destination.Slice(offset));

            return offset + password.Length;
        }

        /// <summary>
        /// A 16-bit length, then the text, then padding so that the three together are a multiple of 4 bytes.
        /// </summary>
        private static bool TryTakeString16(scoped ref ReadOnlySpan<byte> bytes, out ReadOnlySpan<byte> text)
        {
            text = default;

            if (bytes.Length < 2)
                return false;

            var length = BinaryPrimitives.ReadUInt16LittleEndian(bytes);

            if (String16Size(length) > bytes.Length)
                return false;

            text = bytes.Slice(2, length);
            bytes = bytes.Slice(String16Size(length));

            return true;
        }

        /// <summary>
        /// A 32-bit length of what follows, which is the text's own length packed into one or two bytes, and then the text.
        /// </summary>
        private static bool TryTakeString32(scoped ref ReadOnlySpan<byte> bytes, out ReadOnlySpan<byte> text)
        {
            text = default;

            if (bytes.Length < 4)
                return false;

            var size = BinaryPrimitives.ReadUInt32LittleEndian(bytes);

            bytes = bytes.Slice(4);

            if (size > (uint)bytes.Length)
                return false;

            if (size == 0)
                return true;

            var prefix = (bytes[0] & 0x80) == 0 ? 1 : 2;

            if (size < prefix)
                return false;

            var length = prefix == 1 ? bytes[0] : ((bytes[0] & 0x7F) << 8) | bytes[1];

            if (prefix + length != size)
                return false;

            text = bytes.Slice(prefix, length);
            bytes = bytes.Slice((int)size);

            return true;
        }

        private static int WriteString16(Span<byte> destination, ReadOnlySpan<byte> text)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(destination, (ushort)text.Length);
            text.CopyTo(destination.Slice(2));

            return String16Size(text.Length);
        }

        private static int String16Size(int length)
        {
            return (2 + length + 3) & ~3;
        }
    }
}
