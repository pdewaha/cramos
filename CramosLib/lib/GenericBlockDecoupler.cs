using CommandLine;
using CsvHelper;
using CsvHelper.Configuration;
using Dapper;
using Newtonsoft.Json;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace Cramos
{
    public class GenericBlockDecoupler<T> : ConcurrentBlockWorker<T> where T: class
    {
        Action<List<T>> action;
          
        public GenericBlockDecoupler(Cramos pCramos, Action<List<T>> pCallback, int pInterval, int pBufferSize=20000) : base(pCramos)
        {
            this.action = pCallback;
            this.interval = pInterval;
            this.bufferSize = pBufferSize;
        }


        async public override Task<bool> init()
        {
            if (await base.init() == false)
                return false;

            return true;
        }

        async public override Task<bool> start()
        {        
            return await base.start();
        }

        public override bool callback(T[] pPayload)
        {
            this.action(new List<T>(pPayload));

            return true;
        }
    }
}
