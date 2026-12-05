using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public class TimelineBuffer 
    {
#if !RELEASE
        public DateTimeOffset lastTime;
#endif
        public Timeline timeline;
        public LineUp buffer;
        public int index;
        public PriorityQueue<(DateTimeOffset timing, object payload), DateTimeOffset> queue;
        public long latency;
        private DateTimeOffset? maxOffset;

        public TimelineBuffer(Timeline pTimeline)
        {
            this.timeline = pTimeline;
            this.buffer = null;
            this.queue = new PriorityQueue<(DateTimeOffset timing, object payload), DateTimeOffset>();
        }

        public void setBuffer(LineUp pBuffer)
        {
            this.buffer = pBuffer;

            index = 0;
            this.latency = this.buffer.getLatencyEstimate();
            pBuffer.Clear();          
        }

      
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void enqueue(DateTimeOffset pTiming, object pPayload)
        {
            var target = this.dephase(pTiming);


            this.maxOffset = Utils.Max(this.maxOffset, target);


            this.queue.Enqueue((this.maxOffset.Value, pPayload), pTiming);

        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DateTimeOffset dephase(DateTimeOffset pTime) => pTime.AddTicks(this.latency*10);
 

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (DateTimeOffset timing, object payload)? fetch(DateTimeOffset? pLimit)
        {

        //    Log.console("FETCHING");

            var bufferEmpty = (this.buffer.remaining == 0 /*|| this.buffer.Count <= index*/);

            if (bufferEmpty==false && (this.queue.Count == 0 || this.queue.Peek().timing > this.buffer.peek().clientDateTime) && (pLimit.HasValue==false || this.buffer.peek().clientDateTime<pLimit.Value)) {

                var candidate = this.buffer.get();

#if !RELEASE
                lastTime = candidate.clientDateTime;
                if (this.lastTime.ToUnixTimeMilliseconds() == 1692057605639)
                {
                    var t = true;
                }

#endif
                // Log.console("DQ " + candidate.getArrivalTime().ms() + " OF  nature " + candidate.ToString());

                this.latency = candidate.delay; // (Math.Min(this.latency * 3, candidate.delay));///2;

                return (candidate.clientDateTime, candidate); ;
                /*
                (DateTimeOffset, EXU)? result = (candidate.getArrivalTime(), candidate);
                index++;
                return result;*/
            }

            if (this.queue.Count>0 && (bufferEmpty || this.queue.Peek().timing <= this.buffer.peek().clientDateTime) && (pLimit.HasValue == false || this.queue.Peek().timing < pLimit.Value))
            {
#if !RELEASE
                if (Timeline.DEBUG)
                this.timeline.log("!!!!!!!!!! Dequeing task");

                var tmp = this.queue.Dequeue();
                this.lastTime = tmp.timing;
                if (this.lastTime.ToUnixTimeMilliseconds() == 1692057605639)
                {
                    var t = true;
                }

                // Log.console("DQ "+ tmp.timing.ms() + " OF  nature task");

                return tmp;
#endif
                return this.queue.Dequeue();
            }

            return null;
        }
    }
}
