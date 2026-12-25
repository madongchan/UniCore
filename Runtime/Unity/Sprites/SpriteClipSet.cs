using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniCore.Sprites
{
    /// <summary>
    /// 이름으로 찾는 SpriteClip 묶음입니다.
    /// </summary>
    [CreateAssetMenu(menuName = "UniCore/SpriteClipSet")]
    public sealed class SpriteClipSet : ScriptableObject
    {
        [SerializeField] private SpriteClip[] _clips = new SpriteClip[0];

        /// <summary>이름이 같은 첫 동작을 돌려줍니다. 없으면 KeyNotFoundException이 납니다.</summary>
        public SpriteClip Find(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            for (int i = 0; i < _clips.Length; i++)
            {
                if (_clips[i] != null && _clips[i].Name == name)
                {
                    return _clips[i];
                }
            }

            throw new KeyNotFoundException($"No clip '{name}' in SpriteClipSet '{this.name}'.");
        }

        internal void SetClips(params SpriteClip[] clips)
        {
            _clips = clips;
        }
    }
}
