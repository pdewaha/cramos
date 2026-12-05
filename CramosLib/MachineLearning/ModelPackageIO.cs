using MathNet.Numerics;
using Microsoft.ML;
using Newtonsoft.Json;
using SharpLearning.Common.Interfaces;
using SharpLearning.Containers;
using SharpLearning.Containers.Matrices;
using SharpLearning.DecisionTrees.Models;
using SharpLearning.DecisionTrees.Nodes;
using SharpLearning.InputOutput.Serialization;
using SharpLearning.RandomForest.Models;
using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Keras.Engine;

namespace Cramos 
{
    public static class ModelPackageIO
    {
        public const bool COMPRESS = true;

       
 
        static string location(long pID) => Cramos.get().mod<Storage>().getLocationFor("models", pID.ToString() + ".model");

        public static IPrediction load(long pID, string pModel)
        {

            using (var gzipStream = new GZipStream(System.IO.File.OpenRead(location(pID)), CompressionMode.Decompress, false))
            using (var textReader = new StreamReader(gzipStream))
            using (var r = new JsonTextReader(textReader))
            {
                JsonSerializer ser = new JsonSerializer();

                var data = ser.Deserialize<ModelWrapper.SaveStruct>(r);

                return ModelWrapper.from(data);               
            }

            return null;
        }

        public static void clean()
        {

            var files = Cramos.get().mod<Storage>().getFilesInFolder("models").OrderByDescending(x=>x);

            if (files.Count() <= Settings.KEEP_X_MODEL_FILES)
                return;

            Log.info("ModelPackage", "Cleaning out old model files (" + (files.Count() - Settings.KEEP_X_MODEL_FILES) + ")");

            foreach (var file in files.Skip(Settings.KEEP_X_MODEL_FILES))
            {
                Log.debug("ModelPackage", "Deleting model file (" + file + ")");
                Cramos.get().mod<Storage>().delete("models", file);
            }

        }


        public static bool delete(long pID) => Cramos.get().mod<Storage>().delete("models", pID.ToString());

        public static bool save(long pID, Object pPredictor) => write(location(pID), ModelWrapper.save(pID, pPredictor));
        

        static bool write(string pPath, ModelWrapper.SaveStruct pO) 
        {

            
            var serializer = new JsonSerializer();

            using (FileStream outFile = System.IO.File.Create(pPath))
            {
                using (Stream compress = COMPRESS ? new GZipStream(outFile, CompressionMode.Compress) : outFile)
                using (var sr = new StreamWriter(compress))
                using (var jsonTextReader = new JsonTextWriter(sr))
                {
                    serializer.Serialize(jsonTextReader, pO);
                }
            }
       

            return true;
        } 
    }
}
