using System;

namespace Foxify.Models
{
    public class ColumnStats
    {
        public double Sum;
        public int Count;
        public double Min = double.PositiveInfinity;
        public double Max = double.NegativeInfinity;

        public bool HasValue { get { return Count > 0; } }

        public void Add(double v)
        {
            if (double.IsNaN(v)) return;
            Sum += v;
            Count++;
            if (v < Min) Min = v;
            if (v > Max) Max = v;
        }

        public double Average()
        {
            return Count > 0 ? (Sum / Count) : double.NaN;
        }
    }
}
