using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class Position
    {
        public HedgedPosition _long;
        public HedgedPosition _short;

        public HedgedPosition getPositionForSide(ExchangeOrder.SIDE pSide)
        {
            if (pSide == ExchangeOrder.SIDE.LONG)
                return this._long;

            return this._short;
        }

        public int positionSize => (int) (this._long.size+this._short.size);

        public Position(Asset pAsset)
        {
            this._long = new HedgedPosition(ExchangeOrder.SIDE.LONG, pAsset);
            this._short = new HedgedPosition(ExchangeOrder.SIDE.SHORT, pAsset);
        } 

        public bool havePosition => this._long.havePosition || this._short.havePosition;

        public decimal getExposure()
        {
            return Math.Abs(this._long.size * this._long.price) + Math.Abs(this._short.size * this._short.price);
        }
        public void fillMatrix(Matrix pM, decimal pPrice)
        {
            this._long.fillMatrix(pM, pPrice);
            this._short.fillMatrix(pM, pPrice);            
        }
    }
}
