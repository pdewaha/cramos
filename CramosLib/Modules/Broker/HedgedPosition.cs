using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class HedgedPosition
    {
        public ExchangeOrder.SIDE side { get; set; }
        public Asset asset { get; set; }

        public decimal price { get; set; }
        public decimal size { get; set; }        
        /*public decimal buysize { get; set; }
        public decimal sellsize { get; set; }*/
        public decimal fees { get; set; }
        public decimal leverage { get; set; }
        public decimal maxdrawdown { get; set; }

        public bool isLong => this.side == ExchangeOrder.SIDE.LONG;
        public bool isShort => this.side == ExchangeOrder.SIDE.SHORT;
        public bool havePosition => this.size != 0;


        // todo maybe later, maintenance margin property
        public HedgedPosition(ExchangeOrder.SIDE pSide, Asset pAsset)
        {
            this.side = pSide;
            this.asset = pAsset;
            this.size = 0;     
        }

        public void takeFrom(HedgedPosition pPosition)
        {
            this.price = pPosition.price;
            this.size = pPosition.size;
            this.fees = pPosition.fees;
            this.leverage = pPosition.leverage;
            this.maxdrawdown = pPosition.maxdrawdown;
        }

        public void trackPrice(EXU pUpdate) 
        {
            this.trackPrice((decimal)pUpdate.price);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void trackPrice(decimal pPrice)
        {
            if (this.havePosition == false)
                return;

            var gap = pPrice - this.price;

            if (isLong && gap < 0)
            {
                this.maxdrawdown = Math.Max(this.maxdrawdown, Math.Abs(gap))/this.price;
            }

            if (isShort && gap>0)
            {
                this.maxdrawdown = Math.Max(this.maxdrawdown, Math.Abs(gap))/this.price;
            }
        }

        public decimal getCost() =>Math.Abs((this.size * this.price) / Math.Max(1, this.leverage));
        public decimal getUnrealised(Decimal? pPrice)
        {
            if (pPrice.HasValue == false)
                return 0;

            var marketValue = (pPrice * Math.Abs(this.size));
            var currentValue = (this.price * Math.Abs(this.size));

            var unrealised = (this.size > 0) ? marketValue - currentValue : currentValue - marketValue; // 

            return unrealised.Value;
        }

        public void adjustPositions(OrderUpdate pUpdate)
        {
            var filledSize = pUpdate.filledsize.Value;
            var avgPrice = pUpdate.averageprice.Value;
            var sideModul = pUpdate.direction == ExchangeOrder.DIRECTION.CLOSE ? -1m : 1m;


            if (pUpdate.direction == ExchangeOrder.DIRECTION.OPEN)
            {
                this.fees += pUpdate.fees;
            }
            else
            {
                if (this.size == 0)
                    throw new Exception("Close on 0 position size called "+pUpdate);

                this.fees -= this.fees * (filledSize / this.size);
            }

            var wasPrice = this.price;

            this.price = ((this.price * this.size) + (avgPrice * filledSize)) / (this.size + filledSize);
           
            this.size += sideModul * filledSize;

            if (this.size == 0)
            {
                this.maxdrawdown = 0;
            }

#if !RELEASE
            Log.debug("POS", "New position size = " + this.size + " after order " + pUpdate);
#endif
        }

        public override string ToString()
        { 
            return "HedgedPosition ("+(this.isLong ? "LONG" : "SHORT")+") for (" + asset.fqsymbol + "), set to size (" + this.size.R() + ") with average entryprice (" + this.price.R() + ")  with fees ("+this.fees.R(4)+"), aprox unrealised pnl ("+ getUnrealised (asset.price)+ ")";
        }

        

        /*public decimal getFeesWith(decimal pFeePercentage)
        {
            return (this.price ?? 0) * (this.size ?? 0) * pFeePercentage;
        }
        public decimal getFees()
        {
            if (this.getOpenType() == ExchangeOrder.TYPE.MARKET)
                return this.getFeesWith(Cramos.get().mod<Accounting>().getTakerFeeForAsset(this.asset));
            else
                return this.getFeesWith(Cramos.get().mod<Accounting>().getMakerFeeForAsset(this.asset));
        }

        public override string ToString()
        {
            return asset + "> Limit (" + price + ") for size (" + this.size + ") profit (" + tp + "), stop (" + sl + ")";
        }
        
        public void adjustFillPrice(decimal pPrice, decimal pSize, decimal? pRemainingSize)
        {
            this.entryprice = ((pPrice * pSize) + (this.entryprice * this.size)) / (this.size + pSize);
            this.size += pSize;
            //this.cost = (this.price.Value * this.size.Value) / this.leverage;
        }

        
        
        public void adjustClosePrice(decimal pPrice, decimal pSize, decimal? pRemainingSize)
        {
            this.closeprice = ((pPrice * pSize) + ((this.closeprice * this.closedsize) ?? 0)) / (this.closedsize + pSize);

            if (pRemainingSize.HasValue && pRemainingSize == 0)
                this.closedsize = this.size.Value;
            else
                this.closedsize += pSize;
        }

        public decimal? getPNL()
        {
            if (this.isLong())
                return this.closeprice.HasValue ? (this.closeprice - this.price) * this.size : null;

            if (this.isShort())
                return this.closeprice.HasValue ? (this.price - this.closeprice) * this.size : null;

            return 0;
        }


        public bool isClosed()
        {
            return this.closedsize >= this.size;
        }

        public bool isNew()
        {
            return this.inState(STATE.NEW);
        }
        */

        public void fillMatrix(Matrix pM, decimal pPrice)
        {
            pM.add("Asset", this.asset.fqsymbol);
            pM.add("Type", this.isLong ? "long" : "short", 8);
            pM.add("EntryPrice", this.price.R(6));
            pM.add("CurPrice", pPrice.R(6));
            pM.add("PNL", (pPrice-this.price).R(6));
            pM.add("Size", this.size.R(6));
      //      pM.add("Fees", this.fees.R(6));
            pM.add("Unrealized", this.getUnrealised(pPrice).R(6));
            //pM.add("Maxcost", this.maxcost.R(6));
            //pM.add("Maxdrawdown", this.maxdrawdown.R(6));

        }
    }
}
