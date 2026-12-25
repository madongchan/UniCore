using System;
using System.Globalization;
using System.IO;

namespace UniCore.Save
{
    /// <summary>저장 하나가 쓰는 파일들(본 파일, .bak, .tmp, .old, .corrupt-N)을 읽고 씁니다.</summary>
    internal sealed class SaveFiles
    {
        private const int CorruptFilesKept = 3;

        private readonly string _folder;
        private readonly string _path;
        private readonly string _backupPath;
        private readonly string _tempPath;
        private readonly string _oldBackupPath;

        public SaveFiles(string folder, string fileName)
        {
            _folder = folder;
            _path = Path.Combine(folder, fileName);
            _backupPath = _path + ".bak";
            _tempPath = _path + ".tmp";
            _oldBackupPath = _path + ".old";
        }

        /// <summary>시험에서 파일 작업 하나를 골라 실패시키려고, 바꾸기 직전에 그 파일 경로로 부릅니다.</summary>
        public Action<string> BeforeStep { get; set; }

        /// <summary>파일이 없으면 null입니다.</summary>
        public byte[] ReadMain() => ReadIfExists(_path);

        /// <summary>파일이 없으면 null입니다.</summary>
        public byte[] ReadBackup() => ReadIfExists(_backupPath);

        /// <summary>
        /// 검사값이 맞는 임시 파일이 있는지 봅니다. 쓰기가 이름 바꾸기 전에 끊긴 것이며 본 파일과 백업보다 새 저장입니다.
        /// </summary>
        public bool HasIntactTemp()
        {
            byte[] temp = ReadIfExists(_tempPath);
            return temp != null && SaveFileFormat.Decode(temp, out _, out _) != SaveFileState.Bad;
        }

        /// <summary>끊긴 쓰기를 마저 끝냅니다. 본 파일이 남아 있으면 깨진 파일이므로 따로 남깁니다.</summary>
        public void PromoteTemp()
        {
            if (File.Exists(_path))
            {
                SetAsideMain();
            }

            Move(_tempPath, _path);
        }

        /// <summary>
        /// 임시 파일에 다 쓴 뒤 이름을 바꿉니다. 직전 본 파일은 백업이 됩니다.
        /// 실패하면 본 파일과 백업을 되돌리고 임시 파일을 지운 다음 예외를 던집니다.
        /// </summary>
        public void Write(byte[] bytes)
        {
            Directory.CreateDirectory(_folder);
            try
            {
                WriteTemp(bytes);

                // 본 파일이 없으면 백업이 유일한 저장본이므로 그대로 둡니다.
                if (File.Exists(_path))
                {
                    ReplaceMain();
                }
                else
                {
                    Move(_tempPath, _path);
                }
            }
            catch
            {
                // 남겨 두면 다음 Load가 실패한 저장을 적용할 수 있습니다.
                TryDeleteFile(_tempPath);
                throw;
            }
        }

        private void WriteTemp(byte[] bytes)
        {
            using (var stream = new FileStream(_tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                BeforeStep?.Invoke(_tempPath);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        // 옛 백업은 새 본 파일이 자리 잡은 뒤에만 지웁니다. 그 전까지는 .old에 두어 되돌릴 수 있게 합니다.
        private void ReplaceMain()
        {
            Delete(_oldBackupPath);
            bool hadBackup = File.Exists(_backupPath);
            if (hadBackup)
            {
                Move(_backupPath, _oldBackupPath);
            }

            try
            {
                Move(_path, _backupPath);
                Move(_tempPath, _path);
            }
            catch
            {
                if (!File.Exists(_path))
                {
                    TryMove(_backupPath, _path);
                }

                if (hadBackup && !File.Exists(_backupPath))
                {
                    TryMove(_oldBackupPath, _backupPath);
                }

                throw;
            }

            TryDeleteFile(_oldBackupPath);
        }

        /// <summary>이 저장의 파일을 모두 지웁니다. 중간에 실패해도 옛 백업이 되살아나지 않게 본 파일을 마지막에 지웁니다.</summary>
        public void DeleteAll()
        {
            try
            {
                for (int number = 1; number <= CorruptFilesKept; number++)
                {
                    Delete(CorruptPath(number));
                }

                Delete(_tempPath);
                Delete(_oldBackupPath);
                Delete(_backupPath);
                Delete(_path);
            }
            catch (DirectoryNotFoundException)
            {
                // 폴더가 없으면 지울 것도 없습니다.
            }
        }

        public bool HasSetAside()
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

        public void SetAsideMain() => SetAside(_path);

        public void SetAsideBackup() => SetAside(_backupPath);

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

        // 이미 난 예외를 덮지 않도록, 뒷정리 실패는 넘어갑니다.
        private void TryMove(string from, string to)
        {
            try
            {
                Move(from, to);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
            }
        }

        private void TryDeleteFile(string path)
        {
            try
            {
                Delete(path);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
            }
        }

        private void Move(string from, string to)
        {
            BeforeStep?.Invoke(from);
            File.Move(from, to);
        }

        private void Delete(string path)
        {
            BeforeStep?.Invoke(path);
            File.Delete(path);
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
                        Move(CorruptPath(number), CorruptPath(next));
                    }

                    next++;
                }
            }

            if (next > CorruptFilesKept)
            {
                Delete(CorruptPath(1));
                for (int number = 2; number <= CorruptFilesKept; number++)
                {
                    Move(CorruptPath(number), CorruptPath(number - 1));
                }

                next = CorruptFilesKept;
            }

            Move(path, CorruptPath(next));
        }

        private string CorruptPath(int number)
        {
            return _path + ".corrupt-" + number.ToString(CultureInfo.InvariantCulture);
        }
    }
}
