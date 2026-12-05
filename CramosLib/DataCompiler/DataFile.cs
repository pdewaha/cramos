using MemoryPack;

namespace Cramos
{
    [MemoryPackable]
    public partial class DataFile
    {
        public long sequence { get; set; }
        public DateTimeOffset datetime { get; set; }
        public long asset { get; set; }
        public DateTimeOffset created { get; set; }

        // For spooling
        public List<EXU> exus { get; set; }

        // meta info
        public DateTimeOffset? minimum { get; set; }
        public DateTimeOffset? maximum { get; set; }

        [MemoryPackConstructor]
        public DataFile()
        {
        }

        public DataFile(Asset pAsset, DateTimeOffset pDay)
        {
            this.asset = pAsset.id;
            this.created = Cramos.RealNow();
            this.datetime = pDay;
        }


        public bool isEmpty()
        {
            return (this.exus == null || this.exus.Count == 0);
              
        }

        public string check()
        {
            EXU tmp = null;

            if ((tmp = this.exus.Where(x => x.id == 0).FirstOrDefault()) != null)
                return "Found id=0 exus at (" + tmp.type + ")";

            if ((tmp = this.exus.Where(x => x.asset == 0).FirstOrDefault()) != null)
                return "Found null asset in exus (" + tmp.type + ")";

            if (this.sequence == 0)
                return "Invalid base sequence on datafile";

            if ((tmp = this.exus.Where(x => x.type == 0).FirstOrDefault()) != null)
                return "Found untyped exus at (" + tmp.clientTS.nanos() + ")";

            var order = DataFileTools.validateOrder(this.exus);

            if (order.tsOrder == false)
                return "EXUS not well ordered on timestamp";

            if (order.idOrder == false)
                return "EXUS not well ordered on id";

            var error = DataFileTools.validateTypes(this.exus);
            if (error != null)
                return error;

            return null;
        }
    }   
}
