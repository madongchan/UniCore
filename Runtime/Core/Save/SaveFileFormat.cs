using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace UniCore.Save
{
    /// <summary>"UNICORE 1 버전 sha256" 머리글과 본문으로 된 저장 파일 형식.</summary>
    internal static class SaveFileFormat
    {
        private const string Magic = "UNICORE";
        private const int FormatNumber = 1;

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        public static byte[] Encode(int version, string payload)
        {
            byte[] body = Utf8.GetBytes(payload);
            string header = Magic + " " + FormatNumber.ToString(CultureInfo.InvariantCulture) + " " + version.ToString(CultureInfo.InvariantCulture)
                + " " + Hash(body, 0) + "\n";
            byte[] head = Utf8.GetBytes(header);

            var file = new byte[head.Length + body.Length];
            Buffer.BlockCopy(head, 0, file, 0, head.Length);
            Buffer.BlockCopy(body, 0, file, head.Length, body.Length);
            return file;
        }

        public static SaveFileState Decode(byte[] file, out int version, out string payload)
        {
            version = 0;
            payload = null;

            int newLine = Array.IndexOf(file, (byte)'\n');
            string header = Utf8.GetString(file, 0, newLine < 0 ? file.Length : newLine);
            string[] parts = header.TrimEnd('\r').Split(' ');
            if (parts.Length < 2
                || !string.Equals(parts[0], Magic, StringComparison.Ordinal)
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int format))
            {
                return SaveFileState.Bad;
            }

            // 더 새 형식은 나머지를 읽을 수 없으므로 검사하지 않고 그대로 둡니다.
            if (format > FormatNumber)
            {
                return SaveFileState.TooNew;
            }

            if (newLine < 0
                || parts.Length != 4
                || format != FormatNumber
                || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out version)
                || version < 1
                || !string.Equals(parts[3], Hash(file, newLine + 1), StringComparison.Ordinal))
            {
                return SaveFileState.Bad;
            }

            payload = Utf8.GetString(file, newLine + 1, file.Length - newLine - 1);
            return SaveFileState.Good;
        }

        private static string Hash(byte[] bytes, int offset)
        {
            using (SHA256 sha = SHA256.Create())
            {
                var hex = new StringBuilder(64);
                foreach (byte value in sha.ComputeHash(bytes, offset, bytes.Length - offset))
                {
                    hex.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                }

                return hex.ToString();
            }
        }
    }
}
