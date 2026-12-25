using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UniCore.UI;
using UnityEngine;

namespace UniCore
{
    public class MessageSignatureTests
    {
        private static readonly Type[] NoParameter = Type.EmptyTypes;
        private static readonly Type[] OneBool = { typeof(bool) };

        // 이름이 같으면 private이어도 Unity가 메시지로 봅니다. 값은 Unity가 받는 매개변수입니다.
        private static readonly Dictionary<string, Type[]> Messages = new Dictionary<string, Type[]>
        {
            { "Awake", NoParameter },
            { "Start", NoParameter },
            { "OnEnable", NoParameter },
            { "OnDisable", NoParameter },
            { "OnDestroy", NoParameter },
            { "Update", NoParameter },
            { "LateUpdate", NoParameter },
            { "FixedUpdate", NoParameter },
            { "Reset", NoParameter },
            { "OnValidate", NoParameter },
            { "OnGUI", NoParameter },
            { "OnApplicationQuit", NoParameter },
            { "OnApplicationPause", OneBool },
            { "OnApplicationFocus", OneBool },
            { "OnTransformParentChanged", NoParameter },
            { "OnTransformChildrenChanged", NoParameter },
            { "OnRectTransformDimensionsChange", NoParameter },
            { "OnCanvasGroupChanged", NoParameter },
        };

        [Test]
        public void MethodsNamedLikeMessages_TakeWhatUnityAccepts()
        {
            const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
                BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            // UniCore 어셈블리는 UnityEngine을 쓰지 않으므로 UniCore.Unity만 봅니다.
            IEnumerable<string> wrong =
                from type in typeof(Popup).Assembly.GetTypes()
                where typeof(MonoBehaviour).IsAssignableFrom(type) || typeof(ScriptableObject).IsAssignableFrom(type)
                from method in type.GetMethods(Declared)
                where Messages.TryGetValue(method.Name, out Type[] accepted)
                    && !method.GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(accepted)
                select $"{type.Name}.{method.Name}({string.Join(", ", method.GetParameters().Select(p => p.ParameterType.Name))})";

            Assert.IsEmpty(string.Join("\n", wrong));
        }
    }
}
