using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    class DDLCandles : DDL
    {

        public DDLCandles()
        {

        }


        public override string getCreation()
        {

            var result = @"
                              DROP TABLE IF EXISTS candles.candle CASCADE;
                              CREATE UNLOGGED  TABLE IF NOT EXISTS candles.candle (
                                asset bigint not null,
                                resolution int not null,
                                timeindex bigint not null, 
                                starttime timestamp with time zone not null,
                                stoptime timestamp with time zone not null,
                                open double precision not null,
                                high double precision not null,
                                low double precision not null, 
                                close double precision not null, 
                                volume double precision not null,
                                metrics double precision[] not null default '{}'::double precision[],
                                captures double precision[] not null default '{}'::double precision[],
                                computed double precision[] not null default '{}'::double precision[],
                                PRIMARY KEY (asset, resolution, timeindex)
                            ) PARTITION BY RANGE (timeindex);";

            var pointer = new DateTimeOffset(2021, 01, 1, 0, 0, 0, new TimeSpan(0));

            for (var i = 0; i < Settings.DDL_TIMEFRAME * 31; i++)
            {

                var subTables = @"  DROP TABLE IF EXISTS candles.candle_{0};
                                    CREATE UNLOGGED TABLE candles.candle_{0} PARTITION OF candles.candle FOR VALUES FROM ('{1}') TO ('{2}');";

                //   var subTables = "CREATE UNLOGGED  TABLE IF NOT EXISTS candle_{0} (LIKE trade INCLUDING ALL, CHECK (starttime >= DATE '{1}' AND stoptime< DATE '{2}' )) inherits(candle);";

                result += string.Format("\n" + subTables, pointer.ToString("yyyy_MM_dd"), pointer.ToUnixTimeSeconds(), pointer.AddDays(1).ToUnixTimeSeconds());

                /*             var subIndex = "CREATE INDEX trade_{0}_date_idx ON trade_{0} (asset, tindex(datetime, {1}));";

                             result += string.Format("\n" + subIndex, pointer.ToString("yyyy_MM"), (int)Candles.getResolutions().Keys.Min());*/

                pointer = pointer.AddDays(1);
            }

            return result;
        }
        /*

CREATE UNLOGGED  TABLE IF NOT EXISTS candle_5s (CHECK ( resolution=5 ), PRIMARY KEY (asset, timeindex)) inherits (candle) ;
                    CREATE UNLOGGED  TABLE IF NOT EXISTS candle_15s (CHECK ( resolution=15 ), PRIMARY KEY (asset, timeindex)) inherits (candle);
                    CREATE UNLOGGED  TABLE IF NOT EXISTS candle_60s (CHECK ( resolution=60 ),  PRIMARY KEY (asset, timeindex)) inherits (candle);
                    CREATE UNLOGGED  TABLE IF NOT EXISTS candle_300s (CHECK ( resolution=300 ), PRIMARY KEY (asset, timeindex)) inherits (candle);
                    CREATE UNLOGGED  TABLE IF NOT EXISTS candle_3600s (CHECK ( resolution=3600), PRIMARY KEY (asset, timeindex)) inherits (candle);
                    CREATE UNLOGGED  TABLE IF NOT EXISTS candle_86400s (CHECK ( resolution=86400 ),  PRIMARY KEY (asset,  timeindex)) inherits (candle);";

    return result;
}

public override string getTriggers()
{
    return null;

    var result = "";

    foreach (var item  in Candles.getResolutions().Keys)
    {
        result += string.Format(@"
                    DROP TRIGGER IF EXISTS updatecandles_tr ON candle_{0}s;
                    CREATE TRIGGER updatecandles_tr AFTER INSERT OR UPDATE ON candle_{0}s
                    FOR EACH ROW EXECUTE PROCEDURE updatecandles_func();", (int)item);

    }

    return result;
}
*/
        public override string getTriggers()
        {
            var result = "";
            /*
            result += string.Format(@"
                                            CREATE TRIGGER observedates_tr AFTER INSERT on candle
                                            FOR EACH ROW WHEN (NEW.resolution={0}) EXECUTE PROCEDURE observedates();", (int)Candles.RES.I_5m);
            /*
            result += @"
                            DROP TRIGGER IF EXISTS updatecandles_tr ON trades.trade;
                            CREATE TRIGGER updatecandles_tr AFTER INSERT ON trades.trade
                            FOR EACH ROW 
                            WHEN (coalesce(current_setting('cramos.bulkload', 't'), 'FALSE') = 'FALSE')
                            EXECUTE PROCEDURE updatecandles_func();";*/

            return result;
        }



        public override string getFunctions()
        {
            var result = "";
            /*
            var pointer = new DateTime(2021, 01, 1);

            for (var i = 0; i < Settings.DDL_TIMEFRAME; i++)
            {*/

            result += @"
                        CREATE OR REPLACE FUNCTION observedates() RETURNS TRIGGER 
                        language plpgsql
                        as $body$
                            BEGIN

                                IF(TG_OP = 'INSERT') THEN
                                    UPDATE asset set maximum = greatest(maximum, NEW.starttime), minimum = least(minimum, NEW.starttime) WHERE id = NEW.asset;
                                END IF;

                               RETURN NULL;
                            END;
                        $body$; ";

            result += @"
                CREATE OR REPLACE function updatecandles_func() returns trigger
                  language plpgsql
                as
                $body$
                declare
                    _sql text;
                    res int;
                    resolutions int[] := array[15, 60, 300, 3600, 86400];
                 begin

                    if tg_op = 'INSERT' then
                    
                         FOR i IN 1 .. array_upper(resolutions, 1)
                         LOOP

                            res := resolutions[i];

                            INSERT INTO candle VALUES
                                (NEW.asset, res, tindex(NEW.datetime, res), NEW.datetime, NEW.datetime, NEW.price, NEW.price, NEW.price, NEW.price, NEW.price * NEW.size, NEW.metrics)
                                ON CONFLICT(asset, resolution, timeindex) DO
                                UPDATE
                                SET starttime = Least(candle.starttime, excluded.starttime),
                                    stoptime = Greatest(candle.stoptime, excluded.stoptime),
                                    high = Greatest(excluded.high, candle.high),
                                    low = Least(excluded.low, candle.low),
                                    open = CASE WHEN excluded.starttime < candle.starttime THEN excluded.open ELSE candle.open END,
                                    close = CASE WHEN excluded.stoptime > candle.stoptime THEN excluded.close ELSE candle.close END,
                                    volume = candle.volume + (excluded.volume),
                                    metrics = sum(EXCLUDED.metrics, candle.metrics);
                      
                         END LOOP;
                    END IF;

                     RETURN NULL;
                     end;
                $body$;";

            return result;
        }/*
            return @"
                    CREATE OR REPLACE function updatecandles_func() returns trigger
                      language plpgsql

                    as
                    $body$
                    DECLARE
                        res int;
                        resolutions int[] := array[5, 15, 60, 300, 3600, 86400];
                    BEGIN 
          
                        FOR i IN 1 .. array_upper(resolutions, 1)
                        LOOP
                      --      RAISE NOTICE '% vs %', resolutions[i], NEW.resolution;
                            IF resolutions[i]=NEW.resolution AND array_upper(resolutions, 1)>i THEN
                                res = resolutions[i+1];
                                --RAISE NOTICE 'Found target %', res;
                            END IF;                    
                        END LOOP;      

                      IF (res IS NOT NULL AND (tg_op = 'INSERT' OR tg_op = 'UPDATE')) THEN
                            --RAISE NOTICE 'calling from % to %, with date %', NEW.resolution, res, NEW.starttime;
                            PERFORM update_candle(NEW.resolution, res, NEW.starttime);
                      --ELSE 
                        --RAISE NOTICE 'No target found';
                      END IF;

                    RETURN NULL;
                    end;

                $body$;



            CREATE OR REPLACE FUNCTION update_candle(sourceres int, targetres int, ts timestamptz)
                RETURNS int
            AS
            $$
            DECLARE
                _sql text;
            BEGIN
                 _sql := 'INSERT INTO candle_'|| targetres ||'s as candle 
                        SELECT asset, '|| targetres ||', tindex(c.starttime, '|| targetres ||'), min(starttime), max(stoptime), ohlc_open(open, starttime), max(high), min(low), ohlc_close(close, stoptime), sum(volume), array_sum(metrics)
                        FROM candle_'|| sourceres ||'s as c
                        WHERE       c.timeindex >= tindexstart($1, '|| targetres ||')
                                AND c.timeindex <  tindexstop($1, '|| targetres ||')
                        GROUP BY asset, tindex(c.starttime, '|| targetres ||')
                        ON CONFLICT (asset, timeindex) DO UPDATE 
                        SET starttime = EXCLUDED.starttime,
                            stoptime = EXCLUDED.stoptime,
                            open = EXCLUDED.open,
                            high = EXCLUDED.high,
                            low = EXCLUDED.low,
                            close = EXCLUDED.close,
                            volume = EXCLUDED.volume,
                            metrics = EXCLUDED.metrics';

                --RAISE NOTICE '%', _sql;
                EXECUTE _sql using ts;

                RETURN 0;
            END
            $$ LANGUAGE plpgsql;
            ";
        }
            */

    }
}
