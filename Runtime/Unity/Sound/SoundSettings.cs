using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniCore.Sound
{
    /// <summary>게임에서 쓰는 소리 목록.</summary>
    [CreateAssetMenu(menuName = "UniCore/Sound/Sound Settings")]
    public sealed class SoundSettings : ScriptableObject
    {
        [Tooltip("이름으로 재생할 소리들.")]
        [SerializeField] private List<SoundEntry> _entries = new List<SoundEntry>();

        internal List<SoundEntry> Entries => _entries;

        // 빈 목록에 처음 추가한 항목은 음량이 0이라 소리가 나지 않습니다.
        internal void OnValidate()
        {
            foreach (SoundEntry entry in _entries)
            {
                if (entry != null && string.IsNullOrEmpty(entry.Name) && entry.Clip == null && entry.Volume == 0f)
                {
                    entry.Volume = 1f;
                }
            }
        }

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

            string names = string.Join(", ", _entries.ConvertAll(entry => entry?.Name));
            throw new KeyNotFoundException($"'{base.name}' 에셋에 '{name}' 소리가 없습니다. 있는 이름: {names}");
        }
    }
}
