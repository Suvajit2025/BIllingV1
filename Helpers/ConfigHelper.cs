using ERPv1.Models; // Ensure this points to where your AppConfigModel is
using Newtonsoft.Json;
using System.IO;

namespace ERPv1.Helpers
{
    public static class ConfigHelper
    {
        private static readonly string _filePath = Path.Combine(Directory.GetCurrentDirectory(), "Subscription.json");

        public static AppConfigModel GetAppConfig()
        {
            try
            {
                if (!File.Exists(_filePath))
                    return null;

                string jsonString = File.ReadAllText(_filePath);
                return JsonConvert.DeserializeObject<AppConfigModel>(jsonString);
            }
            catch (Exception)
            {
                // Log exception if needed
                return null;
            }
        }

        public static List<FinancialYear> GetFinancialYears()
        {
            var config = GetAppConfig();
            return config?.FinancialYears ?? new List<FinancialYear>();
        }

        public static DocPrefix GetPrefixes()
        {
            var config = GetAppConfig();
            return config?.DocPrefix ?? new DocPrefix();
        }
    }
}