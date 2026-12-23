using System;
using System.Text;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// The text in messages: one byte per character, in the code page of the Windows that the sender's client ran on.
    /// For nearly every retail client, and for the retail servers' own text, that was Windows-1252.<para />
    /// retail: PStringBase::to_spstring and PStringBase::to_wpstring, always called with code page 0, the system's
    /// </summary>
    public static class WireText
    {
        private static readonly Encoding encoding = CodePagesEncodingProvider.Instance.GetEncoding(1252);

        public static string GetString(ReadOnlySpan<byte> bytes)
        {
            // Nearly all text is ASCII, which reads the same either way and much faster
            return Ascii.IsValid(bytes) ? Encoding.Latin1.GetString(bytes) : encoding.GetString(bytes);
        }

        /// <summary>
        /// A character that the code page doesn't have becomes the nearest one that it has, or a question mark.
        /// </summary>
        public static int GetByteCount(string text)
        {
            return Ascii.IsValid(text) ? text.Length : encoding.GetByteCount(text);
        }

        public static int GetBytes(string text, Span<byte> destination)
        {
            return Ascii.IsValid(text) ? Encoding.Latin1.GetBytes(text, destination) : encoding.GetBytes(text, destination);
        }
    }
}
