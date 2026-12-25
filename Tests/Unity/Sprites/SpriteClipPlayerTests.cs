using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UniCore.Sprites;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UniCore.Unity.Tests.Sprites
{
    public class SpriteClipPlayerTests
    {
        private Texture2D _texture;
        private Sprite[] _frames;
        private SpriteClipSet _set;
        private GameObject _owner;
        private SpriteClipPlayer _player;
        private SpriteRenderer _renderer;
        private List<string> _finished;

        [SetUp]
        public void SetUp()
        {
            _texture = new Texture2D(4, 1);
            _frames = new Sprite[4];
            for (int i = 0; i < _frames.Length; i++)
            {
                _frames[i] = Sprite.Create(_texture, new Rect(i, 0f, 1f, 1f), Vector2.zero);
            }

            _set = SpriteClipSet.Create(new[]
            {
                new SpriteClip("walk", _frames, 10f, true),
                new SpriteClip("hit", _frames, 10f, false),
                new SpriteClip("empty", new Sprite[0], 10f, true),
                new SpriteClip("still", _frames, 0f, true),
            });
            _set.name = "Hero";

            _owner = new GameObject("Player", typeof(SpriteRenderer));
            _player = _owner.AddComponent<SpriteClipPlayer>();
            _renderer = _owner.GetComponent<SpriteRenderer>();
            _player.ClipSet = _set;
            _finished = new List<string>();
            _player.Finished += _finished.Add;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_owner);
            UnityEngine.Object.DestroyImmediate(_set);
            foreach (Sprite frame in _frames)
            {
                UnityEngine.Object.DestroyImmediate(frame);
            }

            UnityEngine.Object.DestroyImmediate(_texture);
        }

        private void Configure(string field, Action<SerializedProperty> change)
        {
            var serialized = new SerializedObject(_player);
            change(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private void AssertFrame(int number)
        {
            Assert.That(_renderer.sprite, NUnit.Framework.Is.SameAs(_frames[number - 1]));
        }

        [Test]
        public void Clip_KeepsConstructorValues()
        {
            var clip = new SpriteClip("run", _frames, 12f, true);
            Assert.That(clip.Name, NUnit.Framework.Is.EqualTo("run"));
            Assert.That(clip.Frames, NUnit.Framework.Is.SameAs(_frames));
            Assert.That(clip.FramesPerSecond, NUnit.Framework.Is.EqualTo(12f));
            Assert.That(clip.IsLooping, NUnit.Framework.Is.True);
        }

        [Test]
        public void Clip_BadNameOrFrames_Throws()
        {
            Assert.That(() => new SpriteClip(null, _frames, 10f, true), Throws.ArgumentException);
            Assert.That(() => new SpriteClip("", _frames, 10f, true), Throws.ArgumentException);
            Assert.That(() => new SpriteClip("run", null, 10f, true), Throws.ArgumentNullException);
        }

        [Test]
        public void Find_Missing_NamesClipAndAsset()
        {
            Assert.That(_set.Find("walk").Name, NUnit.Framework.Is.EqualTo("walk"));
            Assert.That(() => _set.Find("jump"), Throws.TypeOf<KeyNotFoundException>().With.Message.Contains("jump").And.Message.Contains("Hero"));
            Assert.That(() => _set.Find(null), Throws.ArgumentNullException);
        }

        [Test]
        public void Create_CopiesTheList()
        {
            var clips = new List<SpriteClip> { new SpriteClip("run", _frames, 10f, true) };
            SpriteClipSet set = SpriteClipSet.Create(clips);
            clips.Clear();
            Assert.That(set.Find("run").Name, NUnit.Framework.Is.EqualTo("run"));
            UnityEngine.Object.DestroyImmediate(set);
        }

        [Test]
        public void Create_BadList_Throws()
        {
            var clip = new SpriteClip("run", _frames, 10f, true);
            Assert.That(() => SpriteClipSet.Create(null), Throws.ArgumentNullException);
            Assert.That(() => SpriteClipSet.Create(new SpriteClip[] { null }), Throws.ArgumentException);
            Assert.That(() => SpriteClipSet.Create(new[] { clip, clip }), Throws.ArgumentException.With.Message.Contains("run"));
            var unnamed = JsonUtility.FromJson<SpriteClip>("{}");
            Assert.That(() => SpriteClipSet.Create(new[] { unnamed }), Throws.ArgumentException);
        }

        [Test]
        public void ClipSet_Changed_StopsWithoutFinished()
        {
            SpriteClipSet other = SpriteClipSet.Create(new[] { new SpriteClip("walk", _frames, 10f, true) });
            _player.Play("hit");
            _player.ClipSet = other;
            Assert.That(_player.ClipSet, NUnit.Framework.Is.SameAs(other));
            Assert.That(_player.Current, NUnit.Framework.Is.Null);
            _player.Tick(5f);
            AssertFrame(1);
            Assert.That(_finished, NUnit.Framework.Is.Empty);
            _player.Play("walk");
            Assert.That(_player.Current, NUnit.Framework.Is.EqualTo("walk"));
            UnityEngine.Object.DestroyImmediate(other);
        }

        [Test]
        public void ClipSet_Same_KeepsPlaying()
        {
            _player.Play("walk");
            _player.Tick(0.25f);
            _player.ClipSet = _set;
            Assert.That(_player.Current, NUnit.Framework.Is.EqualTo("walk"));
            _player.Tick(0.1f);
            AssertFrame(4);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Tick_ClipBrokenWhilePlaying_StopsAndLogsOnce(bool emptiesFrames)
        {
            _player.Play("walk");
            var serialized = new SerializedObject(_set);
            SerializedProperty clip = serialized.FindProperty("_clips").GetArrayElementAtIndex(0);
            if (emptiesFrames)
            {
                clip.FindPropertyRelative("_frames").arraySize = 0;
            }
            else
            {
                clip.FindPropertyRelative("_framesPerSecond").floatValue = 0f;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            LogAssert.Expect(LogType.Error, new Regex("walk"));
            _player.Tick(0.1f);
            _player.Tick(0.1f);
            LogAssert.NoUnexpectedReceived();
            AssertFrame(1);
            Assert.That(_finished, NUnit.Framework.Is.Empty);
        }

        [TestCase(false, 1f)]
        [TestCase(true, 2f)]
        public void SelectDelta_FollowsIsUnscaled(bool isUnscaled, float expected)
        {
            Configure("_isUnscaled", property => property.boolValue = isUnscaled);
            Assert.That(_player.SelectDelta(1f, 2f), NUnit.Framework.Is.EqualTo(expected));
        }

        [Test]
        public void Play_ShowsFirstFrame()
        {
            Assert.That(_player.Current, NUnit.Framework.Is.Null);
            _player.Play("walk");
            Assert.That(_player.Current, NUnit.Framework.Is.EqualTo("walk"));
            AssertFrame(1);
        }

        [Test]
        public void Tick_LoopingWraps()
        {
            _player.Play("walk");
            _player.Tick(0.35f);
            AssertFrame(4);
            _player.Tick(0.1f);
            AssertFrame(1);
            Assert.That(_finished, NUnit.Framework.Is.Empty);
        }

        [Test]
        public void Tick_LongDelta_SkipsFrames()
        {
            _player.Play("walk");
            _player.Tick(1000000.25f);
            AssertFrame(3);
        }

        [Test]
        public void NonLooping_FinishesOnceAndKeepsLastFrame()
        {
            _player.Play("hit");
            _player.Tick(0.35f);
            AssertFrame(4);
            Assert.That(_finished, NUnit.Framework.Is.Empty);
            _player.Tick(0.1f);
            _player.Tick(5f);
            AssertFrame(4);
            Assert.That(_finished, NUnit.Framework.Is.EqualTo(new[] { "hit" }));
            Assert.That(_player.Current, NUnit.Framework.Is.EqualTo("hit"));
        }

        [Test]
        public void Play_SameRunningClip_DoesNotRestart()
        {
            _player.Play("walk");
            _player.Tick(0.25f);
            _player.Play("walk");
            AssertFrame(3);
            _player.Tick(0.1f);
            AssertFrame(4);
        }

        [Test]
        public void Play_FinishedClip_Restarts()
        {
            _player.Play("hit");
            _player.Tick(1f);
            _player.Play("hit");
            AssertFrame(1);
            _player.Tick(1f);
            Assert.That(_finished.Count, NUnit.Framework.Is.EqualTo(2));
        }

        [TestCase("walk")]
        [TestCase("hit")]
        public void FinishedHandler_MayPlay(string next)
        {
            _player.Finished += _ =>
            {
                if (_finished.Count == 1)
                {
                    _player.Play(next);
                }
            };
            _player.Play("hit");
            _player.Tick(1f);
            Assert.That(_player.Current, NUnit.Framework.Is.EqualTo(next));
            AssertFrame(1);
            _player.Tick(0.15f);
            AssertFrame(2);
        }

        [TestCase("empty")]
        [TestCase("still")]
        public void Play_UnplayableClip_ThrowsAndKeepsCurrent(string clipName)
        {
            _player.Play("walk");
            Assert.That(() => _player.Play(clipName), Throws.InvalidOperationException.With.Message.Contains(clipName));
            Assert.That(_player.Current, NUnit.Framework.Is.EqualTo("walk"));
        }

        [Test]
        public void Play_WithoutClipSet_Throws()
        {
            _player.ClipSet = null;
            Assert.That(() => _player.Play("walk"), Throws.InvalidOperationException.With.Message.Contains("SpriteClipSet"));
            Assert.That(() => _player.Play(null), Throws.ArgumentNullException);
        }

        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Tick_BadDelta_Throws(float deltaTime)
        {
            Assert.That(() => _player.Tick(deltaTime), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void Start_PlaysStartClip_UnlessAlreadyPlaying()
        {
            Configure("_startClip", property => property.stringValue = "walk");
            _player.Start();
            Assert.That(_player.Current, NUnit.Framework.Is.EqualTo("walk"));
            _player.Play("hit");
            _player.Start();
            Assert.That(_player.Current, NUnit.Framework.Is.EqualTo("hit"));
        }

        [Test]
        public void Tick_AllocatesNothing()
        {
            _player.Play("walk");
            _player.Tick(0.1f);
            Assert.That(() => _player.Tick(0.1f), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Find_UnknownName_ListsClipNames()
        {
            Assert.That(() => _set.Find("wlak"), Throws.TypeOf<KeyNotFoundException>().With.Message.Contains("walk, hit"));
        }

        [Test]
        public void Play_Restart_StartsCurrentClipAgain()
        {
            _player.Play("walk");
            _player.Tick(0.25f);
            _player.Play("walk", false);
            Assert.AreSame(_frames[2], _renderer.sprite);

            _player.Play("walk", true);

            Assert.AreSame(_frames[0], _renderer.sprite);
        }

        [Test]
        public void OnValidate_BlankClip_GetsDefaultFps_OthersKept()
        {
            SpriteClipSet set = ScriptableObject.CreateInstance<SpriteClipSet>();
            var serialized = new SerializedObject(set);
            SerializedProperty clips = serialized.FindProperty("_clips");
            clips.arraySize = 2;
            clips.GetArrayElementAtIndex(1).FindPropertyRelative("_name").stringValue = "still";
            clips.GetArrayElementAtIndex(1).FindPropertyRelative("_framesPerSecond").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            set.OnValidate();
            serialized.Update();

            Assert.AreEqual(12f, clips.GetArrayElementAtIndex(0).FindPropertyRelative("_framesPerSecond").floatValue);
            Assert.AreEqual(0f, clips.GetArrayElementAtIndex(1).FindPropertyRelative("_framesPerSecond").floatValue);
            UnityEngine.Object.DestroyImmediate(set);
        }

        [Test]
        public void ExceptionMessages_AreKorean()
        {
            Assert.That(() => _set.Find("jump"), Throws.TypeOf<KeyNotFoundException>().With.Message.Contains("동작이 없습니다"));
            Assert.That(() => _player.Play("empty"), Throws.InvalidOperationException.With.Message.Contains("프레임이 없습니다"));
            Assert.That(() => _player.Play("still"), Throws.InvalidOperationException.With.Message.Contains("초당 프레임 수"));
            Assert.That(() => _player.Tick(-1f), Throws.TypeOf<ArgumentOutOfRangeException>().With.Message.Contains("0 이상"));
            Assert.That(() => SpriteClipSet.Create(new SpriteClip[] { null }), Throws.ArgumentException.With.Message.Contains("이름이 없습니다"));
            Assert.That(() => new SpriteClip("", _frames, 1f, true), Throws.ArgumentException.With.Message.Contains("비어 있습니다"));
        }
    }
}
