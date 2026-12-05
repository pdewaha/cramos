using CryptoExchange.Net;
using MathNet.Numerics.Statistics.Mcmc;
using Microsoft.CodeAnalysis.FlowAnalysis;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Util;

namespace Cramos
{
    public class ReBuilder : DataHandler
    {

        public ReBuilder(Cramos pCramos, Asset pAsset, Action<double, long> pProgressCB = null) : base(pCramos, pAsset, pProgressCB)
        {
        }

        private DateTimeOffset? findStartingPoint(DateTimeOffset? pStart, bool pForceRefresh)
        {
            var datafile = this.storage.findFirstDataset(this.asset, EXU.TYPE.MOB.ToString().ToLower());

            if (datafile.HasValue == false)
                return null;

            if (pForceRefresh)
                return pStart > datafile ? pStart: datafile;

            return Utils.Max(pStart, datafile);
        }

        override async public Task<bool> request(DateTimeOffset? pStop, DateTimeOffset? pStart, bool pForceRefresh = false)
        {
            this.latest = Utils.roundToDay(this.findStartingPoint(pStart, pForceRefresh));

            if (this.latest.HasValue == false)
                return this.noteError(this.asset.fqsymbol, "Couldn't find suitable starting point for datasets");

            var start = this.latest.Value;

            Log.info("COMPILER", "Rebuilding for (" + this.asset.fqsymbol + ") Requested at (" + pStart.R() + ") but starting (" + start.R() + ")");

            this.asset.load(start.AddDays(-1));

            while (this.latest <= this.getStop(pStop))
            {
                var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, this.latest.Value, Feed.ALL);
                if (datafile == null)
                    return this.noteError(this.asset.fqsymbol, "Couldn't load data file ("+ this.latest.Value.R()+")");

                if (await this.build(this.latest.Value, datafile.exus) == false)
                    return this.noteError(this.asset.symbol, "Couldn't build ("+ this.latest.Value.R()+")");

                crono.dump();
                crono.reset();

                if (await this.materialize(this.latest.Value, null) == false)
                    return this.noteError(this.asset.symbol, "Couldn't materialize (" + this.latest.Value.R() + ")");

                this.setCompilationSuccessForSnapshot(this.latest.Value);

                Log.info("COMPILER", "Rebuilt for (" + this.asset.fqsymbol + ") on (" + this.latest.Value.R() + ") which is ("+(Cramos.RealNow()-this.latest.Value).TotalDays.R(0)+") days ago");

                this.latest = this.latest.Value.AddDays(1);

                this.logProgress(start, this.latest.Value, datafile.exus);             
            }

            Log.info("COMPILER", "Finished rebuild for (" + this.asset.fqsymbol + ")");

            return true;
        }
         
    }
}
