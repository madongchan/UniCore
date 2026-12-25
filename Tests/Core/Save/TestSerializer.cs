using System;
using System.Globalization;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    public sealed class TestSerializer : ISaveSerializer<TestData>
    {
        public bool ThrowOnSerialize;

        public string Serialize(TestData data)
        {
            if (ThrowOnSerialize)
            {
                throw new InvalidOperationException("serialize");
            }

            return data.Gold.ToString("R", CultureInfo.InvariantCulture) + "|" + data.Name;
        }

        public TestData Deserialize(string text)
        {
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
