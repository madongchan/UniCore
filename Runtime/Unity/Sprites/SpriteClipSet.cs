using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniCore.Sprites
{
    /// <summary>
    /// 이름으로 찾는 SpriteClip 묶음입니다.
    /// </summary>
    [CreateAssetMenu(menuName = "UniCore/Sprites/Sprite Clip Set")]
    public sealed class SpriteClipSet : ScriptableObject
    {
        [Tooltip("동작 목록. 이름이 같으면 앞의 것을 씁니다.")]
        [SerializeField] private SpriteClip[] _clips = new SpriteClip[0];

        // 빈 목록에 처음 추가한 동작은 초당 프레임 수가 0이라 재생되지 않습니다.
        internal void OnValidate()
        {
            foreach (SpriteClip clip in _clips)
            {
                clip?.FillBlank();
            }
        }

        /// <summary>코드에서 묶음을 만듭니다. 목록은 복사합니다. 다 쓴 묶음은 만든 쪽에서 Destroy하세요.</summary>
        public static SpriteClipSet Create(IReadOnlyList<SpriteClip> clips)
        {
            if (clips == null)
            {
                throw new ArgumentNullException(nameof(clips), "동작 목록을 넣으세요.");
            }

            var copy = new SpriteClip[clips.Count];
            var names = new HashSet<string>();
            for (int i = 0; i < copy.Length; i++)
            {
                SpriteClip clip = clips[i];
                if (clip == null || string.IsNullOrEmpty(clip.Name))
                {
                    throw new ArgumentException($"{i}번 동작이 null이거나 이름이 없습니다.", nameof(clips));
                }

                if (!names.Add(clip.Name))
                {
                    throw new ArgumentException($"동작 이름 '{clip.Name}'이(가) 두 번 쓰였습니다.", nameof(clips));
                }

                copy[i] = clip;
            }

            SpriteClipSet set = CreateInstance<SpriteClipSet>();
            set._clips = copy;
            return set;
        }

        /// <summary>이름이 같은 첫 동작을 돌려줍니다. 없으면 KeyNotFoundException이 납니다.</summary>
        public SpriteClip Find(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name), "찾을 동작 이름을 넣으세요.");
            }

            for (int i = 0; i < _clips.Length; i++)
            {
                if (_clips[i] != null && _clips[i].Name == name)
                {
                    return _clips[i];
                }
            }

            string names = string.Join(", ", Array.ConvertAll(_clips, clip => clip?.Name));
            throw new KeyNotFoundException($"SpriteClipSet '{this.name}'에 '{name}' 동작이 없습니다. 있는 이름: {names}");
        }

    }
}
