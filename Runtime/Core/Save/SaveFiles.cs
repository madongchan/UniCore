using System.Globalization;
using System.IO;

namespace UniCore.Save
{
    /// <summary>저장 하나가 쓰는 파일들(본 파일, .bak, .tmp, .corrupt-N)을 읽고 씁니다.</summary>
    internal sealed class SaveFiles
    {
        private const int CorruptFilesKept = 3;

        private readonly string _folder;
        private readonly string _path;
        private readonly string _backupPath;
        private readonly string _tempPath;

        public SaveFiles(string folder, string fileName)
        {
            _folder = folder;
            _path = Path.Combine(folder, fileName);
            _backupPath = _path + ".bak";
            _tempPath = _path + ".tmp";
        }

        /// <summary>파일이 없으면 null입니다.</summary>
        public byte[] ReadMain() => ReadIfExists(_path);

        /// <summary>파일이 없으면 null입니다.</summary>
        public byte[] ReadBackup() => ReadIfExists(_backupPath);

        /// <summary>
        /// 이름을 바꾸기 전에 앱이 죽으면 본 파일은 없고 다 쓴 임시 파일만 남습니다. 그 파일이 가장 새 저장이므로 마저 바꿉니다.
        /// </summary>
        public void FinishInterruptedWrite()
        {
            if (File.Exists(_path))
            {
                return;
            }

            byte[] temp = ReadIfExists(_tempPath);
            if (temp != null && SaveFileFormat.Decode(temp, out _, out _) != SaveFileState.Bad)
            {
                File.Move(_tempPath, _path);
            }
        }

        /// <summary>임시 파일에 다 쓴 뒤 이름을 바꿉니다. 직전 본 파일은 백업이 됩니다.</summary>
        public void Write(byte[] bytes)
        {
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

        /// <summary>이 저장의 파일을 모두 지웁니다. 중간에 실패해도 옛 백업이 되살아나지 않게 본 파일을 마지막에 지웁니다.</summary>
        public void DeleteAll()
        {
            try
            {
                for (int number = 1; number <= CorruptFilesKept; number++)
                {
                    File.Delete(CorruptPath(number));
                }

                File.Delete(_tempPath);
                File.Delete(_backupPath);
                File.Delete(_path);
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
