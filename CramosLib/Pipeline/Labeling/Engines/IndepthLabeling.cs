using CryptoExchange.Net;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CramosLib.Pipeline.Labeling.Engines
{/*
    public class IndepthLabeling : LabelEngine
    {
        public static string TAG = typeof(IndepthLabeling).Name;

        private double exchangeOrderDelay = Settings.ORDER_EXECUTION_DURATION;
        private Params parameters;
        public TimeFilter filter;
        private List<EXU> buffer;
        private SortedList<long, Label> result;

        public IndepthLabeling()
        {          
        }
         
        public bool start(Asset pAsset, Params pParameters, List<EXU> pBuffer)
        {
            try
            {
                Log.debug("LABEL", "Starting Labeling process for (" + pAsset.fqsymbol + ")");

                this.parameters = pParameters;
                this.buffer = pBuffer;
                this.result = new SortedList<long, Label>();       
                this.filter = new TimeFilter(4*pParameters.labelsPerHour.First());

                // Log.info("LABEL", "Labeler resulted in (@@@ " + result.Count() + " @@@) labels for asset (" + pAsset.fqsymbol + ")");
            }
            catch (Exception e)
            {
                Log.error("LABELLER", "Exception during labelling (" + e.Message + ")", e);
            }

            return false;
        }


        public SortedList<long, Label> getLabels()
        {
            return this.result;
        }

        private bool isPreBuyPhase(EXU current, EXU pNext, double? pExchangeOrderDelay)
        {
            return pExchangeOrderDelay.HasValue == false || (pNext.datetime - current.datetime).TotalSeconds <= pExchangeOrderDelay.Value;
        }

        private bool isPreExitPhase(EXU current, EXU pNext, double? pExchangeOrderDelay)
        {
            return pExchangeOrderDelay.HasValue == false || (pNext.datetime - current.datetime).TotalSeconds <= pExchangeOrderDelay.Value * 2;
        }
        public void evaluateEntryPoint(Job pJob, Asset pAsset, List<EXU> pBuffer, int pIndex, double? pPreviousPrice)
        {
            //Log.info("LABELER", "Analyzing ("+pIndex+") ("+pBuffer[pIndex].datetime+")");

            Label label = null;
            var maxTimeFrame = pJob.parameters.maxTimeFrame.First();
            var minGain = pJob.parameters.minGain.First();
            var maxDrawDown = pJob.parameters.maxDrawDown.First();            
            var current = this.buffer[pIndex];
            var finishLine = current.datetime.AddSeconds(maxTimeFrame);
            double drawDown = 0d, timeframe = 0d, tgain = 0d;

            double? fillPrice = null, lastPrice = null, gain = null;
            int i = 0;

            var minGainAbs = current.price * minGain;
            var maxDrawDownAbs = current.price * maxDrawDown;

            while (this.buffer.Count > ((pIndex) + (++i)))
            {

                var next = this.buffer[pIndex + i];

                if (label == null && lastPrice.HasValue && next.price == lastPrice)
                    continue;

                lastPrice = next.price;

                var isPrebuy = isPreBuyPhase(current, next, this.exchangeOrderDelay);
                var isPreExit = isPreExitPhase(current, next, this.exchangeOrderDelay);

                drawDown = Math.Min(next.price - current.price, drawDown);
                tgain = Math.Max(next.price - current.price, tgain);

                if (fillPrice.HasValue == false && isPrebuy == false)
                    fillPrice = next.price;

                if (isPreExit == false)
                    gain = Math.Max(next.price - fillPrice.Value, gain ?? 0d);

                //  Log.debug("LABELRUNNER", "At (" + current.datetime.ToString("HH:mm:ss fff") + "@" + pIndex + ") vs (" + next.datetime.ToString("HH:mm:ss fff") + "@" + i + ") at price ("+next.price+") vs entry ("+current.price+") vs delayed fill ("+price+") drawdown (" + drawDown + ") with gain (" + gain + ")");

                if (gain.HasValue && minGainAbs <= gain.Value && next.datetime < finishLine && isPreExit == false)
                {
                    label = new Label()
                    {
                        id = current.id,
                        direction = +1,
                        tag = current.datetime,
                        drawdown = drawDown,
                        gain = gain.Value,
                        duration = (next.datetime - current.datetime).TotalSeconds,
                        potential = gain.Value
                    };

                    Log.debug("LABELRUNER", "Finished with tag, start (" + current.datetime.ToString("dd/MM HH:mm:ss fff") + ") stop (" + next.datetime.ToString("dd/MM HH:mm:ss fff") + ") with drawdown (" + drawDown + ") with gain (" + gain + ") and potential (" + label.risk + ")");

                    break;
                }

                if (next.datetime > finishLine || Math.Abs(drawDown) > Math.Abs(maxDrawDownAbs))
                    break;
            }

            if (label == null)
                return;
 
            finishLine = current.datetime.AddSeconds(maxTimeFrame);

            // explore potential
            drawDown = 0;
            while (this.buffer.Count > (pIndex + (++i)))
            {
                var next = this.buffer[pIndex + i];

                var delta = next.price - fillPrice.Value;
                drawDown = Math.Min(drawDown, delta);

                label.potential = Math.Max(label.potential, delta);

                if (Math.Abs(drawDown) > Math.Abs(maxDrawDownAbs))
                    break;

                if (next.datetime > finishLine)
                    break;
            }

            Counters.get().Labels++;
//            this.cramos.mod<Counter>().Count("Labels");
        //    Log.info("LABELS", "Label adding ("+label.tag+") ("+label.id+")");
            pJob.labels.add(label);

            this.filter.add(label.tag);
        }    
    
}*/
}
