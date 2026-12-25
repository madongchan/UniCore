using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UniCore.Pooling;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniCore.Sprites
{
    public class PooledSpriteClipTests
    {
        private Texture2D _texture;
        private Sprite[] _frames;
        private SpriteClipSet _set;
        private SpriteClipPlayer _prefab;
        private PrefabPool<SpriteClipPlayer> _pool;
        private int _finished;

        [SetUp]
        public void SetUp()
        {
            _texture = new Texture2D(2, 1);
            _frames = new[]
            {
                Sprite.Create(_texture, new Rect(0f, 0f, 1f, 1f), Vector2.zero),
                Sprite.Create(_texture, new Rect(1f, 0f, 1f, 1f), Vector2.zero)
            };
            _set = SpriteClipSet.Create(new[]
            {
                new SpriteClip("boom", _frames, 1f, false),
                new SpriteClip("walk", _frames, 1f, true)
            });
            var item = new GameObject("Effect", typeof(SpriteRenderer));
            item.SetActive(false);
            _prefab = item.AddComponent<SpriteClipPlayer>();
            _prefab.ClipSet = _set;
            typeof(SpriteClipPlayer)
                .GetField("_startClip", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_prefab, "boom");
            item.SetActive(true);
            _pool = new PrefabPool<SpriteClipPlayer>(_prefab);
            _finished = 0;
        }

        [TearDown]
        public void TearDown()
        {
            _pool.Dispose();
            Object.DestroyImmediate(_prefab.gameObject);
            Object.DestroyImmediate(_set);
            foreach (Sprite frame in _frames)
            {
                Object.DestroyImmediate(frame);
            }

            Object.DestroyImmediate(_texture);
        }

        private static Sprite Shown(SpriteClipPlayer player)
        {
            return player.GetComponent<SpriteRenderer>().sprite;
        }

        [UnityTest]
        public IEnumerator FinishedEffect_Reused_PlaysAgain()
        {
            SpriteClipPlayer effect = _pool.Get();
            effect.Finished += _ => _finished++;
            yield return null;
            effect.Tick(5f);
            _pool.Return(effect);

            Assert.AreSame(effect, _pool.Get());

            Assert.AreSame(_frames[0], Shown(effect));
            effect.Tick(5f);
            Assert.AreEqual(2, _finished);
        }

        [UnityTest]
        public IEnumerator ReturnedMidPlay_Reused_StartsWithStartClip()
        {
            SpriteClipPlayer effect = _pool.Get();
            yield return null;
            effect.Play("walk");
            effect.Tick(1f);
            _pool.Return(effect);
            Assert.IsNull(effect.Current);

            _pool.Get();

            Assert.AreEqual("boom", effect.Current);
            Assert.AreSame(_frames[0], Shown(effect));
        }

        [UnityTest]
        public IEnumerator ClipSetSwappedWhenTaken_StartClipPlays([Values] bool isReused)
        {
            var other = SpriteClipSet.Create(new[] { new SpriteClip("boom", new[] { _frames[1] }, 1f, false) });
            SpriteClipPlayer effect = _pool.Get();
            if (isReused)
            {
                yield return null;
                _pool.Return(effect);
                _pool.Get();
            }

            effect.ClipSet = other;
            yield return null;

            Assert.AreEqual("boom", effect.Current);
            Assert.AreSame(_frames[1], Shown(effect));
            Object.DestroyImmediate(other);
        }

        [UnityTest]
        public IEnumerator SwitchedOffAndOnMidPlay_Continues()
        {
            SpriteClipPlayer effect = _pool.Get();
            yield return null;
            effect.Play("walk");
            effect.Tick(1f);

            effect.gameObject.SetActive(false);
            effect.gameObject.SetActive(true);

            Assert.AreEqual("walk", effect.Current);
            Assert.AreSame(_frames[1], Shown(effect));
        }

        [UnityTest]
        public IEnumerator FinishedThenSwitchedOffAndOn_PlaysStartClip()
        {
            SpriteClipPlayer effect = _pool.Get();
            yield return null;
            effect.Tick(5f);

            effect.gameObject.SetActive(false);
            effect.gameObject.SetActive(true);

            Assert.AreSame(_frames[0], Shown(effect));
        }
    }
}
