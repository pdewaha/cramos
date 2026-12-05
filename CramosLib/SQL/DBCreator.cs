using Dapper;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    /*
     * 
     * 
     * Move postgresql folder https://www.digitalocean.com/community/tutorials/how-to-move-a-postgresql-data-directory-to-a-new-location-on-ubuntu-18-04
     * 
     *  GRANT CREATE ON DATABASE cramos TO cramos;
     *  create schema trades;
     *  create schema candles;
        ALTER ROLE cramos SET search_path = public, trades, candles;

    */
    public class DBCreator
    {
        private Cramos cramos;

        public bool create(Cramos pCramos)
        {
            try
            {
                this.cramos = pCramos;
          
                if (executeOn(new DDLFunctions()) == false)
                    return false;

                if (executeOn(new DDLAsset()) == false)
                    return false;

                if (executeOn(new DDLUpdates()) == false)
                    return false;

                /*                if (executeOn(new DDLTrades()) == false)
                                    return false;

                                if (executeOn(new DDLCandles()) == false)
                                    return false;
                */
                if (executeOn(new DDLPosition()) == false)
                    return false;

                if (executeOn(new DDLExchange()) == false)
                    return false;

                if (executeOn(new DDLRunners()) == false)
                    return false;

                if (executeOn(new DDLBoiler()) == false)
                    return false;

                if (executeOn(new DDLOther()) == false)
                    return false; 
             
                if (executeOn(new DDLReports()) == false)
                    return false;


                Log.info("DBCREATOR", "Successfully create all items");

            }
            catch (Exception e)
            {
                Log.error("ERROR", "Error during db creation (" + e.Message + ")", e);
            }

            return true;
        }
       
        private bool executeOn(DDL pDDL)
        {
            string ddl = null;
            try
            {

               ddl = pDDL.getCreation();

                if (ddl != null)
                    executeCommand(ddl, pDDL.SEARCH_PATH);

                ddl = pDDL.getFunctions();

                if (ddl != null)
                    executeCommand(ddl, pDDL.SEARCH_PATH);

                ddl = pDDL.getTriggers();
                    
                if (ddl != null)
                    executeCommand(ddl, pDDL.SEARCH_PATH);

                Log.debug("DBCREATOR", "Part DB (" + pDDL.GetType().Name + ") created");
            }
            catch (Exception e)
            {
                Log.error("DBCREATION", "Failed with (" + e.Message + ") on ("+pDDL.GetType().Name+")", e);
                this.cramos.exit(Exit.CODES.EXCEPTION, "Table creation error on ("+pDDL.GetType().ToString()+")");
            }
            

            return true;
        }

        private bool executeCommand(string pCommand, string pSearchPath=null)
        {

            Log.debug("DDL", pCommand.Replace("{}", "<[ARRAYHACK]>"));
            
            var db = this.cramos.mod<DBMS>().spawnAnonymousAccessor();

            //db.connection.Execute("SET search_path="+(search_path ?? "public"));

            var command = pCommand.Replace("%UNLOGGED%", ""); // this.cramos.getOptions().isTesting() ? "UNLOGGED" : "");
            var cmd = db.connection.CreateCommand();
            cmd.CommandText = command;

            return cmd.ExecuteNonQuery() > 0;
        }
    }
}
