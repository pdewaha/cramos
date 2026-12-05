namespace Cramos
{
    /// <summary>
    /// Implement this interface on models that need to be notified when the active instrument changes.
    /// This is important for CME futures where contracts roll and expire.
    /// </summary>
    public interface IActiveInstrumentListener
    {
        /// <summary>
        /// Called when a new instrument becomes the active one (highest liquidity).
        /// Use this to reset indicators, migrate state, or adjust strategy parameters.
        /// </summary>
        void OnActiveInstrumentChanged(Asset pAsset, Instrument pNewInstrument);

        /// <summary>
        /// Called when an instrument is no longer the active one (but hasn't expired yet).
        /// Use this to finalize metrics or save state.
        /// </summary>
        void OnActiveInstrumentDeactivated(Asset pAsset, Instrument pInstrument);
    }
}