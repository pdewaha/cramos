using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Unfolder
    {
        private int iterations;
        private Params reference;

        private Stack<Params> stack;

        protected string[] dimensions;

        public Unfolder(Params pParms, string[] pDimensions)
        {
            this.reference = pParms;
            this.dimensions = pDimensions;
            this.stack = new Stack<Params>();
        }
        
        public int Count()
        {
            return this.stack.Count;
        }

  /*
         
        public Dictionary<string, string> describe(Job pJob, Pipeline.STAGE? pSpecificStage)
        {
            string[] dims;

            var stage = this.fabric.getStage(pSpecificStage.Value);

            if (pSpecificStage.HasValue)
                dims = stage.isAllowed(pJob.parameters) ? stage.getDimensions(pJob) : new string[] { };
            else
                dims = this.allDimensions;

            var items = new Dictionary<string, string>();
            foreach (var item in dims)
                if (pJob.parameters.Variables.getInstance(item).HasValue)
                    items.Add(item, pJob.parameters.Variables.getInstance(item).R(4));

            return items;
        }
    

        public bool isFinished => this.stack == null || this.stack.Count == 0;


        public List<Params> unfold()
        {
           
            if (dimensions == null || dimensions.Length==0)
            {
                this.stack.Push(this.reference);
                return this.stack.ToList();
            }
            
            var result = new List<decimal?[]>();

            this.unroll(0, this.reference, dimensions, null, result);

 
            foreach (var experiment in result)
            {
                var j = this.reference.cloneAndMerge();
                for (var i = 0; i < dimensions.Length; i++)
                {                   
                    if (experiment[i].HasValue)
                        j.Variables.setInstance(dimensions[i],  experiment[i]);
                }

                this.stack.Push(j);
            }            

            return this.stack.ToList();
        }

        private void unroll(int pCurrent, Params pParameters, string[] pDimensions, decimal?[] pWorkhorse, List<decimal?[]> pResults)
        {

            var expression = pParameters.Variables.getExpression(pDimensions[pCurrent]);         

            var dims = expression ==null ? new decimal?[] { null} : pParameters.Variables.parseFor(expression);

            //            var dims = pParameters.getDimension(pDimensions[pCurrent]);

//            if (dims.Count() == 0)
                //dims = new decimal?[] { null };// new double[1] { double.NaN };

            foreach (var v in dims)
            {
                var tmp = pWorkhorse == null ? new decimal?[pDimensions.Length] : pWorkhorse;

                tmp[pCurrent] = v;

                if (pCurrent >= pDimensions.Length-1)
                    pResults.Add(tmp.clone());
                else
                    unroll(pCurrent + 1, pParameters, pDimensions, tmp, pResults);
            }

        }*/
    }
}

