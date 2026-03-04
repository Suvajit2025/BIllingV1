using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ERPv1._0.Controllers
{
    public class DatabaseController : Controller
    {
        private readonly IConfiguration _configuration;

        public DatabaseController(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult Backup()
        {
            try
            {
                string drive = "D:\\";
                // Check if D drive exists, otherwise fallback to C or App Root
                string rootPath = Directory.Exists(drive) ? drive : "C:\\";
                string folderName = $"INVI_BACKUP_{DateTime.Now.Year}";
                string targetDirectory = Path.Combine(rootPath, folderName);

                // Create directory if not exists
                if (!Directory.Exists(targetDirectory))
                {
                    Directory.CreateDirectory(targetDirectory);
                }

                string fileName = $"backup_{DateTime.Now:yyyy_MM_dd_HHmmss}.bak";
                string fullPath = Path.Combine(targetDirectory, fileName);

                // Get Connection String from appsettings.json
                string connectionString = _configuration.GetConnectionString("Default");
                var builder = new SqlConnectionStringBuilder(connectionString);
                string databaseName = builder.InitialCatalog;

                // SQL Command for backup
                string query = $"BACKUP DATABASE [{databaseName}] TO DISK = '{fullPath}' WITH FORMAT, MEDIANAME = 'SQLServerBackup', NAME = 'Full Backup of {databaseName}';";

                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        connection.Open();
                        command.ExecuteNonQuery();
                    }
                }

                TempData["Success"] = $"Backup created successfully at {fullPath}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Backup Failed: " + ex.Message;
            }

            return RedirectToAction("Index", "Dashboard");
        }
    }
}
