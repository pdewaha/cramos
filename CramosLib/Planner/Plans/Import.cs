using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terminal.Gui;

namespace Cramos
{
    public class Import : Plan
    {
        public static string TAG = typeof(Import).Name;

        private Asset asset;
        private DateTimeOffset? start, stop, current;

        public Import() : base()
        {
        }

        /*
        private void setImportProgress(double pBase, DateTimeOffset pDate, long pDPS)
        {
            var total = (double) ((pDate-this.start.Value).TotalDays / (this.stop.Value - this.start.Value).TotalDays);
            this.setRunProgress(pBase+(total/3d), pDPS);
            //Log.console("Base: " + pBase + " " + (total / 3d));
        }*/


        public override Run spawnRun()
        {
            var run = base.spawnRun();
            if (run == null)
                throw new Fail("Base Spawn fail");

            var asset = this.popAsset(false);
            if (asset == null)
                throw new Fail("No assets found");

            return Run.spawn(this, new string[] { asset.fqsymbol }, new Params()
            {
                label = "Imp(" + asset.fqsymbol + ")",
                start = this.data.context.start,
                stop = this.data.context.stop,
                refresh = this.data.context.refresh,
                rebuild = this.data.context.rebuild,
            });
        }


        async public Task<bool> execute(Asset pAsset, DateTimeOffset pStart, DateTimeOffset pStop, bool pRebuild, bool pReCheck, bool pSynchronize)
        {

            this.setLogProgress(false);

            this.asset = pAsset;
        

            var thread = new Thread(async () =>
            {
                var ra = this.asset.rawAsset;
                try
                {
                     
                    if (pSynchronize)
                        await this.cramos.mod<Sources>().synchronizeAssets(this.cramos.getAssets().getUsingPolicy(pAsset.symbol));

                    ra.datastart = Repo.findOldest(RawAsset.from(this.asset));
                    ra.datastop = Repo.findMostRecent(RawAsset.from(this.asset));

                    if (ra.datastop.HasValue)
                        stop = Utils.Min(this.asset.rawAsset.datastop.Value, pStop);

                    Log.info("IMPORTER", "IMPORTER starting on assets (" + pAsset.fqsymbol + ")");

                    Log.info("IMPORTER", "Raw Data start: " + ra.datastart.R() + " with Raw Data stop: " + ra.datastop.R());

                    DataHandler handler = null;

                    if (pReCheck)
                        handler = new Checker(this.cramos, pAsset, setRunProgress);
                    else
                    if (pRebuild)
                        handler = new ReBuilder(this.cramos, pAsset, setRunProgress);
                    else
                        handler = new Compiler(this.cramos, pAsset, setRunProgress);

                    if (handler == null)
                        Log.error("IMPORT", "No handler defined");
                    else
                    {
                        ra.errors = null;
                        ra.state = RawAsset.STATE.OK;

                        if (await handler.request(Utils.roundToDay(stop), Utils.roundToDay(pStart)) == false)
                        {
                            Log.file("importer", "!!!!!!!!!!!!!!!!!! FAIL for (" + handler.GetType().Name + ") on (" + pAsset.fqsymbol + "), failed with run id (" + Cramos.get().getRunID() + ")", Microsoft.Extensions.Logging.LogLevel.Error);
                            foreach (var item in handler.getErrors())
                                this.run.result.addError(item.Key, item.Value);

                            if (handler.getErrors().Count > 0)
                            {
                                ra.errors = "RID " + Cramos.get().getRunID() + ": " + string.Join('\n', handler.getErrors().Select(x => x.Value));
                                ra.state = RawAsset.STATE.ERROR;
                            }

                        }
                    }

                }
                catch (Exception e)
                {
                    Log.error("IMPORTER", "Failed with (" + e.Message + ") on IMPORTER", e);
                    this.registerError("EXCEPTION @ " + this.run.id + " " + pAsset.fqsymbol, e.Message);
                }
                finally
                {
                    this.cramos.db.upsert<RawAsset>(ra);
                    Bus.notify(new MaterializedHistoryEnded(Cramos.RealNow())/*, true, false*/);
                }

            });

            thread.Start();
            await thread; // Wait asynchronously until the thread is completed
            thread.Join();

            return true;
        }

        async public override Task<bool> executeRun(Run pRun)
        {

            if (await base.executeRun(pRun) == false)
                throw new Fail("Base run failed");

            this.assets = await getAssetsFrom(pRun);

            var asset = this.assets.getSelected(Asset.FLAGS.WHITELISTED).FirstOrDefault();
            if (asset == null)
                throw new Fail("Couldn't find asset");

            // var minimum = Utils.Max(asset.minimum, Settings.MINIMUM_DATASET_DEPTH);

            /*  var min = Utils.Min(asset.getLastSync () ?? minimum, asset.getLastSync() ?? minimum , asset.getLastSync() ?? minimum);

              if (this.cramos.config.sanEnabled)
                  min = Utils.Min(min, asset.getLastSync());
            */
            start = pRun.context.start;
            stop = pRun.context.stop ?? Utils.roundToDay(Cramos.RealNow());

            if (start.HasValue == false)
                start = Settings.MINIMUM_DATASET_DEPTH;

            if ((stop.Value - start.Value).TotalDays == 0 || stop > Cramos.RealNow())
                throw new Fail("Invalid timeframe");

            Log.info("IMPORTER", "Running for (" + asset.fqsymbol + ") starting (" + start + ") stopping (" + stop + ")");

            if (await this.execute(asset, start.Value, stop.Value, pRun.context.rebuild, pRun.context.recheck, pRun.context.synchronize) == false)
                throw new Fail("Import logic failed");


            return true;
        }

        public override bool runDatasetFinished(Run pRun)
        {
            try
            {
                base.runDatasetFinished(pRun);

                var defects = pRun.result.errors == null ? 0 : pRun.result.errors.Count();

                this.assets.setFlags(Asset.FLAGS.SANE, default == 0, Cramos.get().environment.Value);

                var message = "Finished importing asset (" + pRun.context.workitems.First() + ") with (" + defects + ") defects";

                this.registerResult(message);

                Log.info("IMPORT", message);
            }
            catch (Exception e)
            {
                Log.error("IMPROT", "Error during datasetFinished (" + e.Message + ")");
            }
            finally
            {


                this.cramos.exit(Exit.CODES.OK, "Dataset finished");
            }

            return true;
        }


        public override bool runFinished(Run pRun)
        {
            if (base.runFinished(pRun) == false)
                return false;

            return true;
        }


        public override bool planFinished(STATE pState, string pError = null)
        {
            // when count full
            if (base.planFinished(pState, pError) == false)
                return false;

            return true;
        }
        /*
        async private Task<int> check(Asset pAsset, DateTimeOffset pStart, DateTimeOffset pStop, bool pReCheck, bool pAutoRepair, bool pUseSocial, Action<DateTimeOffset, long> pProgressCB = null)
        {

            Log.info("IMPORTER", "Checking static asset data for (" + current.symbol + ")");

            if (pUseSocial && current.slug == null)
            {
                this.registerError(current.symbol, "Check failed for (" + current.symbol + "), as no social data is provided");
                return 1;
            }

            var checks = await compiler.check(pAsset, pStart, pStop, pReCheck, pAutoRepair, pProgressCB);

            var errors = compiler.getErrors();

            this.registerError(errors);

            if (errors.Count() > 0)
            {
                Log.info("CHECK", "For assets (" + current.symbol + ") had (" + errors.Count() + ") incomplete datasets, (" + this.run.result.errors.Count() + ") errors");

                foreach (var source in errors)
                    Log.info("CHECK", source.Key + " => " + source.Value);
            }

            return checks;
        }
        
        /*
        async private Task<bool> checkDynamicData(Asset pAsset, bool pUseSocial)
        {
            Log.info("IMPORTER", "Checking dynamic asset data for (" + current.symbol + ")");

            if (pAsset.maximum.HasValue == false || pAsset.minimum.HasValue == false)
                return this.registerError(pAsset.symbol, "Check failed for (" + pAsset.fqsymbol + "), no candle data");

            return true;
        }*/

        public override bool receiveUpdate(iUpdate pUpdate)
        {
            if (base.receiveUpdate(pUpdate) == false)
                return false;


            if (pUpdate is MaterializedHistoryEnded && this.run != null)
            {
                this.runDatasetFinished(this.run);
            }

            return true;
        }

        public override bool created()
        {
            if (base.created() == false)
                return false;

            return true;
        }

        public static Plan spawn(Params pParams, string pLabel = null)
        {
            return Plan.spawn<Import>(pParams.cloneAndMerge(new Params() { logging = true }), pLabel ?? "Importer");
        }

    }

}
