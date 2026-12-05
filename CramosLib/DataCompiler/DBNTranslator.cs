using Databento.Client.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Framework.DataCompiler
{
    public static class DBNTranslator
    {
        // Timestamps: https://databento.com/docs/standards-and-conventions/common-fields-enums-types#timestamps?historical=python&live=python&reference=python

        //https://databento.com/docs/schemas-and-data-formats/status#status-reason-variants?historical=python&live=python&reference=python
        public static EXU fromStatusMessage(Asset pAsset, StatusMessage pM)
        {

            return new EXU
            {
                type = EXU.TYPE.STATUS,
                id = 0,
                serverTS = pM.TimestampNs, // nano seconds timestamp TSEVENT, when the matching algo got the data
                clientTS = pM.TsRecv,
                delay = (int)(pM.TsRecv - pM.TimestampNs),
                asset = pAsset.id,
                instrument = pM.InstrumentId,
                publisherid = pM.PublisherId,
                status = (EXU.Status)(byte)pM.Action,

            };

            return new EXU { };
        }

        private static double toPrice(long pP) => pP / 1_000_000_000d;

        public static EXU fromStatisticsMessage(Asset pAsset, StatMessage pM)
        {
            // https://databento.com/docs/schemas-and-data-formats/statistics#types-of-statistics?historical=python&live=python&reference=python
            if (pM.StatType != 9)
                return null;

            return new EXU
            {
                type = EXU.TYPE.STATISTICS,

                serverTS = pM.TimestampNs,
                clientTS = pM.TsRecv,
                delay = pM.TsInDelta,
                asset = pAsset.id,
                instrument = pM.InstrumentId,
                id = pM.Sequence,
                publisherid = pM.PublisherId,
                openInterest = pM.Quantity

            };
        }

        public static EXU fromMBOMessage(Asset pAsset, MboMessage mbo)
        { 
            return new EXU 
            {
                type = (map(mbo.Action) == EXU.Action.Trade) ? EXU.TYPE.TRADE : EXU.TYPE.MBP1,

                price = toPrice(mbo.Price),
                side = map(mbo.Side),

                serverTS = mbo.TimestampNs,
                clientTS = mbo.TsRecv,
                delay = mbo.TsInDelta,

                flags = mbo.Flags,
                action = map(mbo.Action),
                size = mbo.Size,

                orderid = mbo.OrderId,

                
                asset = pAsset.id,
                instrument = mbo.InstrumentId,
                id = mbo.Sequence,
                publisherid = mbo.PublisherId,
            };
        }
        public static EXU fromMB1Message(Asset pAsset, Mbp1Message mbo)
        {
            if (toPrice(mbo.Price) == 9223372036.8547764 || mbo.TimestampNs == 1741903200013612979 || mbo.InstrumentId ==  42105263 )
            {
                var h = true;
            }
         

            if (map(mbo.Action) == EXU.Action.Trade)
            {
                return new EXU
                {
                    type =EXU.TYPE.TRADE,

                    price = toPrice(mbo.Price),
                    side = map(mbo.Side),

                    serverTS = mbo.TimestampNs,
                    clientTS = mbo.TsRecv,
                    delay = mbo.TsInDelta,

                    flags = mbo.Flags,
                    action = map(mbo.Action),
                    size = mbo.Size,

                    asset = pAsset.id,
                    instrument = mbo.InstrumentId,
                    id = mbo.Sequence,
                    publisherid = mbo.PublisherId,
                     
                    depth = mbo.Depth

                };
            }


            return new EXU
            {
                type = EXU.TYPE.MBP1,
 
                serverTS = mbo.TimestampNs,
                clientTS = mbo.TsRecv,
                delay = mbo.TsInDelta,

                flags = mbo.Flags,
                action = map(mbo.Action),
               // size = mbo.Size,

                asset = pAsset.id,
                instrument = mbo.InstrumentId,
                id = mbo.Sequence,
                publisherid = mbo.PublisherId,
                
                askCount = mbo.Level.AskCount,
                askSize = mbo.Level.AskSize,
                askPrice = toPrice(mbo.Level.AskPrice),

                bidCount = mbo.Level.BidCount,
                bidSize = mbo.Level.BidSize,
                bidPrice = toPrice(mbo.Level.BidPrice),

                depth = mbo.Depth

            };
        }

        public static EXU fromIDefMessage(Asset pAsset, InstrumentDefMessage mbo)
        {
            return new EXU
            {
                type = EXU.TYPE.DEFINITIONS,
                serverTS = mbo.TimestampNs,
                clientTS = mbo.TsRecv,
                asset = pAsset.id,
                instrument = mbo.InstrumentId,
                publisherid = mbo.PublisherId,
                limitUp = toPrice(mbo.HighLimitPrice),
                limitDown = toPrice(mbo.LowLimitPrice),
                expiration = mbo.Expiration,
                multiplier = mbo.ContractMultiplier,
                minLotSize = mbo.MinLotSize,
                updateAction = (EXU.SecurityUpdateAction)mbo.SecurityUpdateAction,
                instrumentClass = (EXU.InstrumentClass)mbo.InstrumentClass,
                symbolEncoded = Utils.encodeTickerSymbol(mbo.RawSymbol)
            };
        }

        public static EXU from(Asset pA, Record pR)
        {
            if (pR is MboMessage mbo)
                return fromMBOMessage(pA, mbo);

            if (pR is StatusMessage sm)
                return fromStatusMessage(pA, sm);

            if (pR is StatMessage stm)
                return fromStatisticsMessage(pA, stm);

            if (pR is Mbp1Message mb1)
                return fromMB1Message(pA, mb1);

            if (pR is InstrumentDefMessage df)
                return fromIDefMessage(pA, df);

            return null;
        }

        private static EXU.SIDE map(Side pSide)
        {
            return (EXU.SIDE)(byte)pSide;
        }

        private static EXU.Action map(Databento.Client.Models.Action pA)
        {
            return (EXU.Action)(byte)pA;
        }
    }
}
