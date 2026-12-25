using System;

namespace UniCore.Formatting
{
    /// <summary>
    /// 낱말의 받침에 맞는 조사를 붙입니다. 읽는 법을 알 수 없으면(영어 등) "을(를)"처럼 둘 다 씁니다.
    /// </summary>
    public static class KoreanParticle
    {
        private const string Marks = " \t\r\n\")]}'.,!?~:;*_”’」』】〉》）…·";

        private enum Ending
        {
            Unknown,
            Vowel,
            Rieul,
            Consonant,
        }

        /// <summary>word 뒤에 조사를 붙여 돌려줍니다. 끝의 괄호, 따옴표, 문장 부호, 꾸밈 태그는 건너뛰고 읽습니다.</summary>
        public static string Attach(string word, ParticlePair pair)
        {
            if (word == null)
            {
                throw new ArgumentNullException(nameof(word), "조사를 붙일 낱말을 넣으세요.");
            }

            return word + Choose(Read(word, LastSpoken(word)), pair);
        }

        private static string Choose(Ending ending, ParticlePair pair)
        {
            bool isVowel = ending == Ending.Vowel;
            bool isUnknown = ending == Ending.Unknown;
            switch (pair)
            {
                case ParticlePair.Object:
                    return isUnknown ? "을(를)" : isVowel ? "를" : "을";
                case ParticlePair.Subject:
                    return isUnknown ? "이(가)" : isVowel ? "가" : "이";
                case ParticlePair.Topic:
                    return isUnknown ? "은(는)" : isVowel ? "는" : "은";
                case ParticlePair.And:
                    return isUnknown ? "과(와)" : isVowel ? "와" : "과";
                case ParticlePair.Direction:
                    return isUnknown ? "(으)로" : isVowel || ending == Ending.Rieul ? "로" : "으로";
                default:
                    throw new ArgumentOutOfRangeException(nameof(pair), "ParticlePair에 있는 값을 넣으세요.");
            }
        }

        private static int LastSpoken(string word)
        {
            int index = word.Length - 1;
            while (index >= 0)
            {
                int tag = word[index] == '>' ? TagStart(word, index) : -1;
                if (tag >= 0)
                {
                    index = tag - 1;
                }
                else if (word[index] == '>' || Marks.IndexOf(word[index]) >= 0)
                {
                    index--;
                }
                else
                {
                    break;
                }
            }

            return index;
        }

        /// <summary>end가 꾸밈 태그의 끝이면 시작 위치를, 아니면 -1을 돌려준다. "&lt;햄스터&gt;"는 태그가 아니다.</summary>
        private static int TagStart(string word, int end)
        {
            int start = word.LastIndexOf('<', end);
            if (start < 0 || start + 1 >= end)
            {
                return -1;
            }

            char first = word[start + 1];
            bool isTag = first == '/' || first == '#' || (first < 128 && char.IsLetter(first));
            return isTag ? start : -1;
        }

        private static Ending Read(string word, int index)
        {
            if (index < 0)
            {
                return Ending.Unknown;
            }

            char last = word[index];
            if (last >= '가' && last <= '힣')
            {
                int final = (last - '가') % 28;
                return final == 0 ? Ending.Vowel : final == 8 ? Ending.Rieul : Ending.Consonant;
            }

            if (last >= '1' && last <= '9')
            {
                return "RVCVVCRRV"[last - '1'] switch
                {
                    'V' => Ending.Vowel,
                    'R' => Ending.Rieul,
                    _ => Ending.Consonant,
                };
            }

            if (last == '0')
            {
                return ReadZero(word, index);
            }

            return last == '%' ? Ending.Vowel : Ending.Unknown;
        }

        /// <summary>0으로 끝나면 영, 십, 백, 천, 만, 억, 조, 경으로 읽는다. 이 가운데 "조"만 받침이 없다.</summary>
        private static Ending ReadZero(string word, int index)
        {
            int zeros = 0;
            for (; index >= 0 && (word[index] == '0' || word[index] == ','); index--)
            {
                zeros += word[index] == '0' ? 1 : 0;
            }

            bool isWhole = index >= 0 && word[index] >= '1' && word[index] <= '9';
            return isWhole && zeros >= 12 && zeros < 16 ? Ending.Vowel : Ending.Consonant;
        }
    }
}
