using System;
using System.Collections.Generic;

namespace UniCore.Picking
{
    /// <summary>
    /// 가중치에 비례하는 확률로 하나를 뽑습니다. 만든 뒤에는 바뀌지 않고, 뽑을 때 메모리를 할당하지 않습니다.
    /// </summary>
    public sealed class WeightedPicker<T>
    {
        private readonly T[] _items;
        private readonly double[] _weights;
        private readonly double _total;
        private readonly int _lastIndex;

        /// <summary>항목과 각 항목의 가중치를 정합니다. 가중치는 0 이상이고 하나는 0보다 커야 합니다.</summary>
        public WeightedPicker(IReadOnlyList<T> items, Func<T, double> weight)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items), "항목 목록을 넣으세요.");
            }

            if (weight == null)
            {
                throw new ArgumentNullException(nameof(weight), "가중치를 알려 주는 함수를 넣으세요.");
            }

            _items = new T[items.Count];
            _weights = new double[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                _items[i] = items[i];
                _weights[i] = Checked(weight(items[i]), i);
                _total += _weights[i];
                if (_weights[i] > 0)
                {
                    _lastIndex = i;
                }
            }

            if (!(_total > 0) || double.IsPositiveInfinity(_total))
            {
                throw new ArgumentException("가중치 합은 0보다 크고 유한해야 합니다.", nameof(weight));
            }
        }

        /// <summary>항목 수입니다. 가중치 0인 항목도 셉니다.</summary>
        public int Count => _items.Length;

        /// <summary>하나를 뽑습니다. 돈이 걸린 뽑기는 서버에서 뽑으세요.</summary>
        public T Pick(Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random), "System.Random을 넣으세요.");
            }

            return Pick(random.NextDouble());
        }

        /// <summary>0 이상 1 미만의 값(서버가 준 값, 시험 값)에 해당하는 항목을 돌려줍니다.</summary>
        public T Pick(double roll01)
        {
            if (!(roll01 >= 0 && roll01 < 1))
            {
                throw new ArgumentOutOfRangeException(nameof(roll01), "0 이상 1 미만의 값을 넣으세요.");
            }

            double target = roll01 * _total;
            double sum = 0;
            for (int i = 0; i < _lastIndex; i++)
            {
                sum += _weights[i];
                if (target < sum)
                {
                    return _items[i];
                }
            }

            // 소수 계산 오차로 target이 끝까지 남아도 가중치 0인 항목은 나오지 않는다.
            return _items[_lastIndex];
        }

        /// <summary>index번째 항목이 뽑힐 확률(0~1)입니다. 확률 안내에 씁니다.</summary>
        public double GetChance(int index)
        {
            if (index < 0 || index >= _weights.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index), "항목 목록 안의 번호를 넣으세요.");
            }

            return _weights[index] / _total;
        }

        private static double Checked(double weight, int index)
        {
            if (!(weight >= 0) || double.IsPositiveInfinity(weight))
            {
                throw new ArgumentException($"{index}번째 항목의 가중치는 0 이상의 유한한 값이어야 합니다.", nameof(weight));
            }

            return weight;
        }
    }
}
