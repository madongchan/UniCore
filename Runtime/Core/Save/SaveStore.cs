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
    public sealed class SaveStore<T> : ISaveStore where T : class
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

        public bool IsDirty { get; private set; }

        /// <summary>마지막 쓰기가 실패한 원인. 쓰기에 성공하면 null이 됩니다.</summary>
        public Exception LastError { get; private set; }

        /// <summary>
        /// 파일을 읽어 Data를 채웁니다. 파일을 읽을 수 없으면 예외를 던지며, 다시 성공할 때까지 아무것도 쓰지 않습니다.
        /// </summary>
        public SaveLoadStatus Load()
        {
            // 다시 불러오면 Data가 바뀌므로 저장 안 된 변경을 먼저 남깁니다.
            if (_loaded && !_readOnly && IsDirty && !Flush())
            {
                throw new IOException("저장 안 된 변경을 쓰지 못해 다시 불러오지 않았습니다.", LastError);
            }

            _loaded = false;
            SaveLoadStatus status = ReadFiles(out T data, out bool needsWrite);
            Data = data;
            IsDirty = needsWrite;
            LastError = null;
            _readOnly = status == SaveLoadStatus.TooNew;
            _hasDeadline = false;
            _loaded = true;
            return status;
        }

        /// <summary>Data를 바꾼 뒤 부르세요.</summary>
        public void MarkDirty()
        {
            ThrowIfNotLoaded();
            IsDirty = true;
        }

        /// <summary>변경을 처음 본 Tick에서 DelaySeconds가 지나면 씁니다.</summary>
        public void Tick(double now)
        {
            if (!_loaded || _readOnly || !IsDirty)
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

        /// <summary>변경이 있으면 바로 씁니다. 저장 안 된 것이 없으면 true입니다.</summary>
        public bool Flush()
        {
            ThrowIfNotLoaded();
            if (_readOnly)
            {
                return false;
            }

            return !IsDirty || Write();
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
            try
            {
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
                LastError = exception;
                return false;
            }

            IsDirty = false;
            LastError = null;
            return true;
        }

        private SaveLoadStatus ReadFiles(out T data, out bool needsWrite)
        {
            needsWrite = false;

            byte[] main = ReadIfExists(_path);
            SaveFileState mainState = Parse(main, out data, out bool migrated);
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
            SaveFileState backupState = Parse(backup, out data, out _);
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
                status = mainState == SaveFileState.Missing && backupState == SaveFileState.Missing
                    ? SaveLoadStatus.New
                    : SaveLoadStatus.Lost;
            }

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

        private SaveFileState Parse(byte[] file, out T data, out bool migrated)
        {
            data = null;
            migrated = false;
            if (file == null)
            {
                return SaveFileState.Missing;
            }

            if (!SaveFileFormat.TryDecode(file, out int version, out string payload))
            {
                return SaveFileState.Bad;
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
                if (data == null || (_isValid != null && !_isValid(data)))
                {
                    data = null;
                    return SaveFileState.Bad;
                }
            }
            catch (Exception)
            {
                data = null;
                return SaveFileState.Bad;
            }

            migrated = version < _version;
            return SaveFileState.Good;
        }

        private void SetAside(string path)
        {
            int number = 1;
            while (number <= CorruptFilesKept && File.Exists(CorruptPath(number)))
            {
                number++;
            }

            if (number > CorruptFilesKept)
            {
                // 1번이 가장 오래된 것이 되도록 번호를 당깁니다.
                File.Delete(CorruptPath(1));
                for (int i = 2; i <= CorruptFilesKept; i++)
                {
                    File.Move(CorruptPath(i), CorruptPath(i - 1));
                }

                number = CorruptFilesKept;
            }

            File.Move(path, CorruptPath(number));
        }

        private string CorruptPath(int number)
        {
            return _path + ".corrupt-" + number.ToString(CultureInfo.InvariantCulture);
        }
    }
}
