using ERPv1.DataAccess;
using Serilog;
using System.Data;
using Dapper;

namespace ERPv1.HelperClass
{
    public class DapperDataService
    {
        private readonly DapperDataAccess _db;

        public DapperDataService(DapperDataAccess db)
        {
            _db = db;
        }

        // 1. Process Logic (Add/Update/Delete) - Returns the RetVal from SP
        public async Task<int> ExecuteAsync(string storedProcedure, object parameters)
        {
            try
            {
                // Dapper converts the object (Dictionary or Anonymous) to SQL Params automatically
                return await _db.ExecuteAsync(storedProcedure, parameters);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Dapper Execute Error: {SP}", storedProcedure);
                throw new ApplicationException("An error occurred during the save operation.", ex);
            }
        }

        // 2. Fetch Data (Replaces Dt_ProcessAsync)
        // Returns dynamic objects which are easier to use in Views than DataTables
        public async Task<IEnumerable<dynamic>> GetListAsync(string storedProcedure, object parameters)
        {
            try
            {
                return await _db.QueryAsync<dynamic>(storedProcedure, parameters);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Dapper Query Error: {SP}", storedProcedure);
                throw new ApplicationException("An error occurred while retrieving records.", ex);
            }
        }

        // 3. Strongly Typed Fetch (Best Practice)
        // Usage: GetListAsync<CustomerModel>("SP_GetCustomers", params)
        public async Task<IEnumerable<T>> GetListAsync<T>(string storedProcedure, object parameters)
        {
            try
            {
                return await _db.QueryAsync<T>(storedProcedure, parameters);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Dapper Typed Query Error: {SP}", storedProcedure);
                throw new ApplicationException($"An error occurred while retrieving {typeof(T).Name} records.", ex);
            }
        }

        // 4. Single TVP Processing
        public async Task<int> ProcessWithTVPAsync(string storedProcedure, string tvpParamName, string tvpTypeName, DataTable tvpData)
        {
            try
            {
                return await _db.ExecuteWithTVPAsync(storedProcedure, tvpParamName, tvpTypeName, tvpData);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Dapper TVP Error: {SP}", storedProcedure);
                throw new ApplicationException("An error occurred during TVP processing.", ex);
            }
        }

        // 5. Multiple TVPs Processing
        public async Task<int> ProcessWithMultipleTVPsAsync(string storedProcedure, object standardParams, Dictionary<string, (string TypeName, DataTable Data)> tvpParameters)
        {
            try
            {
                return await _db.ExecuteWithMultipleTVPsAsync(storedProcedure, standardParams, tvpParameters);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Dapper Multi-TVP Error: {SP}", storedProcedure);
                throw new ApplicationException("An error occurred during multi-TVP processing.", ex);
            }
        }
    }
}