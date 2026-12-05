using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    class DDLFunctions : DDL
    {

        public DDLFunctions()
        {

        }

        public override string getCreation()
        {
            return null;

        }

        public override string getTriggers()
        {
            return null;
        }

        public override string getFunctions()
        {
            var result = @"

                            CREATE or replace FUNCTION array_union(a ANYARRAY, b ANYARRAY)
                            RETURNS ANYARRAY AS
                            $$
                              SELECT array_agg(x)
                              FROM (
                                SELECT unnest(a) x
                                UNION ALL
                                SELECT unnest(b)
                              ) AS u
                            $$ LANGUAGE SQL;

                            drop aggregate if exists array_union_agg(ANYARRAY);
                            CREATE AGGREGATE array_union_agg(ANYARRAY) (
                              SFUNC = array_union,
                              STYPE = ANYARRAY,
                              INITCOND = '{}'
                            );
                         
                            create or replace function array_diff(array1 anyarray, array2 anyarray)
                            returns anyarray language sql immutable as $$
                                select coalesce(array_agg(elem), '{}')
                                from unnest(array1) elem
                                where elem <> all(array2)
                            $$;

                            create or replace function ohlc_open_sfunc(agg_state Point, val float, ts timestamptz)
                            returns point
                            immutable
                            language plpgsql
                            as $$
                            declare
                              tindex float;
                            begin

                              tindex := extract(epoch from ts)::float;

                              if agg_state is null OR agg_state[1] > tindex then	
	                            return point(val, tindex); 
                              END IF;
 
                              return agg_state;
                            end;
                            $$;


                            create or replace function ohlc_close_sfunc(agg_state Point, val float, ts timestamptz)
                            returns point
                            immutable
                            language plpgsql
                            as $$
                            declare
                              tindex float;
                            begin

                              tindex := extract(epoch from ts)::float;

                              if agg_state is null OR agg_state[1] < tindex then	
	                            return point(val, tindex); 
                              END IF;
 
                              return agg_state;
                            end;
                            $$;

                            create or replace function ohlc_finalfunc(agg_state point)
                            returns float
                            immutable
                            strict
                            language plpgsql
                            as $$
                            begin
                              return agg_state[0]::float;
                            end;
                            $$;

                            drop aggregate if exists ohlc_open(float, timestamptz);
                            create aggregate ohlc_open(float, timestamptz)
                            (
                                sfunc = ohlc_open_sfunc,
                                stype = point,
                                finalfunc = ohlc_finalfunc
                            );


                            drop aggregate if exists ohlc_close(float, timestamptz);
                            create aggregate ohlc_close(float, timestamptz)
                            (
                                sfunc = ohlc_close_sfunc,
                                stype = point,
                                finalfunc = ohlc_finalfunc
                            );

                            CREATE OR REPLACE FUNCTION tindex(ts timestamp with time zone, res int) RETURNS bigint AS $$
                                  BEGIN
                
				                            return (floor(extract(epoch from ts)/res)*res)::bigint;

                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;


                     

                            CREATE OR REPLACE FUNCTION tindexaligndown(ts timestamp with time zone, res int) RETURNS timestamptz AS $$
                                  BEGIN
                
				                            return to_timestamp(tindex(ts,res)::bigint)::timestamptz;

                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;

   

                            CREATE OR REPLACE FUNCTION tindexalignup(ts timestamp with time zone, res int) RETURNS timestamptz AS $$
                                  BEGIN
                
				                            return to_timestamp((tindex(ts,res)+res)::bigint)::timestamptz;

                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;

                            CREATE OR REPLACE FUNCTION lowertradealignment(res int) RETURNS timestamptz AS $$
                                  BEGIN
                
				                            return (SELECT tindexalignup(min(datetime), res) FROM trade);

                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;

                            CREATE OR REPLACE FUNCTION uppertradealignment(res int) RETURNS timestamptz AS $$
                                  BEGIN
                
				                            return (SELECT tindexaligndown(max(datetime), res) FROM trade);

                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;

                            CREATE OR REPLACE FUNCTION lowercandlealignment(res int) RETURNS timestamptz AS $$
                                  BEGIN
                
				                            return (SELECT tindexaligndown(coalesce(min(starttime),now()), res) FROM candle);

                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;

                            CREATE OR REPLACE FUNCTION uppercandlealignment(res int) RETURNS timestamptz AS $$
                                  BEGIN
                
				                            return (SELECT tindexalignup(coalesce(max(starttime), now()),res) FROM candle);

                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;

                            CREATE OR REPLACE FUNCTION tindexstart(tindex bigint, res int) RETURNS timestamptz AS $$
                                  BEGIN
                
				                            return to_timstamp(tindex*res)::timestamptz;

                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;


                            CREATE OR REPLACE FUNCTION tindexstop(tindex bigint, res int) RETURNS timestamptz AS $$
                                  BEGIN
                
				                            return to_timstamp((tindex*res)+res)::timestamptz;

                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;


                            CREATE OR REPLACE FUNCTION tindexstart(ts timestamptz, res int) RETURNS bigint AS $$
                                  BEGIN                
	                                return tindex(ts, res);
                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;


                            CREATE OR REPLACE FUNCTION tindexstop(ts timestamptz, res int) RETURNS bigint AS $$
                                  BEGIN                
                                    return tindex(ts, res)+res;
                                  END;
                            $$ LANGUAGE plpgsql IMMUTABLE;





                            CREATE OR REPLACE FUNCTION array_add(_a numeric[], _b numeric[])
                              RETURNS numeric[]
                            AS
                            $$
                            BEGIN
                              RETURN ARRAY(
                                SELECT coalesce(a, 0) + coalesce(b, 0)
                                FROM unnest(_a, _b) WITH ORDINALITY AS x(a, b, n)
                                ORDER BY n
                              );
                            END
                            $$ LANGUAGE plpgsql;

                  

                        CREATE OR REPLACE FUNCTION sum(double precision[], double precision[]) RETURNS double precision[] AS $$
                        DECLARE
                          result double precision[];
                          i int;
                        BEGIN
  
                          result = '{}'::double precision[];

                          FOR i IN 1 .. Greatest(cardinality($1), cardinality($2))
                          LOOP
                            result[i] := coalesce($1[i],0)+coalesce($2[i],0);
                          END LOOP;
                          RETURN result;
                        END;
                        $$ LANGUAGE plpgsql;


                        DROP AGGREGATE IF EXISTS array_sum(double precision[]);
                        CREATE AGGREGATE array_sum(double precision[])
                            (
                              sfunc = sum,
                              stype = double precision[],
                              initcond = '{}'
                            );


                   
                            ";


            return result;
        }
    }
}
