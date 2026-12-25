using System;
using System.Collections.Generic;
using System.IO;

namespace UniCore.Save
{
    /// <summary>
    /// 데이터 하나를 파일 하나에 안전하게 저장합니다. 백업, 검사, 버전 올리기를 함께 처리합니다.
    /// 한 스레드(Unity 메인 스레드)에서만 사용하세요. 같은 파일에 저장소를 두 개 만들지 마세요.
    /// </summary>
    public sealed partial class SaveStore<T> : ISaveStore where T : class
    {
        private const double LongestRetrySeconds = 60;

        private readonly SaveFiles _files;
        private readonly SaveCodec<T> _codec;
        private readonly Func<T> _createDefault;
        private readonly double _delaySeconds;

        private bool _loaded;
        private bool _readOnly;
        private bool _loading;
        private bool _reentered;
        private bool _writing;
        private bool _notifying;
        private int _failures;
        private bool _hasDeadline;
        private double _deadline;
        private double _deadlineSetAt;

        public SaveStore(SaveOptions<T> options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options), "SaveOptions를 만들어 넣으세요.");
            }

            if (string.IsNullOrEmpty(options.Folder))
            {
                throw new ArgumentException("Folder가 필요합니다.", nameof(options));
            }

            if (string.IsNullOrEmpty(options.FileName) || Path.GetFileName(options.FileName) != options.FileName)
            {
                throw new ArgumentException("FileName은 경로가 아닌 파일 이름이어야 합니다.", nameof(options));
            }

            if (options.Version < 1)
            {
                throw new ArgumentException("Version은 1 이상이어야 합니다.", nameof(options));
            }

            if (options.Serializer == null || options.CreateDefault == null)
            {
                throw new ArgumentException("Serializer와 CreateDefault가 필요합니다.", nameof(options));
            }

            if (!(options.DelaySeconds >= 0) || double.IsPositiveInfinity(options.DelaySeconds))
            {
                throw new ArgumentException("DelaySeconds는 0 이상의 수여야 합니다.", nameof(options));
            }

            _files = new SaveFiles(options.Folder, options.FileName);
            _codec = new SaveCodec<T>(options.Version, options.Serializer, options.Migrations, options.IsValid);
            _createDefault = options.CreateDefault;
            _delaySeconds = options.DelaySeconds;
        }

        internal Action<string> BeforeFileStep
        {
            set => _files.BeforeStep = value;
        }

        /// <summary>
        /// 마지막 TryImport가 받지 않은 원인(Damaged, Unreadable). 그 밖의 결과면 null입니다.
        /// </summary>
        public Exception ImportError { get; private set; }

        /// <summary>Load 전에는 null입니다.</summary>
        public T Data { get; private set; }

        /// <summary>아직 파일에 쓰지 않은 변경이 있는지 알려 줍니다.</summary>
        public bool IsDirty { get; private set; }

        /// <summary>
        /// 마지막 쓰기가 실패한 원인. 쓰기에 성공하면 null이 됩니다. TooNew나 Unreadable로 불러왔다면 쓰지 않는 이유가 들어 있습니다.
        /// </summary>
        public Exception LastError { get; private set; }

        /// <summary>
        /// 파일에 쓴 뒤 부릅니다. 클라우드 올리기 같은 일을 여기에 답니다.
        /// 구독자가 예외를 던져도 나머지를 모두 부른 다음 Tick이나 Flush를 부른 쪽에 던집니다.
        /// </summary>
        public event Action Saved;

        /// <summary>
        /// 쓰기에 실패할 때마다 원인과 함께 부릅니다. 다시 시도하므로 여러 번 올 수 있습니다.
        /// 예외 처리는 Saved와 같습니다.
        /// </summary>
        public event Action<Exception> SaveFailed;

        /// <summary>
        /// 마지막 Load에서 본 파일이나 백업을 쓰지 못한 원인. 둘 다 그러면 본 파일 쪽입니다. 그런 파일이 없었으면 null입니다.
        /// RecoveredFromBackup, Lost, Unreadable일 때 기록으로 남기세요. Deserialize, Migrations, IsValid에서 난 예외도 여기에 담깁니다.
        /// </summary>
        public Exception LoadError { get; private set; }

        /// <summary>
        /// 파일을 읽어 Data를 채웁니다. 파일을 읽을 수 없으면 예외를 던지며, 다시 성공할 때까지 아무것도 쓰지 않습니다.
        /// TooNew나 Unreadable이면 게임 진행을 막고 업데이트를 안내하세요. 아무것도 저장되지 않습니다.
        /// Deserialize, Migrations, IsValid, CreateDefault 안에서 이 저장소를 부르면 InvalidOperationException입니다.
        /// </summary>
        public SaveLoadStatus Load()
        {
            ThrowIfLoading();
            ThrowIfWriting();

            // 다시 불러오면 Data가 바뀌므로 저장 안 된 변경을 먼저 남깁니다.
            if (_loaded && !_readOnly && IsDirty)
            {
                SaveBeforeReload();
            }

            LoadError = null;
            _loaded = false;
            _loading = true;
            _reentered = false;
            SaveLoadStatus status;
            T data;
            bool needsWrite;
            try
            {
                status = ReadFiles(out data, out needsWrite);
            }
            finally
            {
                _loading = false;
            }

            Data = data;
            IsDirty = needsWrite;
            LastError = ReadOnlyReason(status);
            _readOnly = LastError != null;
            _hasDeadline = false;
            _failures = 0;
            _loaded = true;
            return status;
        }

        // Saved 안의 MarkDirty로 IsDirty가 남아도 쓰기에 성공했으면 다시 불러옵니다.
        private void SaveBeforeReload()
        {
            bool written = Write(Data);
            if (!_notifying)
            {
                Report(written);
            }

            if (!written)
            {
                throw new IOException("저장 안 된 변경을 쓰지 못해 다시 불러오지 않았습니다.", LastError);
            }
        }

        /// <summary>Data를 바꾼 뒤 부르세요.</summary>
        public void MarkDirty()
        {
            ThrowIfLoading();
            ThrowIfNotLoaded();
            IsDirty = true;
        }

        /// <summary>
        /// 변경을 처음 본 Tick에서 DelaySeconds가 지나면 씁니다.
        /// 쓰기가 실패하면 1초(DelaySeconds가 더 길면 그 시간) 뒤에 다시 쓰고, 실패가 이어지면 간격을 두 배씩 60초까지 늘립니다.
        /// </summary>
        public void Tick(double now)
        {
            if (!_loaded || _readOnly || _writing || !IsDirty)
            {
                return;
            }

            // 시계가 뒤로 가면 기다리던 시각이 아주 멀어지므로 다시 정합니다.
            if (!_hasDeadline || now < _deadlineSetAt)
            {
                _hasDeadline = true;
                _deadlineSetAt = now;
                _deadline = now + (_failures == 0 ? _delaySeconds : RetryDelay());
            }

            if (now < _deadline)
            {
                return;
            }

            bool written = Write(Data);
            if (!written)
            {
                _hasDeadline = true;
                _deadlineSetAt = now;
                _deadline = now + RetryDelay();
            }

            Report(written);
        }

        /// <summary>
        /// Data를 통째로 바꾸고 MarkDirty합니다. 백업은 남습니다. 저장까지 모두 지우려면 TryDelete를 부르세요.
        /// </summary>
        public void Replace(T data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data), "바꿀 데이터를 넣으세요. 처음 상태는 TryDelete를 씁니다.");
            }

            ThrowIfLoading();
            ThrowIfNotLoaded();
            Data = data;
            MarkDirty();
        }

        /// <summary>
        /// 저장 파일, 백업, 임시 파일, 깨진 파일을 모두 지우고 Data를 기본값으로 바꿉니다("새로 하기").
        /// TooNew, Unreadable 상태도 풀립니다. 되돌릴 수 없으므로 플레이어의 확인을 받고 부르세요.
        /// 지우지 못하면 false이고 원인은 LastError에 있습니다. Data는 그대로이며 본 파일은 가장 나중에 지웁니다.
        /// </summary>
        public bool TryDelete()
        {
            ThrowIfLoading();
            ThrowIfNotLoaded();
            ThrowIfWriting();
            T fresh = FreshData();
            try
            {
                _files.DeleteAll();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                LastError = exception;
                return false;
            }

            Data = fresh;
            IsDirty = false;
            LoadError = null;
            LastError = null;
            _readOnly = false;
            _hasDeadline = false;
            _failures = 0;
            return true;
        }

        /// <summary>
        /// 변경이 있으면 바로 씁니다. 저장 안 된 것이 없으면 true입니다.
        /// 쓰는 도중이나 Saved, SaveFailed 안에서 부르면 쓰지 않습니다.
        /// </summary>
        public bool Flush()
        {
            ThrowIfLoading();
            ThrowIfNotLoaded();
            if (_readOnly || _writing)
            {
                return false;
            }

            // 실패 알림 안에서 다시 쓰면 끝없이 되풀이됩니다.
            if (!IsDirty || _notifying)
            {
                return !IsDirty;
            }

            bool written = Write(Data);
            Report(written);

            // 쓰는 도중에 MarkDirty가 불렸다면 아직 남은 것이 있습니다.
            return written && !IsDirty;
        }

        // 1, 2, 4초로 늘려 디스크가 가득 찬 동안 매초 직렬화와 fsync를 되풀이하지 않습니다.
        private double RetryDelay()
        {
            double first = Math.Max(_delaySeconds, 1);
            return Math.Min(first * Math.Pow(2, _failures - 1), Math.Max(first, LongestRetrySeconds));
        }

        // 저장소의 상태를 다 바꾼 뒤에 알립니다.
        private void Report(bool written)
        {
            bool wasNotifying = _notifying;
            _notifying = true;
            try
            {
                if (written)
                {
                    ListenerCalls.Invoke(Saved, listener => listener());
                }
                else
                {
                    Exception error = LastError;
                    ListenerCalls.Invoke(SaveFailed, listener => listener(error));
                }
            }
            finally
            {
                _notifying = wasNotifying;
            }
        }

        private void ThrowIfLoading()
        {
            if (_loading)
            {
                // 호출한 쪽이 예외를 삼켜도 Load가 알 수 있게 남깁니다.
                _reentered = true;
                ThrowReentered();
            }
        }

        private void ThrowIfReentered()
        {
            if (_reentered)
            {
                ThrowReentered();
            }
        }

        private static void ThrowReentered()
        {
            throw new InvalidOperationException("불러오거나 가져오는 도중에는 같은 저장소를 부를 수 없습니다.");
        }

        private void ThrowIfNotLoaded()
        {
            if (!_loaded)
            {
                throw new InvalidOperationException("Load를 먼저 성공해야 합니다.");
            }
        }

        private void ThrowIfWriting()
        {
            if (_writing)
            {
                throw new InvalidOperationException("쓰는 도중에는 할 수 없습니다.");
            }
        }

        private T FreshData()
        {
            _loading = true;
            _reentered = false;
            try
            {
                T data = CreateDefaultData();
                ThrowIfReentered();
                return data;
            }
            finally
            {
                _loading = false;
            }
        }

        private bool Write(T data)
        {
            _hasDeadline = false;
            _writing = true;

            // 직렬화보다 먼저 내려야 쓰는 도중의 MarkDirty가 남습니다.
            IsDirty = false;
            try
            {
                _files.Write(_codec.Encode(data));
            }
            catch (Exception exception)
            {
                IsDirty = true;
                LastError = exception;
                _failures++;
                return false;
            }
            finally
            {
                _writing = false;
            }

            LastError = null;
            _failures = 0;
            return true;
        }

        private SaveLoadStatus ReadFiles(out T data, out bool needsWrite)
        {
            needsWrite = false;
            SaveFileState mainState = DecodeNewest(out data, out bool migrated, out Exception mainError);
            if (mainState == SaveFileState.Good)
            {
                needsWrite = migrated;
                return SaveLoadStatus.Loaded;
            }

            // 멀쩡한 본 파일을 못 읽는 것이므로 백업을 대신 쓰지 않습니다. 쓰면 본 파일이 밀려 사라집니다.
            if (IsProtected(mainState))
            {
                return KeepFiles(mainState, mainError, out data);
            }

            // 두 파일을 다 읽고 판단한 뒤에야 이름을 바꿉니다.
            byte[] backup = _files.ReadBackup();
            SaveFileState backupState = Decode(backup, out data, out _, out Exception backupError);
            if (IsProtected(backupState))
            {
                return KeepFiles(backupState, backupError, out data);
            }

            SaveLoadStatus status;
            if (backupState == SaveFileState.Good)
            {
                needsWrite = true;
                status = SaveLoadStatus.RecoveredFromBackup;
            }
            else
            {
                data = CreateDefaultData();
                status = mainState == SaveFileState.Missing && backupState == SaveFileState.Missing && !_files.HasSetAside()
                    ? SaveLoadStatus.New
                    : SaveLoadStatus.Lost;
            }

            ThrowIfReentered();
            LoadError = mainError ?? backupError;

            // 더 오래된 백업을 먼저 옮겨야 본 파일이 더 오래 남습니다.
            if (backupState == SaveFileState.Bad)
            {
                _files.SetAsideBackup();
            }

            if (mainState == SaveFileState.Bad)
            {
                _files.SetAsideMain();
            }

            return status;
        }

        // 본 파일이 없거나 깨졌는데 다 쓴 임시 파일이 있으면, 그 파일이 가장 새 저장입니다.
        private SaveFileState DecodeNewest(out T data, out bool migrated, out Exception error)
        {
            SaveFileState state = Decode(_files.ReadMain(), out data, out migrated, out error);
            if ((state != SaveFileState.Missing && state != SaveFileState.Bad) || !_files.HasIntactTemp())
            {
                return state;
            }

            _files.PromoteTemp();
            return Decode(_files.ReadMain(), out data, out migrated, out error);
        }

        private static bool IsProtected(SaveFileState state)
        {
            return state == SaveFileState.TooNew || state == SaveFileState.Rejected;
        }

        private SaveLoadStatus KeepFiles(SaveFileState state, Exception error, out T data)
        {
            data = CreateDefaultData();
            ThrowIfReentered();
            LoadError = error;
            return state == SaveFileState.TooNew ? SaveLoadStatus.TooNew : SaveLoadStatus.Unreadable;
        }

        private Exception ReadOnlyReason(SaveLoadStatus status)
        {
            switch (status)
            {
                case SaveLoadStatus.TooNew:
                    return new InvalidOperationException("더 새 버전에서 만든 저장이라 쓰지 않습니다. 앱을 업데이트해야 합니다.");
                case SaveLoadStatus.Unreadable:
                    return new InvalidOperationException(
                        "저장 파일은 멀쩡하지만 게임 코드가 읽지 못해 쓰지 않습니다. LoadError의 원인을 고치세요.", LoadError);
                default:
                    return null;
            }
        }

        private T CreateDefaultData()
        {
            return _createDefault() ?? throw new InvalidOperationException("CreateDefault가 null을 돌려줬습니다.");
        }

        // 게임 코드(Deserialize 등)가 이 저장소를 다시 부른 것은 파일 문제가 아니라 코드 오류입니다.
        private SaveFileState Decode(byte[] file, out T data, out bool migrated, out Exception error)
        {
            SaveFileState state = _codec.Decode(file, out data, out migrated, out error);
            ThrowIfReentered();
            return state;
        }
    }
}
