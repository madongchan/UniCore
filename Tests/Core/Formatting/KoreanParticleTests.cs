using System;
using NUnit.Framework;
using UniCore.Formatting;

namespace UniCore.Tests.Formatting
{
    public class KoreanParticleTests
    {
        [TestCase("햄스터", ParticlePair.Object, "햄스터를")]
        [TestCase("침대", ParticlePair.Subject, "침대가")]
        [TestCase("책상", ParticlePair.Object, "책상을")]
        [TestCase("책상", ParticlePair.Subject, "책상이")]
        [TestCase("책상", ParticlePair.Topic, "책상은")]
        [TestCase("햄스터", ParticlePair.Topic, "햄스터는")]
        [TestCase("책상", ParticlePair.And, "책상과")]
        [TestCase("햄스터", ParticlePair.And, "햄스터와")]
        [TestCase("책상", ParticlePair.Direction, "책상으로")]
        [TestCase("햄스터", ParticlePair.Direction, "햄스터로")]
        [TestCase("서울", ParticlePair.Direction, "서울로")]
        [TestCase("서울", ParticlePair.Object, "서울을")]
        public void Hangul_FollowsFinalConsonant(string word, ParticlePair pair, string expected)
        {
            Assert.That(KoreanParticle.Attach(word, pair), Is.EqualTo(expected));
        }

        // 영 일 이 삼 사 오 육 칠 팔 구
        [TestCase("0", "0을", "0으로")]
        [TestCase("1", "1을", "1로")]
        [TestCase("2", "2를", "2로")]
        [TestCase("3", "3을", "3으로")]
        [TestCase("4", "4를", "4로")]
        [TestCase("5", "5를", "5로")]
        [TestCase("6", "6을", "6으로")]
        [TestCase("7", "7을", "7로")]
        [TestCase("8", "8을", "8로")]
        [TestCase("9", "9를", "9로")]
        [TestCase("10", "10을", "10으로")]
        [TestCase("100", "100을", "100으로")]
        [TestCase("1,000", "1,000을", "1,000으로")]
        [TestCase("20000", "20000을", "20000으로")]
        [TestCase("100000000", "100000000을", "100000000으로")]
        [TestCase("1000000000000", "1000000000000를", "1000000000000로")]
        [TestCase("1.0", "1.0을", "1.0으로")]
        public void Numbers_AreReadInKorean(string word, string withObject, string withDirection)
        {
            Assert.That(KoreanParticle.Attach(word, ParticlePair.Object), Is.EqualTo(withObject));
            Assert.That(KoreanParticle.Attach(word, ParticlePair.Direction), Is.EqualTo(withDirection));
        }

        [TestCase("검(+3)", "검(+3)을")]
        [TestCase("\"사과\"", "\"사과\"를")]
        [TestCase("「책」", "「책」을")]
        [TestCase("<햄스터>", "<햄스터>를")]
        [TestCase("<color=red>검</color>", "<color=red>검</color>을")]
        [TestCase("<b><i>사과</i></b> ", "<b><i>사과</i></b> 를")]
        [TestCase("책!", "책!을")]
        [TestCase("50%", "50%를")]
        public void TrailingMarks_AreSkipped(string word, string expected)
        {
            Assert.That(KoreanParticle.Attach(word, ParticlePair.Object), Is.EqualTo(expected));
        }

        [TestCase(ParticlePair.Object, "Tom을(를)")]
        [TestCase(ParticlePair.Subject, "Tom이(가)")]
        [TestCase(ParticlePair.Topic, "Tom은(는)")]
        [TestCase(ParticlePair.And, "Tom과(와)")]
        [TestCase(ParticlePair.Direction, "Tom(으)로")]
        public void UnknownReading_ShowsBoth(ParticlePair pair, string expected)
        {
            Assert.That(KoreanParticle.Attach("Tom", pair), Is.EqualTo(expected));
        }

        [TestCase("")]
        [TestCase("...")]
        [TestCase("ㅋㅋ")]
        public void NothingToRead_ShowsBoth(string word)
        {
            Assert.That(KoreanParticle.Attach(word, ParticlePair.Object), Is.EqualTo(word + "을(를)"));
        }

        [Test]
        public void BadArguments_Throw()
        {
            Assert.That(() => KoreanParticle.Attach(null, ParticlePair.Object), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => KoreanParticle.Attach("책", (ParticlePair)9), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
