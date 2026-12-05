using CsvHelper.Configuration.Attributes;
using Dapper.Contrib.Extensions;
using ICSharpCode.SharpZipLib.Checksum;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.ML;
using Microsoft.ML.Tokenizers;
using Newtonsoft.Json;
using SharpLearning.Common.Interfaces;
using SharpLearning.InputOutput.Serialization;
using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Tensorboard;

namespace Cramos
{
    [Table("modelpackage")]
    public class ModelPackage
    {     
        [ExplicitKey]
        public long id { get; set; }
        public DateTimeOffset updated { get; set; }
        public string[]? assets { get; set; }
        public string predictormodel { get; set; }
        public string model { get; set; }
        public long version { get; set; }
        public double accuracy { get; set; }
        public string signature { get; set; }

//        [Ignore]

      //  public Trainer trainer;

    //    [Ignore]

  //      public MLModel mlmodel;


        public ModelPackage() : base()
        {          
        }

        public bool save() => Cramos.get().db.upsert<ModelPackage>(this);

       // public T loadModel<T>() where T : class, IPredictorModel<double> => ModelPackageIO.load<T>(this);

        public static ModelPackage findFor(MLModel pModel)
        { 
            var id = 0;
            var sig = pModel.getVarSignature(false, Fabric.STAGE.FEATUREBUILDER, Fabric.STAGE.LABELING, Fabric.STAGE.ML);
            var assets = getAssets(pModel);
            //var pinned = pModel is PinnedMLModel;

            var q = @"  
                        SELECT id
                        FROM modelpackage
                        WHERE       model = @model AND version=@version AND signature=@sig 
                                AND (assets is null OR assets @> ARRAY['"+String.Join("','", assets)+ @"']::varchar(64)[])
                       ORDER BY ID desc
                       LIMIT 1";

            var result = Cramos.get().db.Scalar<long?>(q, new { model = pModel.GetType().Name, version = pModel.VERSION, sig = sig });

            return result.HasValue ? load(result.Value) : null;            
        }

        protected static string[] getAssets(MLModel pModel) => Cramos.get().getAssets().getUsingPolicy(pModel.policy.getPattern()).getSelected().Select(x => x.getFQSymbol()).ToArray();
        public static ModelPackage load(long pID)  => Cramos.get().db.get<ModelPackage>(pID);       

        public static ModelPackage build(Fabric.Pad pPad, Trainer pTrainer)
        {
            Asset asset = null;
            var mlmodel = pPad.model as MLModel;

            var assets = mlmodel.policy.getPattern().Contains("*") ? null : getAssets(mlmodel);

            return new ModelPackage()
            {
                id = pPad.id, //Crc.Crc32(ModelPackage.key(pJob.parms.model, asset, model.parametrized(pJob.parms))),
                /*
                trainer = pTrainer,
                mlmodel = mlmodel,*/
                model = mlmodel.GetType().Name,
                predictormodel = pTrainer.GetType().Name,
                assets = assets,
                version = mlmodel.VERSION,
                accuracy = pPad.probe.caccuracy,
                updated = Cramos.RealNow(),
                signature = mlmodel.getVarSignature(false, Fabric.STAGE.FEATUREBUILDER, Fabric.STAGE.LABELING, Fabric.STAGE.ML),
            };
        }

        public void fillMatrix(Matrix m)
        {

            m.add("ID", this.id);
            m.add("UPDATED", this.updated.R());
            m.add("TYPE", this.predictormodel, 24);
            m.add("VER", this.version);
            //m.add("#PARMS", this.parametrized.Length);
        }
    }
}
