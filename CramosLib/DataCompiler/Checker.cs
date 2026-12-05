using CryptoExchange.Net;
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

    public class Checker : DataHandler
    {
        private DateTimeOffset? latest;    

        public Checker(Cramos pCramos, Asset pAsset, Action<double, long> pProgressCB = null) : base(pCramos, pAsset, pProgressCB)
        {
        }

        private DateTimeOffset? findStartingPoint(DateTimeOffset? pStart)
        {
            var snapshot = this.storage.findFirstDataset(this.asset, typeof(Snapshot).Name);

            if (snapshot.HasValue == false)
                return null;

            return Utils.Max(pStart, snapshot);
        }


        override async public Task<bool> request(DateTimeOffset? pStop, DateTimeOffset? pStart, bool pForceRefresh = false)
        {
            this.latest = this.findStartingPoint(pStart);

            if (this.latest.HasValue == false)
                return this.noteError(this.asset.fqsymbol, "Couldn't find suitable starting point for snapshots");

            var start = this.latest;

            Log.info("COMPILER", "Checker for (" + this.asset.fqsymbol + ") Requested at (" + pStart.R() + ") but starting (" + start.R() + ")");

            while (this.latest.HasValue == false || this.latest <= this.getStop(pStop))
            {
                var snapshot = Cramos.get().mod<Storage>().getSnapshotFor(asset, this.latest.Value);

                if (snapshot == null)
                    return this.noteError(this.asset.fqsymbol, "Couldn't find snapshot for date ("+this.latest.R()+")");


                var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, this.latest.Value, Feed.ALL);

                var result = this.checkError(this.asset, datafile, snapshot, this.latest.Value, start);

                if (result != null)
                    return this.noteError(this.asset.fqsymbol, result);

                this.latest = this.latest.Value.AddDays(1);

                this.logProgress(start.Value, this.latest.Value, null);
            }

            Log.info("COMPILER", "Finished fullcheck for (" + this.asset.fqsymbol + ")");

            return true;
        }
         
    }
}

