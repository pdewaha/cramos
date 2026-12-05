using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static TorchSharp.torch;

namespace Cramos
{
    public class Syncher
    {
        private DB targetDB;
        private DB db => this.cramos.db;
        private Cramos cramos;
        private Cramos.ENV target;
        private string host;

        private Config targetConfig;

        public Syncher(Cramos pCramos, Cramos.ENV pTarget)
        {
            this.cramos = pCramos;
            this.target = pTarget;
            this.targetConfig = pCramos.config.getByEnvironnement(pTarget);
            this.host = this.targetConfig.syncHost;
        }

        public bool synch(bool pSyncAssets=true, bool pSyncStrategies=true, bool pSyncFiles=true, bool pSyncModels=true)
        {

            Log.info("SYNCHER", "Starting syncher");

            var start = Cramos.RealNow();

            if (pSyncFiles)
            {
                if (this.syncCramosBinary() == false)
                    return false;

                if (this.syncFiles() == false)
                    return false;
            }

            if (pSyncModels && this.syncModelFiles() == false)
                return false; 

            if (pSyncModels && this.syncModelPackages() == false)
                return false;

           if (pSyncAssets && this.syncAssets() == false)
                return false;

            if (pSyncStrategies && this.syncStrategies() == false)
                return false;

            var stop = Cramos.RealNow();

            Log.file("synching", "Synching done, started (" + start.R() + ") and finished ("+stop.R()+")");

            return true;
        }


        public bool syncModelPackages(List<long> pWhich = null)
        {
            if (this.init() == false)
                return false;

            foreach (var mp in this.db.Query<ModelPackage>("SELECT * FROM modelpackage WHERE version=@version", new { version = Settings.VERSION })) 
            { 
                if (pWhich != null && pWhich.Contains(mp.id) == false)
                    continue;

                this.targetDB.upsert<ModelPackage>(mp);
            }

            return true;
        }


        public bool syncStrategies(List<long> pWhich = null)
        {
            if (this.init() == false)
                return false;

            

            foreach (var strat in this.db.Query<Strategy>("SELECT * FROM strategy"))
            {
                var source = this.cramos.environment + strat.id.ToString();

                if (pWhich != null && pWhich.Contains(strat.id) == false)
                    continue;

                var count = this.targetDB.getFirst<int?>("SELECT count(*) FROM strategy WHERE source=@source", new { source = source });
                if (count == 0)
                {

                    strat.id = this.targetDB.getID();
                    strat.source = source;
                    this.targetDB.upsert<Strategy>(strat);
                    continue;
                }

                //SELECT nextval('cramosid')
                var hits = this.targetDB.execute(@"
                                                    UPDATE strategy 
                                                        SET label=@label, 
                                                            strategy=@strategy,
                                                            models=@models, 
                                                            parameters=@parameters
                                                        WHERE source=@source", new { label=strat.label, strategy=strat.strategy, models=strat.models, parameters=strat.parameters, source=source});
            }

            return true;
        }

        public bool syncCramosBinary()
        {
            if (this.init() == false)
                return false;

            Log.info("SYNCHER", "Synching cramos executable");

            var command = @"rsync";
            var sshOpt = this.targetConfig.sshStrictHostKeyChecking;
            var localBin = Path.Combine(this.targetConfig.syncLocalPath, "bin", "release");
            var remoteBin = this.targetConfig.syncUser + "@" + this.host + ":" + this.targetConfig.syncRemotePath.TrimEnd('/') + "/bin/";
            var args = $@"-rvap -e ""ssh -o StrictHostKeyChecking={sshOpt}"" {localBin} {remoteBin}";

            //Log.info("SYNCHING", "Rsyncing binaries: " + command);

            if (Cramos.isVisualStudio() == false && Utils.runCommand(command, args).success == false)
            {
                Log.error("SYNCHER", "Command failed: " + command);
            }
      
            Log.info("SYNCHER", "Cramos sync finished");

            return true;
        }

        private bool syncFiles()
        {
            if (this.init() == false)
                return false;

            Log.info("SYNCHER", "Synching datafiles");

            var command = @"rsync";
          
            var pattern = Cramos.RealNow().Yesterday().ToString("yyyyMMdd") + ".Snapshot.packz.1";
            var pattern2 = Cramos.RealNow().AddDays(-2).ToString("yyyyMMdd") + ".Snapshot.packz.1";
            var sshOpt = this.targetConfig.sshStrictHostKeyChecking;
            var localStorage = Path.Combine(this.targetConfig.syncLocalPath, "storage");
            var remoteRoot = this.targetConfig.syncUser + "@" + this.host + ":" + this.targetConfig.syncRemotePath.TrimEnd('/');

            var args = $@"-rvap -e ""ssh -o StrictHostKeyChecking={sshOpt}"" --include=""*/"" --include=""{pattern2}"" --include=""{pattern}"" --exclude=""*"" {localStorage} {remoteRoot}";

            if (Cramos.isVisualStudio() == false && Utils.runCommand(command, args).success == false)
            {
                Log.error("SYNCHER", "Command failed: " + command);
            }

            Log.info("SYNCHER", "File sync finished");

            return true;
        }

        public static bool syncRepository(Cramos.ENV pENV , bool pDryRun=false)
        {

            Log.info("SYNCHER", "Synching datafiles");

            var command = @"rsync";

            var pattern = "*.csv.gz";
            var envConfig = Cramos.get().config.getByEnvironnement(pENV);
            var sshOpt = envConfig.sshStrictHostKeyChecking;
            var source = envConfig.syncUser + "@" + envConfig.syncHost + ":" + envConfig.syncRemotePath.TrimEnd('/') + "/storage";
            var destination = Cramos.get().config.syncLocalPath.TrimEnd('/') + "/";

            var args = $@"--remove-source-files -rvap -e ""ssh -o StrictHostKeyChecking={sshOpt}"" --include=""{pattern}"" --include=""*/"" --exclude=""*"" {source} {destination}";

            if (pDryRun)
                args = "--dryrun " + args;

            Log.console("Executing sync Repo with "+command+" "+args);

            if (Cramos.isVisualStudio()==false)
            {               
                var result = Utils.runCommand(command, args);
                var mail = Cramos.get().config.TargetMail;

                if (result.success == false)
                {                                       
                    Log.error("SYNCHER", "Command failed: " + command);

                    if (!string.IsNullOrWhiteSpace(mail))
                        Utils.sendMail(mail, "Failed, syncing from PROD repo", command);
                }
                else
                { 
                    Log.info("LEECHER", result.output);

                    if (!string.IsNullOrWhiteSpace(mail))
                        Utils.sendMail(mail, "Sync from PROD repo success", result.output);
                }
            } else
                Log.info("SYNCHER", "File sync finished");
    
            return true;
        }

        private bool syncModelFiles()
        {
            if (this.init() == false)
                return false;

            Log.info("SYNCHER", "Synching model files");

            var command = @"rsync";
            var sshOpt = this.targetConfig.sshStrictHostKeyChecking;
            var localModels = Path.Combine(this.targetConfig.syncLocalPath, "models");
            var remoteRoot = this.targetConfig.syncUser + "@" + this.host + ":" + this.targetConfig.syncRemotePath.TrimEnd('/');

            var args = $@"-rvap -e ""ssh -o StrictHostKeyChecking={sshOpt}"" {localModels} {remoteRoot}";

            if (Cramos.isVisualStudio() == false && Utils.runCommand(command, args).success == false)
            {
                Log.error("SYNCHER", "Command failed: " + command);
            }

            Log.info("SYNCHER", "Model file sync finished");

            return true;
        }

        private bool syncAssets()
        {

            if (this.init() == false)
                return false;

            foreach (var asset in this.cramos.db.loadAssets().OrderBy(x=>x.getFQSymbol(false)))
            {
                var count = this.targetDB.getFirst<int?>("SELECT count(*) FROM asset WHERE id=@id", new { id = asset.id });
                if (count == 0)
                {
                    this.targetDB.upsert<Asset>(asset);
                    continue;
                }

                /*if (asset.blacklisted || asset.defect)
                {*/
                    Log.info("SYNCHER", "Synching asset (" + asset.fqsymbol + "), blacklisted ("+((Asset.FLAGS)asset.flags).ToString()+")");

                    this.targetDB.execute(@"
                                            UPDATE asset 
                                            SET     
                                                    flags = @flags,
                                                    minimum=@min,
                                                    maximum=@max,
                                                    slug = @slug,
                                                    updated = now(),
                                                    type = @type
                                            WHERE id=@id", new { id = asset.id, min = asset.minimum, max = asset.maximum, slug = asset.slug, flags=asset.flags, type=asset.type});
                //}
            }

            return true;
        }


        public bool init()
        {
            if (this.targetDB != null)
                return true;

            this.targetDB = this.target.Equals(Cramos.ENV.LAB) ? this.cramos.lab : this.cramos.prod;

            Log.info("SYNCHER", "Initing sync to db (" + this.targetDB.connection.Host + ":" + this.targetDB.connection.Port + ") for db (" + this.targetDB.connection.Database + ")");

            try
            {
                var count = this.targetDB.getFirst<int?>("SELECT count(*) FROM asset");

                if (count.HasValue == false)
                {
                    Log.error("SYNCHER", "Couldn't connect or evaluate assets on (" + this.targetDB.connection.Database + ")");
                    this.targetDB = null;
                    return false;
                }

                Log.info("SYNCHER", "Remote database has (" + count + ") assets");

            }
            catch (Exception e)
            {
                this.targetDB = null;
                Log.error("SYNCHER", "Connection exception to target (" + this.targetDB.connection.Database + ")");
                return false;

            }
            return true;
        }

    }
}
