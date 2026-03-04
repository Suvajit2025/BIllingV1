using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Serilog;
using System.Data;

namespace ERPv1.DataAccess
{
    public class DapperDataAccess
    {
        private readonly string _connectionString;

        public DapperDataAccess(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(_connectionString))
                throw new InvalidOperationException("Connection string 'Default' is missing.");
        }

        private IDbConnection GetConnection() => new SqlConnection(_connectionString);

        private void LogException(Exception ex, string methodName, string queryOrSP)
        {
            Log.Error(ex, "Error in {Method} | Query: {QueryOrSP}", methodName, queryOrSP);
        }

        // 1. Replaces Int_ProcessAsync (Returns SP Return Value)
        public async Task<int> ExecuteAsync(string storedProcedure, object parameters = null)
        {
            var dynamicParams = new DynamicParameters(parameters);
            dynamicParams.Add("RetVal", dbType: DbType.Int32, direction: ParameterDirection.ReturnValue);

            try
            {
                using var con = GetConnection();
                await con.ExecuteAsync(storedProcedure, dynamicParams, commandType: CommandType.StoredProcedure, commandTimeout: 0);
                return dynamicParams.Get<int>("RetVal");
            }
            catch (Exception ex)
            {
                LogException(ex, nameof(ExecuteAsync), storedProcedure);
                throw new ApplicationException("Error processing request.", ex);
            }
        }

        // 2. Replaces Dt_ProcessAsync & Ds_ProcessAsync (Returns List of Objects)
        // Note: Dapper returns IEnumerable<dynamic> which replaces the heavy DataTable
        public async Task<IEnumerable<T>> QueryAsync<T>(string storedProcedure, object parameters = null)
        {
            try
            {
                using var con = GetConnection();
                return await con.QueryAsync<T>(storedProcedure, parameters, commandType: CommandType.StoredProcedure, commandTimeout: 0);
            }
            catch (Exception ex)
            {
                LogException(ex, nameof(QueryAsync), storedProcedure);
                throw new ApplicationException("Error fetching data.", ex);
            }
        }

        // 3. Replaces Int_ProcessWithTVPAsync
        public async Task<int> ExecuteWithTVPAsync(string storedProcedure, string tvpParameterName, string tvpTypeName, DataTable tvpData)
        {
            var dynamicParams = new DynamicParameters();
            dynamicParams.Add(tvpParameterName, tvpData.AsTableValuedParameter(tvpTypeName));
            dynamicParams.Add("RetVal", dbType: DbType.Int32, direction: ParameterDirection.ReturnValue);

            try
            {
                using var con = GetConnection();
                await con.ExecuteAsync(storedProcedure, dynamicParams, commandType: CommandType.StoredProcedure);
                return dynamicParams.Get<int>("RetVal");
            }
            catch (Exception ex)
            {
                LogException(ex, nameof(ExecuteWithTVPAsync), storedProcedure);
                throw new ApplicationException("Error processing TVP request.", ex);
            }
        }

        // 4. Replaces Int_ProcessWithMultipleTVPsAsync
        public async Task<int> ExecuteWithMultipleTVPsAsync(string storedProcedure, object standardParams, Dictionary<string, (string TypeName, DataTable Data)> tvpParams)
        {
            var dynamicParams = new DynamicParameters(standardParams);

            foreach (var tvp in tvpParams)
            {
                dynamicParams.Add(tvp.Key, tvp.Value.Data.AsTableValuedParameter(tvp.Value.TypeName));
            }

            dynamicParams.Add("RetVal", dbType: DbType.Int32, direction: ParameterDirection.ReturnValue);

            try
            {
                using var con = GetConnection();
                await con.ExecuteAsync(storedProcedure, dynamicParams, commandType: CommandType.StoredProcedure);
                return dynamicParams.Get<int>("RetVal");
            }
            catch (Exception ex)
            {
                LogException(ex, nameof(ExecuteWithMultipleTVPsAsync), storedProcedure);
                throw new ApplicationException("Error processing multiple TVPs.", ex);
            }
        }
    }
}