using Oracle.ManagedDataAccess.Client;
using System.Data;

namespace YourAppNamespace.Data
{
    public class OracleDbHelper
    {
        private readonly string _connectionString;

        public OracleDbHelper(string connectionString)
        {
            _connectionString = connectionString;
        }

        // Returns a single value (scalar) from a query
        public T GetScalar<T>(string query)
        {
            using (var conn = new OracleConnection(_connectionString))
            using (var cmd = new OracleCommand(query, conn))
            {
                conn.Open();
                object result = cmd.ExecuteScalar();
                return (T)Convert.ChangeType(result, typeof(T));
            }
        }

        // Returns a DataTable for SELECT queries
        public DataTable GetDataTable(string query)
        {
            using (var conn = new OracleConnection(_connectionString))
            using (var cmd = new OracleCommand(query, conn))
            using (var adapter = new OracleDataAdapter(cmd))
            {
                var dt = new DataTable();
                adapter.Fill(dt);
                return dt;
            }
        }

        // Execute non-query commands (INSERT, UPDATE, DELETE)
        public int ExecuteNonQuery(string query)
        {
            using (var conn = new OracleConnection(_connectionString))
            using (var cmd = new OracleCommand(query, conn))
            {
                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }
    }
}