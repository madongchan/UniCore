using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace UniCore.UI
{
    public class PressButtonEditorTests
    {
        [Test]
        public void Inspector_UsesPressButtonEditor()
        {
            var item = new GameObject("Button", typeof(RectTransform));
            Editor editor = Editor.CreateEditor(item.AddComponent<PressButton>());

            Assert.AreEqual("PressButtonEditor", editor.GetType().Name);
            Assert.IsNotNull(editor.serializedObject.FindProperty("_pressedScale"));
            Assert.IsNotNull(editor.serializedObject.FindProperty("_scaleSeconds"));
            Assert.IsNotNull(editor.serializedObject.FindProperty("_repeatBlockSeconds"));

            Object.DestroyImmediate(editor);
            Object.DestroyImmediate(item);
        }
    }
}
