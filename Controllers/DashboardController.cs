using Microsoft.AspNetCore.Authorization; // 👈 Required for the Authorize attribute
using Microsoft.AspNetCore.Mvc;
using ERPv1.HelperClass;
using System.Data;

namespace ERPv1.Controllers
{
    [Authorize] // 🔒 This is the "Gatekeeper". No cookie = No access.
    public class DashboardController : BaseController
    {
        private readonly DataService _dataService;

        public DashboardController(DataService dataService)
        {
            _dataService = dataService;
        }
        //public async Task<IActionResult> Index()
        //{
        //    // Retrieve FYID from Session
        //    int? fyId = HttpContext.Session.GetInt32("FYID");

        //    DataSet ds = await _dataService.GetAllDatasetAsync("SP_GetDashboardMasterData",new Dictionary<string, object> { { "@FYID", fyId } });

        //    ViewBag.TodaySales = ds.Tables[0].Rows[0]["TodaySales"];
        //    ViewBag.SalesChangePercent = ds.Tables[0].Rows[0]["SalesChangePercent"];
        //    ViewBag.BillCount = ds.Tables[1].Rows[0]["TotalBills"];
        //    ViewBag.StockValuation = ds.Tables[2].Rows[0]["StockValuation"];
        //    ViewBag.TopProducts = ds.Tables[3];
        //    ViewBag.TopCustomers = ds.Tables[4];
        //    ViewBag.StockAlerts = ds.Tables[5];
        //    ViewBag.ProductSalesChart = ds.Tables[6];
        //    return View();
        //}
        public async Task<IActionResult> Index()
        {
            int? fyId = HttpContext.Session.GetInt32("FYID");

            if (fyId == null)
                return RedirectToAction("Login", "Account");

            DataSet ds = await _dataService.GetAllDatasetAsync(
                "SP_GetDashboardMasterData",
                new Dictionary<string, object> { { "@FYID", fyId } }
            );

            if (ds == null || ds.Tables.Count < 5)
                return View();

            /* ==============================
               TABLE 0 : TODAY SUMMARY
            ============================== */
            var summary = ds.Tables[0].Rows[0];

            ViewBag.TodaySales = Convert.ToDecimal(summary["TodaySales"]);
            ViewBag.YesterdaySales = Convert.ToDecimal(summary["YesterdaySales"]);
            ViewBag.SalesChangePercent = Convert.ToDecimal(summary["SalesChangePercent"]);
            ViewBag.BillCount = Convert.ToInt32(summary["TotalBills"]);
            ViewBag.AvgBillValue = Convert.ToDecimal(summary["AvgBillValue"]);

            /* ==============================
               TABLE 1 : STOCK VALUATION
            ============================== */
            ViewBag.StockValuation = Convert.ToDecimal(ds.Tables[1].Rows[0]["StockValuation"]);

            /* ==============================
               TABLE 2 : FAST MOVING
            ============================== */
            ViewBag.FastMoving = ds.Tables[2];

            /* ==============================
               TABLE 3 : DEAD STOCK
            ============================== */
            ViewBag.DeadStock = ds.Tables[3];

            /* ==============================
               TABLE 4 : CRITICAL STOCK
            ============================== */
            ViewBag.StockAlerts = ds.Tables[4];

            return View();
        }
    }
}