namespace Cramos {
    /*
    public class binance
    {

        public binance()
        {

        }
        
        private static readonly string TEST_KEY = Environment.GetEnvironmentVariable("CRAMOS_BINANCE_TEST_KEY") ?? "";
        private static readonly string TEST_SECRET = Environment.GetEnvironmentVariable("CRAMOS_BINANCE_TEST_SECRET") ?? "";

        static readonly string BINANCE_KEY = Environment.GetEnvironmentVariable("CRAMOS_BINANCE_KEY") ?? "";
        static readonly string BINANCE_SECRET = Environment.GetEnvironmentVariable("CRAMOS_BINANCE_SECRET") ?? "";

        BinanceSocketClient socket;
        BinanceClient client;

        public Bramos(bool pTestNet=true)
        {
            
            socket = new BinanceSocketClient(new BinanceSocketClientOptions() {

                BaseAddress = pTestNet == false ? "wss://stream.binance.com:9443/" : "wss://testnet.binance.vision/",
                ApiCredentials = new CryptoExchange.Net.Authentication.ApiCredentials(pTestNet ? TEST_KEY : BINANCE_KEY, pTestNet ? TEST_SECRET : BINANCE_SECRET),
                LogVerbosity = pTestNet? LogVerbosity.Debug : LogVerbosity.Info,
                LogWriters = new List<TextWriter> { Console.Out }
            });

            client = new BinanceClient(new BinanceClientOptions()
            {
                BaseAddress = pTestNet == false ? "https://api.binance.com/" : "https://testnet.binance.vision/",
                ApiCredentials = new CryptoExchange.Net.Authentication.ApiCredentials(pTestNet ? TEST_KEY : BINANCE_KEY, pTestNet ? TEST_SECRET : BINANCE_SECRET),
                LogVerbosity = pTestNet ? LogVerbosity.Debug : LogVerbosity.Info,
                LogWriters = new List<TextWriter> { Console.Out }
            });


        }

        public BinanceClient getClient()
        {
            return this.client;
        }

        public BinanceSocketClient getSocket()
        {
            return this.socket;
        }

        public void close()
        {            
            socket.UnsubscribeAll();
        }

        public void SubscribeToSpotUserStream()
        {

            var listenKeyResult = client.Spot.UserStream.StartUserStream();
            if (!listenKeyResult.Success)
                throw new Exception("Failed to start user stream: " + listenKeyResult.Error);

            var successAccount = socket.Spot.SubscribeToAllBookTickerUpdates(data =>
            {
                Log.dump(data);
            });

            
        }

        public void getOrderBook()
        {
            var result = client.Spot.Order.GetOpenOrders("BTCUSDT");
            Log.dump(result);
        }

        async public void getFeed()
        {
            try
            {

                var test = client.Spot.System.GetExchangeInfo();
                
                /*var orderBook = client.Spot.("BNBBTC", 10);
                var allPrices = client.General.pric();
                if (allPrices.Success)
                {
                    foreach (var price in allPrices.Data)
                        Console.WriteLine($"{price.Symbol}: {price.Price}");
                }
                else
                    Console.WriteLine($"Error: {allPrices.Error.Message}");
                */
    /*
        } catch (Exception e)
        {
            var halt = true;
        }

    }

}*/
}
