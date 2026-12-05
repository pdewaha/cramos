
using CryptoExchange.Net;
using MathNet.Numerics.LinearAlgebra.Solvers;
using Microsoft.CodeAnalysis;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Serialization;
using System.Security.AccessControl;
using System.Security.Authentication;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Queues;
using static Slapper.AutoMapper;

namespace Cramos
{
    public class Timeline : co
    {

        public const bool DEBUG = false;

        public static Timeline instance;
        private TimelineBuffer buffer;
        private SimExchange exchange;
        private clock clock;
        private int recursion;
        private Dictionary<long, Asset> cache;
        private ManualResetEvent autoreset;
        private RingBuffer<string> logBuffer;

#if !RELEASE
        public static long counter;
#endif
        public Timeline()
        {
            instance = this;
            this.logBuffer = new RingBuffer<string>(100);
            this.buffer = new TimelineBuffer(this);
            this.clock = this.cramos.getClock();
            this.autoreset = new ManualResetEvent(false);
            this.cache = new Dictionary<long, Asset>();
        }

        public void log(string x)
        {
            var logEntry = "REC (" + this.recursion + ") BIDX " + this.buffer.index + " / " + this.buffer.buffer.remaining + " QLEN " + this.buffer.queue.Count + "\t" + x;

            this.logBuffer.Add(logEntry);

            if (DEBUG)
                Log.console(logEntry);
        }

        private void dumpLogs()
        {
            foreach (var item in this.logBuffer.Reverse())
            {
                Log.debug("TIMELINE", item);
            }
        }



        static long last;
        public void enqueue(iUpdate pUpdate)
        {
  
            this.buffer.enqueue(pUpdate.datetime, pUpdate);
        }

        public void setExchange(SimExchange pExchange)
        {
            this.exchange = pExchange;
        }
/*
        public void setLatency(long pLatency)
        {
            this.buffer.latency = pLatency;
        }*/

        public void startLineUp(List<Asset> pAssets, LineUp pLiner)
        {
            this.cache = pAssets.ToDictionary(x => x.id, x => x);
            this.buffer.setBuffer(pLiner);

            // if cooked candles are enabled
/*            if (pLiner.candles!=null)
                Bus.notifyLocal(new SimulationCandlesSynch(Cramos.Now(), pLiner.candles));*/

            this.fetch(null);

         /*   Counters.get().dump();
            crono.dump();*/
            if (Settings.DEBUG_METRICS)
                foreach (var asset in pAssets)
                    asset.instrumentMng.dumpMetrics();

        }

       static int exus = 0;
        private void fetch(DateTimeOffset? pLimit)
        {
            (DateTimeOffset timing, object payload)? tmp = null;

            while ((tmp = this.buffer.fetch(pLimit)).HasValue)
            {


#if !RELEASE
                counter++;
                //this.log("RECEIVED FETCHED " + (tmp.Value.payload.GetType().Name));
#endif
                if (tmp.Value.payload != null)
                {
                    if (tmp.Value.payload is EXU)
                    {

#if !RELEASE
                        //if (exus > 18200)
                     /*   if (DEBUG)
                            Log.console("Sending exu (" + (tmp.Value.payload as EXU).type + ")  (" + exus + ") at " + (tmp.Value.payload as EXU).datetime.ms());*/
                        exus++;

#endif
                        this.handleEXU(tmp.Value.timing, tmp.Value.payload as EXU);                        
                    }
                    else
                    {

                        if (tmp.Value.payload is iUpdate)
                        {
#if !RELEASE
                            if (Timeline.DEBUG)
                                if (SEMatchingEngine.co > 300)
                                    Log.console("DQ Update " + tmp.Value.payload);
#endif


                            /*   if (tmp.Value.payload is OrderUpdate && (tmp.Value.payload as OrderUpdate).rid == "1000496")
                              // {*/
#if !RELEASE
                            if (Timeline.DEBUG)
                                Log.console("Dequeue order update: " + ((tmp.Value.payload as OrderUpdate).rid) + "      " + (tmp.Value.payload as OrderUpdate).ToString());
#endif
                            /*   var h = true;
                           }*/

                            this.handleUpdate(tmp.Value.timing, tmp.Value.payload as iUpdate);
                        }
                        else
                            if (tmp.Value.payload is TaskCompletion)
                                this.handleTask(tmp.Value.timing, tmp.Value.payload as TaskCompletion);
                    }
                }            
            }

            //       Log.console("Handled (" + exus + ") exus");

          
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void handleEXU(DateTimeOffset pTiming, EXU pEXU)
        {

            try
            {   
                //this.log("UNLOCKED EXU " + pEXU.getType() + " " + pEXU.id + " " + pEXU.datetime.ms());
                var asset = this.cache[pEXU.asset];
#if RELEASE
            this.clock.setVirtualClockTo(pTiming, null, true);
#else
            this.clock.setVirtualClockTo(pTiming, "EXU [type:" + pEXU.type + "] [id:" + pEXU.id + "] [datetime:" + pEXU.serverDateTime.ms()+"] for [symbol:"+asset.getFQSymbol()+"]", true);
#endif


#if !RELEASE
                this.log("Handle EXU "+asset.getFQSymbol() + " " + pEXU.serverDateTime.ms() +" with latency "+pEXU.getDelayInMS()+" "+(pEXU.isTrade ? pEXU.price.ToString() : "")+ " [id:" + pEXU.id + "]");
#endif
                switch (pEXU.type)
                {
                    case EXU.TYPE.TRADE:
                        this.exchange.setPrice(asset.id, (decimal)pEXU.price, pEXU.serverDateTime);
                        this.exchange.evaluateOrders(asset, false);
                        break;

                    case EXU.TYPE.MOB:
                        break;

                    case EXU.TYPE.STATISTICS:
                        break;

                    case EXU.TYPE.STATUS:
                        break;
                }

                //using (crono.start("MovingActualEXUCallback"))
                Bus.instance.publishData(asset, pEXU);
               
            } catch (Exception e)
            {
          
                this.dumpLogs();
                throw e;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void handleUpdate(DateTimeOffset pTiming, iUpdate pUpdate)
        {
#if !RELEASE
            if (DEBUG)
                this.log("UNLOCKED UPDATE");
#endif
            this.clock.setVirtualClockTo(pTiming, "UPDATE "+pUpdate.GetType().Name, true);

            Bus.notifySynchronized(pUpdate as iUpdate);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void handleTask(DateTimeOffset pTiming, TaskCompletion pTask)
        {
#if !RELEASE
                this.log("UNLOCKED TASK WITH DIR "+pTask.direction);
#endif

            this.clock.setVirtualClockTo(pTiming, "TASK", true);

            pTask.SetResult();            
        }

        async public void waitAndWork(int pDirection, Asset pAsset, string pLabel, DateTimeOffset? pPointInTime = null)
        {
            var timing = (pPointInTime.HasValue == false ? Cramos.Now() : pPointInTime.Value);
            var dephased = this.buffer.dephase(timing);
#if !RELEASE
            if (DEBUG)
                Log.debug("TIMELINE", "Waiting ("+pLabel+") until ("+ dephased.ms()+") in direction ("+pDirection+") with latency ("+this.buffer.latency+") unphased time ("+timing.ms()+")");
#endif
            this.fetch(dephased);

         
#if RELEASE
            this.clock.setVirtualClockTo(timing, null, true);
#else
                this.clock.setVirtualClockTo(dephased, "WaitAndWork("+ pLabel + ") with direction ("+pDirection+") Advancing to (" + dephased.ms() + ")", true);
#endif
           
        }

        public static Timeline get()
        {
            if (instance == null)
                instance = new Timeline();

            return instance;
        }
    }
}
