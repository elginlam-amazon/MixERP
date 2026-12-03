using System.Data;
using Npgsql;

namespace MixERP.Net.Utility.Installer.Helpers
{
    public class DatabaseHelper
    {
        public DatabaseHelper(string db, string password)
        {
            this.UserName = "postgres";
            this.DatabaseName = db;
            this.Password = password;
        }

        public DatabaseHelper(string db, string userName, string password)
        {
            this.DatabaseName = db;
            this.UserName = userName;
            this.Password = password;
        }

        public string DatabaseName { get; set; }
        public string Password { get; set; }
        public string UserName { get; set; }

        private string GetConnectionString()
        {
            NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder
            {
                Host = "localhost",
                Username = this.UserName,
                Password = this.Password,
                ApplicationName = "MixERP Installer"
            };

            if (!string.IsNullOrEmpty(this.DatabaseName))
            {
                builder.Database = this.DatabaseName;
            }

            return builder.ConnectionString;
        }

        public void ExecuteNonQuery(NpgsqlCommand command)
        {
            using (NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString()))
            {
                command.Connection = connection;
                connection.Open();
                command.CommandType = CommandType.Text;
                command.ExecuteNonQuery();
            }
        }

        public object GetScalarValue(NpgsqlCommand command)
        {
            using (NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString()))
            {
                command.Connection = connection;
                connection.Open();
                command.CommandType = CommandType.Text;
                return command.ExecuteScalar();
            }
        }
    }
}