using System.Collections.Generic;
using MixERP.Net.Framework;
using MixERP.Net.i18n.Resources;
using Npgsql;

namespace PetaPoco
{
    public sealed class Factory
    {
        private const string ProviderName = "Npgsql";
        private static readonly object metaDatabaseLock = new object();
        private static string metaDatabase;

        static Factory()
        {
            PetaPocoConfiguration.EnsureProviderFactoriesRegistered();
        }

        /// <summary>
        /// The meta database name read from DbServer.config. Evaluated lazily on first read (the legacy eager
        /// static initializer would run before the host has called PetaPocoConfiguration.Configure).
        /// </summary>
        public static string MetaDatabase
        {
            get
            {
                if (metaDatabase == null)
                {
                    lock (metaDatabaseLock)
                    {
                        if (metaDatabase == null)
                        {
                            metaDatabase = ConfigurationHelper.GetDbServerParameter("MetaDatabase");
                        }
                    }
                }

                return metaDatabase;
            }
            set
            {
                lock (metaDatabaseLock)
                {
                    metaDatabase = value;
                }
            }
        }

        public static IEnumerable<T> Get<T>(string catalog, string sql, params object[] args)
        {
            try
            {
                using (Database db = new Database(GetConnectionString(catalog), ProviderName))
                {
                    return db.Query<T>(sql, args);
                }
            }
            catch (NpgsqlException ex)
            {
                string code = ex.SqlState ?? string.Empty;

                if (code.StartsWith("P"))
                {
                    string errorMessage = GetDBErrorResource(ex);
                    throw new MixERPException(errorMessage, ex);
                }

                throw;
            }
        }

        public static object Insert(string catalog, object poco)
        {
            try
            {
                using (Database db = new Database(GetConnectionString(catalog), ProviderName))
                {
                    return db.Insert(poco);
                }
            }
            catch (NpgsqlException ex)
            {
                string code = ex.SqlState ?? string.Empty;

                if (code.StartsWith("P"))
                {
                    string errorMessage = GetDBErrorResource(ex);
                    throw new MixERPException(errorMessage, ex);
                }

                throw;
            }
        }

        public static T Scalar<T>(string catalog, string sql, params object[] args)
        {
            try
            {
                using (Database db = new Database(GetConnectionString(catalog), ProviderName))
                {
                    return db.ExecuteScalar<T>(sql, args);
                }
            }
            catch (NpgsqlException ex)
            {
                string code = ex.SqlState ?? string.Empty;

                if (code.StartsWith("P"))
                {
                    string errorMessage = GetDBErrorResource(ex);
                    throw new MixERPException(errorMessage, ex);
                }

                throw;
            }
        }

        public static void NonQuery(string catalog, string sql, params object[] args)
        {
            try
            {
                using (Database db = new Database(GetConnectionString(catalog), ProviderName))
                {
                    db.Execute(sql, args);
                }
            }
            catch (NpgsqlException ex)
            {
                string code = ex.SqlState ?? string.Empty;

                if (code.StartsWith("P"))
                {
                    string errorMessage = GetDBErrorResource(ex);
                    throw new MixERPException(errorMessage, ex);
                }

                throw;
            }
        }

        private static string GetDBErrorResource(NpgsqlException ex)
        {
            string code = ex.SqlState ?? string.Empty;
            string message = DbErrors.Get(code);

            if (message == code)
            {
                PostgresException postgresException = ex as PostgresException;
                return postgresException != null ? postgresException.MessageText : ex.Message;
            }

            return message;
        }

        public static string GetConnectionString(string catalog = "")
        {
            string database = ConfigurationHelper.GetDbServerParameter("Database");

            if (!string.IsNullOrWhiteSpace(catalog))
            {
                database = catalog;
            }

            var connectionStringBuilder = new NpgsqlConnectionStringBuilder
            {
                Host = ConfigurationHelper.GetDbServerParameter("Server"),
                Database = database,
                Username = ConfigurationHelper.GetDbServerParameter("UserId"),
                Password = ConfigurationHelper.GetDbServerParameter("Password"),
                Port = int.Parse(ConfigurationHelper.GetDbServerParameter("Port")),
                Pooling = true,
                SslMode = SslMode.Prefer,
                MinPoolSize = 10,
                MaxPoolSize = 100,
                ApplicationName = "MixERP"
            };

            return connectionStringBuilder.ConnectionString;
        }
    }
}