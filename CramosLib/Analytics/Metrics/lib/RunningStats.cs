
// <copyright file="RunningStatistics.cs" company="Math.NET">
// Math.NET Numerics, part of the Math.NET Project
// http://numerics.mathdotnet.com
// http://github.com/mathnet/mathnet-numerics
//
// Copyright (c) 2009-2015 Math.NET
//
// Permission is hereby granted, free of charge, to any person
// obtaining a copy of this software and associated documentation
// files (the "Software"), to deal in the Software without
// restriction, including without limitation the rights to use,
// copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the
// Software is furnished to do so, subject to the following
// conditions:
//
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES
// OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT
// HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
// WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
// FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR
// OTHER DEALINGS IN THE SOFTWARE.
// </copyright>
//
// Adapted from the old DescriptiveStatistics and inspired in design
// among others by http://www.johndcook.com/skewness_kurtosis.html

using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Cramos
{
    /// <summary>
    /// Running statistics accumulator, allows updating by adding values
    /// or by combining two accumulators.
    /// </summary>
    /// <remarks>
    /// This type declares a DataContract for out of the box ephemeral serialization
    /// with engines like DataContractSerializer, Protocol Buffers and FsPickler,
    /// but does not guarantee any compatibility between versions.
    /// It is not recommended to rely on this mechanism for durable persistence.
    /// </remarks>

    public struct RunningStats
    {
    
        [DataMember(Order = 1)]
        public long _n;

        [DataMember(Order = 2)]
        public double _min = double.PositiveInfinity;

        [DataMember(Order = 3)]
        public double _max = double.NegativeInfinity;

        [DataMember(Order = 4)]
        public double _alpha;

        [DataMember(Order = 5)]
        public double _beta;

        [DataMember(Order = 6)]
        public double _gamma;

        [DataMember(Order = 7)]
        public double _delta;

        [DataMember(Order = 8)]
        public double _sum;

        public RunningStats()
        {
        }
        /*
        public RunningMetric(Measures pM)
        {
            this._max = pM.maximum;
            this._alpha = pM.alpha;
            this._min = pM.minimum;
            this._n = pM.count;
            this._beta = pM.beta;
            this._gamma = pM.gamma;
            this._delta = pM.delta;
        }
        */
        public RunningStats(IEnumerable<double> values)
        {
            PushRange(values);
        }

        /// <summary>
        /// Gets the total number of samples.
        /// </summary>
        public long Count => _n;

        /// <summary>
        /// Returns the minimum value in the sample data.
        /// Returns NaN if data is empty or if any entry is NaN.
        /// </summary>
        public double Minimum => _n > 0 ? _min : double.NaN;

        /// <summary>
        /// Returns the maximum value in the sample data.
        /// Returns NaN if data is empty or if any entry is NaN.
        /// </summary>
        public double Maximum => _n > 0 ? _max : double.NaN;

        /// <summary>
        /// Evaluates the sample mean, an estimate of the population mean.
        /// Returns NaN if data is empty or if any entry is NaN.
        /// </summary>
        public double Mean => _n > 0 ? _alpha : double.NaN;

        /// <summary>
        /// Estimates the unbiased population variance from the provided samples.
        /// On a dataset of size N will use an N-1 normalizer (Bessel's correction).
        /// Returns NaN if data has less than two entries or if any entry is NaN.
        /// </summary>
        public double Variance => _n < 2 ? double.NaN : _beta / (_n - 1);

        /// <summary>
        /// Evaluates the variance from the provided full population.
        /// On a dataset of size N will use an N normalizer and would thus be biased if applied to a subset.
        /// Returns NaN if data is empty or if any entry is NaN.
        /// </summary>
        public double PopulationVariance => _n < 2 ? double.NaN : _beta / _n;

        /// <summary>
        /// Estimates the unbiased population standard deviation from the provided samples.
        /// On a dataset of size N will use an N-1 normalizer (Bessel's correction).
        /// Returns NaN if data has less than two entries or if any entry is NaN.
        /// </summary>
        public double StandardDeviation => _n < 2 ? double.NaN : Math.Sqrt(_beta / (_n - 1));

        /// <summary>
        /// Evaluates the standard deviation from the provided full population.
        /// On a dataset of size N will use an N normalizer and would thus be biased if applied to a subset.
        /// Returns NaN if data is empty or if any entry is NaN.
        /// </summary>
        public double PopulationStandardDeviation => _n < 2 ? double.NaN : Math.Sqrt(_beta / _n);

        /// <summary>
        /// Estimates the unbiased population skewness from the provided samples.
        /// Uses a normalizer (Bessel's correction; type 2).
        /// Returns NaN if data has less than three entries or if any entry is NaN.
        /// </summary>
        public double Skewness => _n < 3 ? double.NaN : (_n * _gamma * Math.Sqrt(_beta / (_n - 1)) / (_beta * _beta * (_n - 2))) * (_n - 1);

        /// <summary>
        /// Evaluates the population skewness from the full population.
        /// Does not use a normalizer and would thus be biased if applied to a subset (type 1).
        /// Returns NaN if data has less than two entries or if any entry is NaN.
        /// </summary>
        public double PopulationSkewness => _n < 2 ? double.NaN : Math.Sqrt(_n) * _gamma / Math.Pow(_beta, 1.5);

        /// <summary>
        /// Estimates the unbiased population excess kurtosis from the provided samples.
        /// Uses a normalizer (Bessel's correction; type 2).
        /// Returns NaN if data has less than four entries or if any entry is NaN.
        /// </summary>
        public double Kurtosis => _n < 4 ? double.NaN : ((double)_n * _n - 1) / ((_n - 2) * (_n - 3)) * (_n * _delta / (_beta * _beta) - 3 + 6.0 / (_n + 1));

        /// <summary>
        /// Evaluates the population excess kurtosis from the full population.
        /// Does not use a normalizer and would thus be biased if applied to a subset (type 1).
        /// Returns NaN if data has less than three entries or if any entry is NaN.
        /// </summary>
        public double PopulationKurtosis => _n < 3 ? double.NaN : _n * _delta / (_beta * _beta) - 3.0;

        /// <summary>
        /// Update the running statistics by adding another observed sample (in-place).
        /// </summary>
        /// 
        public double last;

        public void Push(double value)
        {
            this.last = value;
            _n++;
            double d = value - _alpha;
            double s = d / _n;
            double s2 = s * s;
            double t = d * s * (_n - 1);

            _alpha += s;
            _delta += t * s2 * (_n * _n - 3 * _n + 3) + 6 * s2 * _beta - 4 * s * _gamma;
            _gamma += t * s * (_n - 2) - 3 * s * _beta;
            _beta += t;

            if (value < _min || double.IsNaN(value))
            {
                _min = value;
            }

            if (value > _max || double.IsNaN(value))
            {
                _max = value;
            }

            _sum += value;
        }

        /// <summary>
        /// Update the running statistics by adding a sequence of observed sample (in-place).
        /// </summary>
        public void PushRange(IEnumerable<double> values)
        {
            foreach (double value in values)
            {
                Push(value);
            }
        }

        /// <summary>
        /// Create a new running statistics over the combined samples of two existing running statistics.
        /// </summary>
        public static RunningStats Combine(RunningStats a, RunningStats b)
        {

            //  Log.console("Combining " + a.Mean + "\t" + a.Variance + "\t" + a._gamma + "\t" + a._delta+"\t co "+a.Count);
            //  Log.console("With      " + b.Mean + "\t" + b.Variance + "\t" + b._gamma + "\t" + b._delta+"\t co "+b.Count);

            if (a._n == 0)
            {
                return b;
            }
            else if (b._n == 0)
            {
                return a;
            }

            long n = a._n + b._n;
            double d = b._alpha - a._alpha;
            double d2 = d * d;
            double d3 = d2 * d;
            double d4 = d2 * d2;

            double m1 = (a._n * a._alpha + b._n * b._alpha) / n;
            double m2 = a._beta + b._beta + d2 * a._n * b._n / n;
            double m3 = a._gamma + b._gamma + d3 * a._n * b._n * (a._n - b._n) / (n * n)
                        + 3 * d * (a._n * b._beta - b._n * a._beta) / n;
            double m4 = a._delta + b._delta + d4 * a._n * b._n * (a._n * a._n - a._n * b._n + b._n * b._n) / (n * n * n)
                        + 6 * d2 * (a._n * a._n * b._beta + b._n * b._n * a._beta) / (n * n) + 4 * d * (a._n * b._gamma - b._n * a._gamma) / n;

            double min = Math.Min(a._min, b._min);
            double max = Math.Max(a._max, b._max);

            var c = new RunningStats { _n = n, _alpha = m1, _beta = m2, _gamma = m3, _delta = m4, _min = min, _max = max };

            //   Log.console("Resulting " + c.Mean + "\t" + c.Variance + "\t" + c._gamma + "\t" + c._delta + "\t co " + c.Count);

            return c;
        }

        public void Clear()
        {
            _n = 0;
            _alpha = 0;
            _beta = 0;
            _gamma = 0;
            _delta = 0;
            _min = double.PositiveInfinity;
            _max = double.NegativeInfinity;
            this.last = 0;
            this._sum = 0;

        }
        public static RunningStats operator +(RunningStats a, RunningStats b)
        {
            return Combine(a, b);
        }

        public double zscore(double pProbe)
        {
            return (pProbe - this.Mean) / this.StandardDeviation;
        }
    }
}