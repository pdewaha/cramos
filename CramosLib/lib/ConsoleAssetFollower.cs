using Cramos.Commands;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class ConsoleAssetFollower : co
    {
        private DateTimeOffset lastFollowUpdate;
        private long idCounter;

        public ConsoleAssetFollower() : base()
        {
        }

        async public Task start(Assets pAssets)
        {
            if (await this.cramos.mod<AssetLoader>().loadAssets(pAssets, true, this.callback) == null)
                throw new Fail("Failed to load assets");

            this.idCounter = Utils.getLongUniqueID();
        }

        public void stop()
        {
            this.cramos.mod<Relay>().stopStream();
        }

        private void callback(EXU pUpdate)
        {/*
            pUpdate.id = (ulong) idCounter++;

            var asset = Cramos.get().getAsset(pUpdate.asset);
            asset.receiveData(pUpdate);

            var candles = asset.instrumentMng.active.candles[(int)Candles.RES.I_15s];

            if (asset == null || candles.Count() < 2)
                return;

            var newCandle = candles.Last(0);
            var prevCandle = candles.Last(1);

            if (lastFollowUpdate == newCandle.datetime)
                return;

            if (prevCandle != null && newCandle != null)
                prevCandle.dump();

            //Log.console("(" + asset.fqsymbol + ") " + prevCandle.start.ToLocalTime().ToString("dd/MM HH:mm:ss") + "\t O " + prevCandle.Open.print() + "\t H " + prevCandle.High.print() + "\t L " + prevCandle.Low.print() + "\t C " + prevCandle.Close.print() + "\t VOL " + prevCandle.Volume.print());

            lastFollowUpdate = newCandle.datetime;
            */
        }
    }
}
