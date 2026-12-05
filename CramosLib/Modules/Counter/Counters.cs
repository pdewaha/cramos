using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public class Counters
    {

        private static Counters _instance;
         

        // Technical
        public double Heartbeats { get; set; }
        public double Memory { get; set; }
        public double Uptime { get; set; }
        public double Exchanges { get;  set; }
        public double ComputationDequeues { get; set; }
        public double IngestionException { get; set; }

        public double ExchangeConnError { get; set; }

        public double OrderAnomalies { get; set; }

        // Decision Filters
        public double filterPriceTooSmall { get;  set; }
        public double filterPropCoolOff { get;  set; }
        public double filterHasPosition { get;  set; }
        public double filterBadLatency { get;  set; }
        public double filterInvalidRQ { get;  set; }
        public double filterComputedBad { get;  set; }
        public double filterNonTrading { get;  set; }
        public double filterNonDataEx { get;  set; }
        public double DecisionInquiries { get;  set; }


        // Latencies
        public double OrderBookLatency { get; set; }
        public double LiquidationLatency { get; set; }
        public double FundingFeeLatency { get; set; }
        public double TradeLatency { get; set; }

        

        // Decider & Positions
        public double PositionsRecommended { get; set; }
        public double PositionsLong { get; set; }
        public double PositionsShort { get; set; }
        public double PositionsOpened { get; set; }
        public double BudgetLimitation { get; set; }
        public double DecisionFiltered { get; set; }
        public double PositionFills { get; set; }
        public double TookProfit { get; set; }
        public double StoppedLoss { get; set; }
        public double OrderUpdates { get; set; }
        public double Budget { get; set; }
        public double BrokerAssetReset { get; set; }
        public double BrokerSynchronisations { get; set; }

        public double Savings { get; set; }
        public double filterAssetIncomplete { get; set; }

        // Generals
        public double EXUS { get; set; }

        // Fabric

        public double Labels { get; set; }
        public double Experiments { get; set; }

        // Structures

        public double AbsorbedDps { get; set; }
        public double IgnoredDps { get; set; }
        public double CandleCheck { get; set; }
        public double CandlesComputed { get; set; }
        public double TradesComputed { get; set; }


        public double ComputedTradesInvokes { get; set; }
/*        public double TreatedCandles { get; set; }
        public double EnqCandles { get; set; }

        public double DataFileHistorizations { get; set; }*/



        public double MessageOut { get; set; }
        public double MessageIn { get; set; }

        // Passes & fails of trader audit routine
        public double HealthChecksPassed { get; set; }
        public double HealthChecksFailed { get; set; }


        // Fabrics
        public double SimLampLightKills { get; set; }


        //public double TradesHistorized { get; set; }


        //        public double ComputationsHistorized { get; set; }


        //public double OBUpdates { get; set; }
        public double Quotes { get; set; }
        public double Trades { get; set; }
        public double Fundings { get; set; }
        public double Disconnects { get; set; }
        public double Liquidations { get; set; }
        public double TradeConns { get;  set; }
        public double OrderConns { get;  set; }
        public double OrphanConns { get;  set; }
        public double RunExecutions { get;  set; }
        public double RunFails { get;  set; }
        public double PlansFailed { get;  set; }
        public double PlansExecuted { get;  set; }
        public int PositionCanceled { get; set; }
        public int PositionsClosed { get; set; }
        public int Capacity { get; set; }
        public int WorkerLoad { get; set; }
        public int QueueSize { get; set; }
        public int SanRemainMin { get; set; }
        public int SanRemainHour { get; set; }
        public int SanRemainMonth { get; set; }
        //public int OrderBookConns { get; set; }
        public int OrderBookFullsets { get;  set; }
        public int OrderBookChanges { get; set; }        
        public int filterDueToSuspension { get; set; }
        public int filterWarmUp { get; set; }
        public int filteredByCorruptionCoolOff { get; set; }
        public int invalidPositionRec { get; internal set; }
        public int PositionsFiltered { get; internal set; }

        // 
        public int Debug { get; internal set; }


        public static Counters get()
        {
            if (_instance == null)
                _instance = new Counters();

            return _instance;
        }
         
        public static Counters reset()
        {
            _instance = new Counters();

            return _instance;
        }     

        public List<string> getProperties()
        {
            var fieldInfo = typeof(Counters).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            //var fieldInfo = typeof(Counters).GetProperties(BindingFlags.Static | BindingFlags.Public);
            
            var result = new List<string>();

            foreach (var props in fieldInfo)
            {
                //object value = props.GetValue(null); // value = "abc"
                result.Add(props.Name);
            }

            return result;
        }

        public Dictionary<string, double> ToDictionary()
        {
            return this.getProperties().ToDictionary(x=>x, x=>this.getByName(x));
        }

        public double getByName(string pName)
        {
            var value = typeof(Counters).GetProperty(pName);
            if (value == null)
                return 0;

            return Convert.ToDouble(value.GetValue(this));
        }

        public static void set(Counters pC)
        {
            _instance = pC;
        }

        public Counters clone()
        {
            var result = (Counters)this.CloneObject();
            return result;
            /*
            Type typeDest = this.GetType();
            Type typeSrc = this.GetType();

            var newValue = new Counters();
            // Collect all the valid properties to map

            var results = from srcProp in typeSrc.GetProperties()
                          let targetProperty = typeDest.GetProperty(srcProp.Name)
                          where srcProp.CanRead
                          && targetProperty != null
                          && (targetProperty.GetSetMethod(true) != null && !targetProperty.GetSetMethod(true).IsPrivate)
                          && (targetProperty.GetSetMethod().Attributes & MethodAttributes.Static) == 0
                          && targetProperty.PropertyType.IsAssignableFrom(srcProp.PropertyType)
                          select new { sourceProperty = srcProp, targetProperty = targetProperty };

            //map the properties
            foreach (var props in results)
            {
                //throws null
                var ctext = (props.sourceProperty.GetValue(this, null) as Context);
                if (ctext != null)
                    props.targetProperty.SetValue(newValue, ctext);
            }

            return newValue;*/
        }


        public void dump()
        {
            var m = new Matrix(16);

            foreach (var c in Counters.get().ToDictionary())
            {
                if (c.Value!=0)
                    m.add(c.Key, c.Value != 0 ? c.Value.R(2, true) : "");
            }

            m.printHorizontal();
        }
        
    }
}
