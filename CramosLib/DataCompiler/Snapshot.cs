using MathNet.Numerics;
using MemoryPack;

namespace Cramos
{

    [MemoryPackable]
    public partial class DataPlate
    {
        public long instrument;
        public decimal price;
        public EXU last;
        public RawOB orderbook;
    }

    
    public partial class Snapshot
    {
      
        public long sequence { get; set; }
        public long asset { get; set; }
        public DateTimeOffset datetime { get; set; }
        public DateTimeOffset created { get; set; }
        public InstrumentManager iMng { get; set; }


    
        public Snapshot()
        {
           // this.instruments = new();
        }

        public Snapshot(Asset pAsset, DateTimeOffset pDay)
        { 
            this.asset = pAsset.id;
            this.created = Cramos.RealNow();
            this.datetime = pDay;
        }   

        /*
        public bool isEmpty()
        {
            return  (this.candles == null || this.candles.Count == 0) || this.metrics==null || this.orderbook==null || last==null;
              
        }
        */
        
        public bool isValid()
        {
            return true;

        }

        public bool validate()
        {

            if (Cramos.isVisualStudio())
                this.iMng.stitched.daily.dumpMetrics();

            return true;
        }
    }   
}
