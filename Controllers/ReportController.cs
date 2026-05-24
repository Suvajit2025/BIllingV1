using ClosedXML.Excel;
using ERPv1.HelperClass;
using iTextSharp.text.pdf;
using Microsoft.AspNetCore.Mvc;
using System.Data;

namespace ERPv1._0.Controllers
{
    public class ReportController : BaseController
    {
        private readonly DataService _dataService;
        public ReportController(DataService dataService)
        {
            _dataService = dataService;
        }

        public IActionResult Index()
        {
            return View();
        }
        public IActionResult StockLedgerReport()
        {
            return View();
        }

        public IActionResult CustomerWiseSaleReport()
        {
            var today = DateTime.Today;
            var fromDate = new DateTime(today.Year, today.Month, 1);
            var toDate = fromDate.AddMonths(1).AddDays(-1);

            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetCustomerWiseSaleReport(DateTime? fromDate, DateTime? toDate, int? customerId)
        {
            int fyId = HttpContext.Session.GetInt32("FYID") ?? 0;
            if (fyId == 0)
                return Unauthorized(new { message = "Financial year session expired." });

            if (!fromDate.HasValue && !toDate.HasValue)
            {
                var today = DateTime.Today;
                fromDate = new DateTime(today.Year, today.Month, 1);
                toDate = fromDate.Value.AddMonths(1).AddDays(-1);
            }

            var param = new Dictionary<string, object>
            {
                { "@DocType", "Sales" },
                { "@FYID", fyId },
                { "@FromDate", fromDate.HasValue ? fromDate.Value.ToString("yyyy-MM-dd 00:00:00") : DBNull.Value },
                { "@ToDate", toDate.HasValue ? toDate.Value.ToString("yyyy-MM-dd 23:59:59") : DBNull.Value },
                { "@PartyId", (customerId == 0 || customerId == null) ? DBNull.Value : customerId }
            };

            DataSet ds = await _dataService.GetAllDatasetAsync("SP_GetBillRegister_Filtered", param);
            DataTable register = ds != null && ds.Tables.Count > 1 ? ds.Tables[1] : new DataTable();

            var data = register.AsEnumerable()
                .GroupBy(r => new
                {
                    CustomerName = GetString(r, "PartyName", "CustomerName", "Customer"),
                    CustomerId = GetInt(r, "PartyID", "CustomerID", "PartyId")
                })
                .Select(g => new
                {
                    g.Key.CustomerId,
                    g.Key.CustomerName,
                    BillCount = g.Count(),
                    GrossAmount = g.Sum(r => GetDecimal(r, "GrossAmount", "TotalTaxableValue", "GrandTotal")),
                    DiscountAmount = g.Sum(r => GetDecimal(r, "TotalDiscount", "Discount")),
                    NetAmount = g.Sum(r => GetDecimal(r, "NetAmount", "GrandTotal")),
                    FirstSaleDate = g.Min(r => GetDate(r, "DocDate"))?.ToString("yyyy-MM-dd"),
                    LastSaleDate = g.Max(r => GetDate(r, "DocDate"))?.ToString("yyyy-MM-dd")
                })
                .OrderBy(r => r.CustomerName)
                .ToList();

            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> GetStockLedgerReport(DateTime? fromDate, DateTime? toDate, int? manufacturerId,string stockValueType)
        {
            //var param = new Dictionary<string, object>
            //{
            //    { "@FromDate", fromDate },
            //    { "@ToDate", toDate },
            //    { "@ManufacturerId", manufacturerId }
            //};
            object finalFromDate = fromDate.HasValue ? fromDate.Value.ToString("yyyy-MM-dd 00:00:00") : DBNull.Value;
            object finalToDate = toDate.HasValue ? toDate.Value.Date.ToString("yyyy-MM-dd 23:59:59") : DBNull.Value;

            // 2. Refine Manufacturer: Ensure an empty or 0 ID is sent as NULL
            object finalManId = (manufacturerId == 0 || manufacturerId == null) ? DBNull.Value : manufacturerId;

            var param = new Dictionary<string, object>
            {
                { "@FromDate", finalFromDate },
                { "@ToDate", finalToDate },
                { "@ManufacturerId", finalManId },
                { "@StockValueType",stockValueType }
            };
            DataTable dt = await _dataService.GetDataAsync("SP_GetStockAndSalesReport", param);

            var data = dt.AsEnumerable().Select(r => new
            {
                ManufacturerName = r.Field<string>("ManufacturerName"),
                ProductName = r.Field<string>("ProductName"),

                StockQty = r.Field<decimal?>("StockQty") ?? 0,
                CaseQty = r.Field<decimal?>("CaseQty") ?? 0,
                UnitQty = r.Field<decimal?>("UnitQty") ?? 0,
                StockValue = r.Field<decimal?>("StockValue") ?? 0,
                SaleQty = r.Field<decimal?>("SaleQty") ?? 0,
                SaleValue = r.Field<decimal?>("SaleValue") ?? 0
            });

            return Json(data);
        }

        private static bool HasColumn(DataRow row, string columnName)
        {
            return row.Table.Columns.Contains(columnName);
        }

        private static string GetString(DataRow row, params string[] columnNames)
        {
            foreach (string columnName in columnNames)
            {
                if (HasColumn(row, columnName) && row[columnName] != DBNull.Value)
                    return row[columnName]?.ToString() ?? "";
            }

            return "";
        }

        private static int GetInt(DataRow row, params string[] columnNames)
        {
            foreach (string columnName in columnNames)
            {
                if (HasColumn(row, columnName) && row[columnName] != DBNull.Value)
                    return Convert.ToInt32(row[columnName]);
            }

            return 0;
        }

        private static decimal GetDecimal(DataRow row, params string[] columnNames)
        {
            foreach (string columnName in columnNames)
            {
                if (HasColumn(row, columnName) && row[columnName] != DBNull.Value)
                    return Convert.ToDecimal(row[columnName]);
            }

            return 0;
        }

        private static DateTime? GetDate(DataRow row, params string[] columnNames)
        {
            foreach (string columnName in columnNames)
            {
                if (HasColumn(row, columnName) && row[columnName] != DBNull.Value)
                    return Convert.ToDateTime(row[columnName]);
            }

            return null;
        }

        public async Task<IActionResult> ExportStockLedgerExcel(DateTime? fromDate, DateTime? toDate, int? manufacturerId)
        {
            var param = new Dictionary<string, object>
            {
                { "@FromDate", fromDate },
                { "@ToDate", toDate },
                { "@ManufacturerId", manufacturerId }
            };

            DataTable dt = await _dataService.GetDataAsync("SP_GetStockAndSalesReport", param);

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add("StockReport");

                ws.Cell(1, 1).InsertTable(dt);

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);

                    return File(
                        stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        "StockLedgerReport.xlsx"
                    );
                }
            }
        }

        public async Task<IActionResult> ExportStockLedgerPDF(DateTime? fromDate, DateTime? toDate, int? manufacturerId)
        {
            var param = new Dictionary<string, object>
            {
                { "@FromDate", fromDate },
                { "@ToDate", toDate },
                { "@ManufacturerId", manufacturerId }
            };

            DataTable dt = await _dataService.GetDataAsync("SP_GetStockAndSalesReport", param);

            using (MemoryStream ms = new MemoryStream())
            {
                // Fix CS1729: Use PdfWriter.GetInstance instead of constructor
                var document = new iTextSharp.text.Document();
                var writer = iTextSharp.text.pdf.PdfWriter.GetInstance(document, ms);

                document.Open();

                var table = new iTextSharp.text.pdf.PdfPTable(dt.Columns.Count);

                foreach (DataColumn col in dt.Columns)
                    table.AddCell(col.ColumnName);

                foreach (DataRow row in dt.Rows)
                    foreach (var cell in row.ItemArray)
                        table.AddCell(cell?.ToString());

                document.Add(table);
                document.Close();

                return File(ms.ToArray(), "application/pdf", "StockLedgerReport.pdf");
            }
        }

    }
}
