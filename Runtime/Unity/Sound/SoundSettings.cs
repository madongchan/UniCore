using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniCore.Sound
{
    /// <summary>게임에서 쓰는 소리 목록.</summary>
    [CreateAssetMenu(menuName = "UniCore/Sound Settings")]
    public sealed class SoundSettings : ScriptableObject
    {
        [SerializeField] private List<SoundEntry> _entries = new List<SoundEntry>();

        internal List<SoundEntry> Entries => _entries;

        /// <summary>이름이 같은 소리를 찾습니다. 없으면 KeyNotFoundException.</summary>
        public SoundEntry Find(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("소리 이름이 비어 있습니다.", nameof(name));
            }

            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i] != null && string.Equals(_entries[i].Name, name, StringComparison.Ordinal))
                {
                    return _entries[i];
                }
            }

            throw new KeyNotFoundException($"'{base.name}' 에셋에 '{name}' 소리가 없습니다.");
        }
    }
}
