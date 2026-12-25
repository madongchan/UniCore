using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace UniCore.Save
{
    /// <summary>
    /// 데이터 하나를 파일 하나에 안전하게 저장합니다. 백업, 검사, 버전 올리기를 함께 처리합니다.
    /// 한 스레드(Unity 메인 스레드)에서만 사용하세요. 같은 파일에 저장소를 두 개 만들지 마세요.
    /// </summary>
    public sealed class SaveStore<T> : ISaveStore, ISaveErrorSource where T : class
    {
        private const int CorruptFilesKept = 3;

        private readonly string _folder;
        private readonly string _path;
        private readonly string _backupPath;
        private readonly string _tempPath;
        private readonly int _version;
        private readonly ISaveSerializer<T> _serializer;
        private readonly Func<T> _createDefault;
        private readonly Func<string, string>[] _migrations;
        private readonly Func<T, bool> _isValid;
        private readonly double _delaySeconds;

        private bool _loaded;
        private bool _readOnly;
        private bool _loading;
        private bool _reentered;
        private bool _writing;
        private bool _hasDeadline;
        private double _deadline;

        public SaveStore(SaveOptions<T> options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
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

            _folder = options.Folder;
            _path = Path.Combine(options.Folder, options.FileName);
            _backupPath = _path + ".bak";
            _tempPath = _path + ".tmp";
            _version = options.Version;
            _serializer = options.Serializer;
            _createDefault = options.CreateDefault;
            _isValid = options.IsValid;
            _delaySeconds = options.DelaySeconds;

            _migrations = new Func<string, string>[_version - 1];
            for (int from = 1; from < _version; from++)
            {
                if (options.Migrations == null
                    || !options.Migrations.TryGetValue(from, out Func<string, string> step)
                    || step == null)
                {
                    throw new ArgumentException(
                        "Migrations에 버전 " + from.ToString(CultureInfo.InvariantCulture) + " 단계가 없습니다.",
                        nameof(options));
                }

                _migrations[from - 1] = step;
            }
        }

        /// <summary>Load 전에는 null입니다.</summary>
        public T Data { get; private set; }

        /// <summary>아직 파일에 쓰지 않은 변경이 있는지 알려 줍니다.</summary>
        public bool IsDirty { get; private set; }

        /// <summary>
        /// 마지막 쓰기가 실패한 원인. 쓰기에 성공하면 null이 됩니다. TooNew로 불러왔다면 쓰지 않는 이유가 들어 있습니다.
        /// </summary>
        public Exception LastError { get; private set; }

        /// <summary>
        /// 마지막 Load에서 본 파일이나 백업을 쓰지 못한 원인. 둘 다 그러면 본 파일 쪽입니다. 그런 파일이 없었으면 null입니다.
        /// RecoveredFromBackup이나 Lost일 때 기록으로 남기세요. Deserialize, Migrations, IsValid에서 난 예외도 여기에 담깁니다.
        /// </summary>
        public Exception LoadError { get; private set; }

        /// <summary>
        /// 파일을 읽어 Data를 채웁니다. 파일을 읽을 수 없으면 예외를 던지며, 다시 성공할 때까지 아무것도 쓰지 않습니다.
        /// TooNew면 게임 진행을 막고 업데이트를 안내하세요. 아무것도 저장되지 않습니다.
        /// Deserialize, Migrations, IsValid, CreateDefault 안에서 이 저장소를 부르면 InvalidOperationException입니다.
        /// </summary>
        public SaveLoadStatus Load()
        {
            ThrowIfLoading();
            if (_writing)
            {
                throw new InvalidOperationException("쓰는 도중에는 불러올 수 없습니다.");
            }

            // 다시 불러오면 Data가 바뀌므로 저장 안 된 변경을 먼저 남깁니다.
            if (_loaded && !_readOnly && IsDirty && !Flush())
            {
                throw new IOException("저장 안 된 변경을 쓰지 못해 다시 불러오지 않았습니다.", LastError);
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
            _readOnly = status == SaveLoadStatus.TooNew;
            LastError = _readOnly
                ? new InvalidOperationException("더 새 버전에서 만든 저장이라 쓰지 않습니다. 앱을 업데이트해야 합니다.")
                : null;
            _hasDeadline = false;
            _loaded = true;
            return status;
        }

        /// <summary>Data를 바꾼 뒤 부르세요.</summary>
        public void MarkDirty()
        {
            ThrowIfLoading();
            ThrowIfNotLoaded();
            IsDirty = true;
        }

        /// <summary>변경을 처음 본 Tick에서 DelaySeconds가 지나면 씁니다.</summary>
        public void Tick(double now)
        {
            if (!_loaded || _readOnly || _writing || !IsDirty)
            {
                return;
            }

            if (!_hasDeadline)
            {
                _hasDeadline = true;
                _deadline = now + _delaySeconds;
            }

            if (now >= _deadline && !Write())
            {
                // 지연이 0이어도 실패한 쓰기를 매 프레임 되풀이하지 않게 합니다.
                _hasDeadline = true;
                _deadline = now + (_delaySeconds > 0 ? _delaySeconds : 1);
            }
        }

        /// <summary>
        /// 변경이 있으면 바로 씁니다. 저장 안 된 것이 없으면 true입니다.
        /// 쓰는 도중에 다시 부르면 쓰지 않고 false입니다.
        /// </summary>
        public bool Flush()
        {
            ThrowIfLoading();
            ThrowIfNotLoaded();
            if (_readOnly || _writing)
            {
                return false;
            }

            // 쓰는 도중에 MarkDirty가 불렸다면 아직 남은 것이 있습니다.
            return !IsDirty || (Write() && !IsDirty);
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
            throw new InvalidOperationException("Load 도중에는 같은 저장소를 부를 수 없습니다.");
        }

        private void ThrowIfNotLoaded()
        {
            if (!_loaded)
            {
                throw new InvalidOperationException("Load를 먼저 성공해야 합니다.");
            }
        }

        private bool Write()
        {
            _hasDeadline = false;
            _writing = true;

            // 직렬화보다 먼저 내려야 쓰는 도중의 MarkDirty가 남습니다.
            IsDirty = false;
            try
            {
                if (_isValid != null && !_isValid(Data))
                {
                    throw new InvalidOperationException("IsValid를 통과하지 못한 데이터라 쓰지 않았습니다.");
                }

                byte[] bytes = SaveFileFormat.Encode(_version, _serializer.Serialize(Data));
                Directory.CreateDirectory(_folder);
                using (var stream = new FileStream(_tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                // 본 파일이 없으면 백업이 유일한 저장본이므로 지우지 않습니다.
                if (File.Exists(_path))
                {
                    File.Delete(_backupPath);
                    File.Move(_path, _backupPath);
                }

                File.Move(_tempPath, _path);
            }
            catch (Exception exception)
            {
                IsDirty = true;
                LastError = exception;
                return false;
            }
            finally
            {
                _writing = false;
            }

            LastError = null;
            return true;
        }

        private SaveLoadStatus ReadFiles(out T data, out bool needsWrite)
        {
            needsWrite = false;

            byte[] main = ReadIfExists(_path);
            SaveFileState mainState = Parse(main, out data, out bool migrated, out Exception mainError);
            if (mainState == SaveFileState.Good)
            {
                needsWrite = migrated;
                return SaveLoadStatus.Loaded;
            }

            if (mainState == SaveFileState.TooNew)
            {
                data = CreateDefaultData();
                return SaveLoadStatus.TooNew;
            }

            // 두 파일을 다 읽고 판단한 뒤에야 이름을 바꿉니다.
            byte[] backup = ReadIfExists(_backupPath);
            SaveFileState backupState = Parse(backup, out data, out _, out Exception backupError);
            if (backupState == SaveFileState.TooNew)
            {
                data = CreateDefaultData();
                return SaveLoadStatus.TooNew;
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
                status = mainState == SaveFileState.Missing && backupState == SaveFileState.Missing && !HasCorruptFile()
                    ? SaveLoadStatus.New
                    : SaveLoadStatus.Lost;
            }

            ThrowIfReentered();
            LoadError = mainError ?? backupError;

            // 더 오래된 백업을 먼저 옮겨야 본 파일이 더 오래 남습니다.
            if (backupState == SaveFileState.Bad)
            {
                SetAside(_backupPath);
            }

            if (mainState == SaveFileState.Bad)
            {
                SetAside(_path);
            }

            return status;
        }

        private T CreateDefaultData()
        {
            return _createDefault() ?? throw new InvalidOperationException("CreateDefault가 null을 돌려줬습니다.");
        }

        private static byte[] ReadIfExists(string path)
        {
            // File.Exists는 권한 오류도 false라서, 있는 저장을 없다고 보지 않게 직접 읽습니다.
            try
            {
                return File.ReadAllBytes(path);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                return null;
            }
        }

        private SaveFileState Parse(byte[] file, out T data, out bool migrated, out Exception error)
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

            try
            {
                for (int from = version; from < _version; from++)
                {
                    payload = _migrations[from - 1](payload);
                }

                data = payload == null ? null : _serializer.Deserialize(payload);
                if (data == null)
                {
                    error = new InvalidDataException("저장 내용을 데이터로 바꾸지 못했습니다.");
                }
                else if (_isValid != null && !_isValid(data))
                {
                    data = null;
                    error = new InvalidDataException("저장 데이터가 IsValid를 통과하지 못했습니다.");
                }
            }
            catch (Exception exception)
            {
                data = null;
                error = exception;
            }

            // 다시 부른 것은 파일이 깨진 것이 아니라 코드 오류입니다.
            ThrowIfReentered();
            if (data == null)
            {
                return SaveFileState.Bad;
            }

            migrated = version < _version;
            return SaveFileState.Good;
        }

        private bool HasCorruptFile()
        {
            for (int number = 1; number <= CorruptFilesKept; number++)
            {
                if (File.Exists(CorruptPath(number)))
                {
                    return true;
                }
            }

            return false;
        }

        private void SetAside(string path)
        {
            // 빈 번호를 먼저 당겨야 새 파일이 늘 가장 큰 번호가 됩니다.
            int next = 1;
            for (int number = 1; number <= CorruptFilesKept; number++)
            {
                if (File.Exists(CorruptPath(number)))
                {
                    if (number != next)
                    {
                        File.Move(CorruptPath(number), CorruptPath(next));
                    }

                    next++;
                }
            }

            if (next > CorruptFilesKept)
            {
                File.Delete(CorruptPath(1));
                for (int number = 2; number <= CorruptFilesKept; number++)
                {
                    File.Move(CorruptPath(number), CorruptPath(number - 1));
                }

                next = CorruptFilesKept;
            }

            File.Move(path, CorruptPath(next));
        }

        private string CorruptPath(int number)
        {
            return _path + ".corrupt-" + number.ToString(CultureInfo.InvariantCulture);
        }
    }
}
