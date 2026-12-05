using CryptoExchange.Net;
using MathNet.Numerics.Statistics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;
using TorchSharp.Modules;
using static Cramos.Asset;
using static Plotly.NET.StyleParam.LinearAxisId;

namespace Cramos
{

    public class ITA : TA
    {

        public ITA(MicroMetric.ID pMM, Instrument.LENSE res, int? pCount, tinet.indicator pIndicator, Func<Bar.Metric, double>? pSelector = null) : base(pMM, res, pCount, (x) => RawIndicators.executeSimple(pIndicator, x.Count(), x.Count(), x), pSelector)
        {
        }
         

        protected override IEnumerable<double> postProcess(IEnumerable<double> pSeries)
        {
            return base.postProcess(pSeries);
        }

        /*

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override void receiveFeed(Asset pAsset, EXU pUpdate)
        {
            base.receiveFeed(pAsset, pUpdate);
        }
        */


       // public override List<FeatureServiceEntry> getFeatures(string pPrefix, int pDepth, bool pHidden) => FeatureHelper.getFeatures(this, pPrefix, pDepth, pHidden);
        //(new FeatureHelper(this)).getFeatures(this, pPrefix, pDepth, pHidden);
    }
}


