using System;
using System.Globalization;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    public sealed class TestSerializer : ISaveSerializer<TestData>
    {
        public bool ThrowOnSerialize;
        public Action OnSerialize;
        public Action OnDeserialize;

        public string Serialize(TestData data)
        {
            if (ThrowOnSerialize)
            {
                throw new InvalidOperationException("serialize");
            }

            string text = data.Gold.ToString("R", CultureInfo.InvariantCulture) + "|" + data.Name;

            // 글자를 만든 뒤에 불러야 "쓰는 도중의 변경"이 됩니다.
            OnSerialize?.Invoke();
            return text;
        }

        public TestData Deserialize(string text)
        {
            OnDeserialize?.Invoke();
            if (text == "null")
            {
                return null;
            }

            int split = text.IndexOf('|');
            if (split < 0)
            {
                throw new FormatException("no separator");
            }

            return new TestData
            {
                Gold = double.Parse(text.Substring(0, split), CultureInfo.InvariantCulture),
                Name = text.Substring(split + 1)
            };
        }
    }
}
