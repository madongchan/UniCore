using System;
using System.Collections.Generic;

namespace UniCore.Save
{
    /// <summary><see cref="SaveStore{T}"/>의 설정.</summary>
    public sealed class SaveOptions<T> where T : class
    {
        /// <summary>저장 폴더. 보통 Application.persistentDataPath입니다.</summary>
        public string Folder { get; set; }

        /// <summary>경로가 없는 파일 이름. 저장소마다 다르게 둡니다.</summary>
        public string FileName { get; set; }

        /// <summary>지금 데이터 버전. 1부터 시작합니다.</summary>
        public int Version { get; set; }

        /// <summary>데이터와 글자를 바꾸는 직렬화기.</summary>
        public ISaveSerializer<T> Serializer { get; set; }

        /// <summary>저장이 없거나 쓸 수 없을 때의 데이터를 만듭니다.</summary>
        public Func<T> CreateDefault { get; set; }

        /// <summary>키 n의 함수는 버전 n 글자를 버전 n+1 글자로 바꿉니다.</summary>
        public IReadOnlyDictionary<int, Func<string, string>> Migrations { get; set; }

        /// <summary>
        /// 불러올 때와 쓰기 직전에 검사합니다. false거나 예외면 불러올 때는 Unreadable(파일은 그대로 둠)이고, 쓸 때는 쓰지 않습니다.
        /// </summary>
        public Func<T, bool> IsValid { get; set; }

        /// <summary>MarkDirty 뒤 파일에 쓰기까지 기다리는 시간(초). 0이면 다음 Tick에 씁니다.</summary>
        public double DelaySeconds { get; set; } = 1;
    }
}
