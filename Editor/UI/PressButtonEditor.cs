using UnityEditor;
using UnityEditor.UI;

namespace UniCore.UI
{
    [CustomEditor(typeof(PressButton), true)]
    [CanEditMultipleObjects]
    internal sealed class PressButtonEditor : ButtonEditor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_pressedScale"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_scaleSeconds"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_repeatBlockSeconds"));
            serializedObject.ApplyModifiedProperties();
            base.OnInspectorGUI();
        }
    }
}
