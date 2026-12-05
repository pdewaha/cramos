using Dapper;
using Newtonsoft.Json;
using Npgsql;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class DiskSpoolDriver
    {

        public bool? hadData;
        public Thread executor;
        private LineUp lineUp;

        public DiskSpoolDriver(Spooler pSpooler) 
        {

        }

        public static DiskSpoolDriver launch(Spooler pSpooler,  DateTimeOffset pDay, Feed pFM)
        {
     //       Log.console("Launching diskspooler at start (" + pDay + ")");

            var spooler = new DiskSpoolDriver(pSpooler);

            spooler.executor = new Thread(() =>
            {
                using (crono.start("IOFetching"))
                    spooler.execute(pFM, pDay);
            });

            spooler.executor.Start();

            return spooler;
        }

        public LineUp getLineUp() => this.lineUp;

        public bool execute(Feed pFM, DateTimeOffset pStart)
        {
 
            var start = Utils.roundToDay(pStart);
    
            using (crono.start("DiskSpoolDriver"))
            {

                try
                {
                    this.lineUp = new LineUp();

                    var chosenAssets = Cramos.get().getAssets().getSelected(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED | Asset.FLAGS.SANE);

                    Log.debug("DISKSPOOLER", "Loading (" + chosenAssets.ToSymbols(true).limit(50) + ") for date (" + pStart.R() + ")");
 
                    foreach (var asset in chosenAssets)
                    {
                        if (asset == null)
                            continue;

                        var types = pFM.getTypesForAsset(asset);

                        var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, Utils.roundToDay(start), types);

                        var snapshot = Settings.SIMULATOR_ALLOWED_PRECOOKED_CANDLES==false ? null : Cramos.get().mod<Storage>().getSnapshotFor(asset, Utils.roundToDay(start));

                        if (datafile?.exus != null && datafile.exus.Count() > 0/* && (Settings.SIMULATOR_ALLOWED_PRECOOKED_CANDLES==false || (snapshot != null && snapshot.candles!=null))*/)
                            this.lineUp.addAsset(asset, pFM.filter(asset, datafile.exus));

                    }

                    this.lineUp.prepare();
                }
                catch (Exception e)
                {
                    Log.error("SPOOLER", "Error during fetch of materialized disc datapoints (" + e.Message + ")", e);
                }
            }

            hadData = this.lineUp.remaining > 0; 

            return true;
        }      
    }
}
