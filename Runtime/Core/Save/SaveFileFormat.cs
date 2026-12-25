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
        private const int HashLength = 64;

        // 머리글은 100바이트를 넘지 않습니다. 줄 바꿈이 없는 큰 입력을 통째로 글자로 바꾸지 않게 합니다.
        private const int HeaderLimit = 128;

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        public static byte[] Encode(int version, string payload)
        {
            string prefix = Magic + " " + FormatNumber.ToString(CultureInfo.InvariantCulture) + " " + version.ToString(CultureInfo.InvariantCulture) + " ";

            // 머리글 길이를 미리 알 수 있어, 본문을 따로 만들어 복사하지 않고 파일 배열에 바로 씁니다.
            int bodyStart = prefix.Length + HashLength + 1;
            var file = new byte[bodyStart + Utf8.GetByteCount(payload)];
            Utf8.GetBytes(payload, 0, payload.Length, file, bodyStart);

            string header = prefix + Hash(file, bodyStart) + "\n";
            Utf8.GetBytes(header, 0, header.Length, file, 0);
            return file;
        }

        public static SaveFileState Decode(byte[] file, out int version, out string payload)
        {
            version = 0;
            payload = null;

            int limit = Math.Min(file.Length, HeaderLimit);
            int newLine = Array.IndexOf(file, (byte)'\n', 0, limit);
            string header = Utf8.GetString(file, 0, newLine < 0 ? limit : newLine);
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
