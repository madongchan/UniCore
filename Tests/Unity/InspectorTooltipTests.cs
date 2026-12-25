using System;
using System.Reflection;
using NUnit.Framework;
using UniCore.Layout;
using UniCore.Sound;
using UniCore.Sprites;
using UniCore.UI;
using UnityEngine;

namespace UniCore.Unity.Tests
{
    public class InspectorTooltipTests
    {
        [TestCase(typeof(Popup))]
        [TestCase(typeof(PressButton))]
        [TestCase(typeof(SafeArea))]
        [TestCase(typeof(SoundPlayer))]
        [TestCase(typeof(SoundEntry))]
        [TestCase(typeof(SoundSettings))]
        [TestCase(typeof(SpriteClip))]
        [TestCase(typeof(SpriteClipSet))]
        [TestCase(typeof(SpriteClipPlayer))]
        public void InspectorFields_HaveTooltip(Type type)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (FieldInfo field in type.GetFields(flags))
            {
                bool isSerialized = field.IsPublic || field.IsDefined(typeof(SerializeField));
                if (isSerialized)
                {
                    Assert.IsTrue(field.IsDefined(typeof(TooltipAttribute)), $"{type.Name}.{field.Name}");
                }
            }
        }
    }
}
