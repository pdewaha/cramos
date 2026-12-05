using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using static Cramos.Sim;


namespace Cramos
{
    public class Sim : MasterPlan<SimPad>
    {
        public class SimPad : MasterPlan<SimPad>.Pad
        {
            public long masterid;
            public SynthesisReport report;
            public double fitness;

        }

        protected override Plan createPlan(SimPad pPad) => Simulator.spawn(pPad.parms);
        protected List<Params> space;
        protected List<SimPad> finished;

        public string[] getDimensions(Params pParms)
        {
            var result = new List<string>();

            var strategy = Utils.getInstance<UniqueAssetStrategy>(pParms.strategy);

            if (strategy != null)
                result.AddRange(strategy.getDimensions());

            return result.ToArray();
        }

        public override Run spawnRun()
        {
            var run = base.spawnRun();
            if (run == null)
                throw new Fail("Base Spawn fail");


            if (this.isContextValid() == false)
                throw new Fail("No valid strategy found");
           
            var assets = this.popAssets();
            if (assets == null || assets.Count == 0)
                throw new Fail("No assets found");

            return Run.spawn(this, assets.ToSymbols(), new Params()
            {
            });
        }

        private bool isContextValid() => (this.data?.context?.strategy != null && Utils.classExists<UniqueAssetStrategy>(this.data.context.strategy));

        protected override long spaceSize => this.space.Count();

        async public override Task<bool> executeRun(Run pRun)
        {
            if (await base.executeRun(pRun) == false)
                throw new Fail("Base run failed");

            if (this.isContextValid() == false)
                throw new Exception("Invalid strategy");

            this.assets = await getAssetsFrom(pRun);
            this.exitOnFinished = true;

            var unfolder = new Unfolder(pRun.context, this.getDimensions(pRun.context));

            throw new Exception("NEED TO IMPLEMENT BAYES OPTIMIZED SESRCH");
          //  this.space = unfolder.unfold();

            foreach (var experiment in this.space)
                this.start(experiment);            

            await this.waitUntilDone();

            await this.logConclusions();

            return true;
        }


        async private Task logConclusions()
        {

            var pads = this.getAllPads();
            var killed = pads.Where(x=>x.killed).ToList();
            var validJobs = pads.Where(x => x.killed == false && x.report != null).ToList();

            Log.info("SIM", "Sim finished with (" + pads.Count() + ") valid experiments with ("+killed.Count()+") killed");
         
            if (validJobs.Count() == 0)
            {
                Log.trace("CONCLUSION", "No conclusion as no job succeeded");
                return;
            }

            ExperimentHelper.logListing(validJobs.Select(x => x.id).ToArray());

            //Log.info("PIPELINE", "Mapping of experiments to runners: " + pWorkSet.Select(x => x.id + "=>" + (x.runid.ToString() ?? "<NULL>")).limit(pWorkSet.Count()));
        }

        protected override void finalize(SimPad pPad)
        {
            pPad.masterid = this.run.id;
            pPad.report = SynthesisReport.load(pPad.runid.Value);

            if (pPad.report == null)
            {
                Log.error("SIM", "Got experiment ("+pPad.runid+") with no report");
                return;
            }

            this.cramos.db.upsert<Experiment>(Experiment.from(pPad));
        }
         
        protected override COMMAND analyze(SimPad pPad)
        {
            // Not yet attribute runid
            if (pPad.runid.HasValue == false)
                return COMMAND.CONTINUE;
           
            pPad.report = SynthesisReport.load(pPad.runid.Value);

            if (pPad.report==null)
                return COMMAND.CONTINUE;

            Log.info("SIM", "Synthesis report on runner (" + pPad.runid.Value + ") with netpnl (" + pPad.report.netpnl+") at coverage ("+pPad.report.coverage.Percent()+") and variables ("+pPad.parms.describeVars()+")");

            // TODO IMPROVE TO LAMPLIGHT

            pPad.fitness = (double) pPad.report.netpnl;

            return MasterPlan<SimPad>.COMMAND.CONTINUE;

            //var result = this.lamp.evaluate(pPad.job, pPad.progress);
            /*
            Log.file("lamplight", "Runner ("+pPad.runid+") is at progress ("+pPad.progress.Percent()+") with verdict ("+result.opinion+") with fitness ("+result.fitness+")");
            
            if (pPad.progress < 1 && result.opinion == LampLight.OPINION.BREAK && pPad.runid.HasValue)
            {
                
                if (pPad.parms.optimize == false || pPad.progress <= pPad.parms.minprogress)
                {
                    Log.file("lamplight", "Not (yet?) allowed to break current sim experiment (" + pPad.id + ") with runner (" + pPad.runid + ") with low fitness (" + result.fitness + ")");
                    return MasterPlan<SimPad>.COMMAND.CONTINUE;
                }

            //    Log.file("lamplight", "Breaking current sim experiment ("+pPad.job.id+") with runner ("+pPad.runid+") with low fitness ("+result.fitness+")");

            }*/


            return COMMAND.CONTINUE;
        }


        public static Plan spawn(Params pParams = null)
        {
            return Plan.spawn<Sim>(pParams.cloneAndMerge(new Params()
            {

            }));
        }
    }
}
