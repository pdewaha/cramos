using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class DBMS : Module
    {
        protected DB db;
        protected DB _prod;
        protected IO io;

        public DB prod
        {
            get
            {
                if (_prod == null)
                    _prod = new DB(this.cramos, true, createConnection(Cramos.ENV.PROD));
                return _prod;
            }
        }

        protected DB _lab;

        public DB lab
        {
            get
            {
                if (_lab == null)
                    _lab = new DB(this.cramos, true, createConnection(Cramos.ENV.LAB));
                return _lab;
            }
        }

        protected DB _test;

        public DB test
        {
            get
            {
                if (_test == null)
                    _test = new DB(this.cramos, true, createConnection(Cramos.ENV.TEST));
                return _test;
            }
        }


        //public string database;

        protected Dictionary<Type, DB> lookup;
        protected Func<NpgsqlConnection, DB> factory;

        public DBMS(Cramos pCramos) : base(pCramos)
        {
            this.lookup = new Dictionary<Type, DB>();
            this.factory = (x) => {
                return new DB(this.cramos, true, x);
            };
        }

        async public override Task<bool> init()
        {
            this.db = this.factory(createConnection());

            this.io = new IO(this.cramos, this.cramos.config.redisHost, this.cramos.config.redisDB, IO.MODE.PG);

            //var result = this.db.Scalar("SELECT count(*) FROM asset");

            if (this.cramos.getOptions().createdb)
            {
                Log.console("Creating db");
                var dbc = new DBCreator();
                dbc.create(this.cramos);
                this.cramos.exit(Exit.CODES.OK, "Database created");
            }

            return true;
        }

        public string getDatabase()
        {
            return this.cramos.config.dbName;
        }

        private NpgsqlConnection createConnection(Cramos.ENV pEnv)
        {
            var config = this.cramos.config.getByEnvironnement(pEnv);

            var connstring = config.getDbConnectionString();

            var prod = new NpgsqlConnection(connstring);

            prod.Open();

            return prod;
        }

        private NpgsqlConnection createConnection()
        {
            var connstring = this.cramos.config.getDbConnectionString();

            var connection = new NpgsqlConnection(connstring);

            connection.Open();

            return connection;
        }

        public IO getIO()
        {
            return this.io;
        }

        public override Task close()
        {
            //this.redis.unsubscribe();

            return base.close();
        }

        public DB getFor(Type pType)
        {
            // access counter check here

            DB driver = this.db;            
            if (lookup.ContainsKey(pType))
                driver = lookup[pType];
/*
            if (driver.accessCounter > 9999999 && driver.isBusy()==false)
            {
                //this.db.swap(this.createConnection());               
            }
*/
            return driver;
        }

         
        public List<string> getConnections()
        {
            var result = new List<string>();

            return Utils.Merge<string>(new string[] { "cramos" }, this.lookup.Keys.Select(x=>x.Name).ToArray()).ToList();
        }

        public DB spawnAnonymousAccessor()
        {
            return this.factory(this.createConnection());
        }

        public void requestPrivateDBAccessor(object pDemand)
        {
            this.lookup.TryAdd(pDemand.GetType(), this.spawnAnonymousAccessor());
        }

        public void reset(Func<NpgsqlConnection, DB> pFactory)
        {
            this.factory = pFactory;

            this.db = pFactory(this.db?.connection);

            foreach (var item in this.lookup)
                this.lookup[item.Key] = pFactory(item.Value.connection);

        }
    }
}
