using Cramos;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Linq.Expressions;
using System.Net.WebSockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public interface IFeatureContainer : IFeedReceiver
    {
        public delegate double IFeedFunction(Asset x, Instrument I, EXU y);
        // That's it - just the delegate definition
    }

    public abstract class FeatureContainer : IFeatureContainer
    {
        protected Indicators indicators;

        public virtual EXU.TYPE feeds => EXU.TYPE.TRADE;
        public virtual EXU.TYPE triggers => ((EXU.TYPE)0);

        public FeatureContainer()
        {
            this.indicators = new Indicators();
        }

        public virtual void init() { }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual void receiveFeed(Asset pAsset, Instrument pI, EXU pUpdate)
        {

        }
    }
}

































