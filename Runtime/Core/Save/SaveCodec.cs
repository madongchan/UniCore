using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace UniCore.Save
{
    /// <summary>데이터와 파일 내용 사이를 바꿉니다. 버전 올리기와 IsValid 검사를 함께 합니다.</summary>
    internal sealed class SaveCodec<T> where T : class
    {
        private readonly int _version;
        private readonly ISaveSerializer<T> _serializer;
        private readonly Func<string, string>[] _migrations;
        private readonly Func<T, bool> _isValid;

        public SaveCodec(
            int version, ISaveSerializer<T> serializer, IReadOnlyDictionary<int, Func<string, string>> migrations,
            Func<T, bool> isValid)
        {
            _version = version;
            _serializer = serializer;
            _isValid = isValid;

            _migrations = new Func<string, string>[version - 1];
            for (int from = 1; from < version; from++)
            {
                if (migrations == null
                    || !migrations.TryGetValue(from, out Func<string, string> step)
                    || step == null)
                {
                    throw new ArgumentException(
                        "Migrations에 버전 " + from.ToString(CultureInfo.InvariantCulture) + " 단계가 없습니다.",
                        nameof(migrations));
                }

                _migrations[from - 1] = step;
            }
        }

        /// <summary>IsValid를 통과하지 못하면 예외입니다.</summary>
        public byte[] Encode(T data)
        {
            if (_isValid != null && !_isValid(data))
            {
                throw new InvalidOperationException("IsValid를 통과하지 못한 데이터라 쓰지 않았습니다.");
            }

            return SaveFileFormat.Encode(_version, _serializer.Serialize(data));
        }

        /// <summary>결과가 Good일 때만 data가 있습니다. file이 null이면 Missing입니다.</summary>
        public SaveFileState Decode(byte[] file, out T data, out bool migrated, out Exception error)
        {
            data = null;
            migrated = false;
            error = null;
            if (file == null)
            {
                return SaveFileState.Missing;
            }

            SaveFileState decoded = SaveFileFormat.Decode(file, out int version, out string payload);
            if (decoded != SaveFileState.Good)
            {
                if (decoded == SaveFileState.Bad)
                {
                    error = new InvalidDataException("저장 파일의 머리글이나 검사값이 맞지 않습니다.");
                }

                return decoded;
            }

            if (version > _version)
            {
                return SaveFileState.TooNew;
            }

            data = ToData(version, payload, out error);
            if (data == null)
            {
                return SaveFileState.Rejected;
            }

            migrated = version < _version;
            return SaveFileState.Good;
        }

        private T ToData(int version, string payload, out Exception error)
        {
            error = null;
            try
            {
                for (int from = version; from < _version; from++)
                {
                    payload = _migrations[from - 1](payload);
                }

                T data = payload == null ? null : _serializer.Deserialize(payload);
                if (data == null)
                {
                    error = new InvalidDataException("저장 내용을 데이터로 바꾸지 못했습니다.");
                }
                else if (_isValid != null && !_isValid(data))
                {
                    data = null;
                    error = new InvalidDataException("저장 데이터가 IsValid를 통과하지 못했습니다.");
                }

                return data;
            }
            catch (Exception exception)
            {
                error = exception;
                return null;
            }
        }
    }
}
