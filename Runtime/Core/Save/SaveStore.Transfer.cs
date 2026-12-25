using System;

namespace UniCore.Save
{
    // 클라우드 저장처럼 저장 내용을 밖과 주고받는 부분입니다.
    public sealed partial class SaveStore<T>
    {
        /// <summary>
        /// 지금 Data를 저장 파일과 같은 형식으로 돌려줍니다. 클라우드에 올릴 때 씁니다. 파일은 바꾸지 않습니다.
        /// TooNew, Unreadable이면 Data가 기본값이라 클라우드의 저장을 덮지 않도록 InvalidOperationException입니다.
        /// IsValid를 통과하지 못해도 InvalidOperationException입니다.
        /// </summary>
        public byte[] Export()
        {
            ThrowIfLoading();
            ThrowIfNotLoaded();
            if (_readOnly)
            {
                throw new InvalidOperationException("읽지 못한 저장이 있어 내보낼 데이터가 없습니다.", LastError);
            }

            return _codec.Encode(Data);
        }

        /// <summary>
        /// Export로 만든 내용을 검사하고, 버전을 올린 뒤 파일에 쓰고 Data를 바꿉니다. 직전 저장은 백업으로 남습니다.
        /// 저장 안 된 변경은 버립니다. 성공하면 Data가 새 객체이므로 예전 참조를 쓰지 마세요.
        /// false면 result에 이유가 있고 파일과 Data는 그대로입니다.
        /// </summary>
        public bool TryImport(byte[] file, out SaveImportResult result)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file), "Export로 받은 바이트를 넣으세요.");
            }

            ThrowIfLoading();
            ThrowIfNotLoaded();
            ThrowIfWriting();
            ImportError = null;
            if (_readOnly)
            {
                result = SaveImportResult.ReadOnly;
                return false;
            }

            SaveFileState state = Inspect(file, out T data, out Exception error);
            if (state != SaveFileState.Good)
            {
                ImportError = error;
                result = state == SaveFileState.TooNew ? SaveImportResult.TooNew
                    : state == SaveFileState.Rejected ? SaveImportResult.Unreadable
                    : SaveImportResult.Damaged;
                return false;
            }

            bool written = Write(data);
            if (written)
            {
                Data = data;
            }

            result = written ? SaveImportResult.Imported : SaveImportResult.WriteFailed;
            Report(written);
            return written;
        }

        /// <summary>
        /// 가져오기 전에 내용만 읽어 봅니다. 클라우드와 기기의 저장 중 하나를 고르는 창에 씁니다.
        /// 파일과 Data는 바꾸지 않습니다. TryImport가 받지 않을 내용이면 false입니다.
        /// </summary>
        public bool TryPeek(byte[] file, out T data)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file), "Export로 받은 바이트를 넣으세요.");
            }

            return Inspect(file, out data, out _) == SaveFileState.Good;
        }

        private SaveFileState Inspect(byte[] file, out T data, out Exception error)
        {
            ThrowIfLoading();
            _loading = true;
            _reentered = false;
            try
            {
                return Decode(file, out data, out _, out error);
            }
            finally
            {
                _loading = false;
            }
        }
    }
}
