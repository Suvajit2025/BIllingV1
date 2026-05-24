using ERPv1.HelperClass;
using ERPv1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Text.Json;

namespace ERPv1.Controllers
{
    [Authorize]
    public class BillingController : BaseController
    {
        private readonly DataService _dataService;

        public BillingController(DataService dataService)
        {
            _dataService = dataService;
        }
        public async Task<IActionResult> Index(string type = "Sales",DateTime? fromDate = null,DateTime? toDate = null,int? partyId = null)
        {
            try
            {
                // 🔹 Validate Doc Type
                if (type != "Sales" && type != "Purchase")
                    return BadRequest("Invalid document type.");

                // 🔹 UI Config
                ViewBag.DocType = type;
                ViewBag.DisplayName = type;
                ViewBag.Theme = type == "Sales" ? "success" : "warning";
                ViewBag.Icon = type == "Sales" ? "bi-receipt" : "bi-bag-check";

                // 🔹 Validate Financial Year from Session
                int? fySession = HttpContext.Session.GetInt32("FYID");

                if (!fySession.HasValue || fySession.Value == 0)
                {
                    // Optional: Redirect to Login if session expired
                    return RedirectToAction("Login", "Account");
                }

                int fyId = fySession.Value;

                // 🔹 Default Date Range (Current Month)
                if (!fromDate.HasValue && !toDate.HasValue)
                {
                    var today = DateTime.Today;
                    fromDate = new DateTime(today.Year, today.Month, 1);
                    toDate = fromDate.Value.AddMonths(1).AddDays(-1);
                }

                // 🔹 SP Parameters
                var param = new Dictionary<string, object>
                {
                    { "@DocType", type },
                    { "@FYID", fyId },
                    { "@FromDate", fromDate },
                    { "@ToDate", toDate },
                    { "@PartyId", partyId }
                };

                // 🔹 Call Stored Procedure
                DataSet ds = await _dataService
                    .GetAllDatasetAsync("SP_GetBillRegister_Filtered", param);

                // 🔹 Default Safe Values
                ViewBag.TotalCount = 0;
                ViewBag.TotalAmount = 0;
                ViewBag.Register = new DataTable();

                // 🔹 Validate Dataset Safely
                if (ds != null && ds.Tables.Count > 0)
                {
                    // First Table → Summary
                    if (ds.Tables[0].Rows.Count > 0)
                    {
                        ViewBag.TotalCount = ds.Tables[0].Rows[0]["TotalCount"] ?? 0;
                        ViewBag.TotalAmount = ds.Tables[0].Rows[0]["TotalAmount"] ?? 0;
                    }

                    // Second Table → Register Data
                    if (ds.Tables.Count > 1)
                    {
                        ViewBag.Register = ds.Tables[1];
                    }
                }

                // 🔹 Filters Back to View
                ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
                ViewBag.SelectedParty = partyId;

                return View();
            }
            catch (Exception ex)
            {
                // 🔥 Log this properly in real app
                // Example: _logger.LogError(ex, "Billing Index Error");

                return StatusCode(500, "An error occurred while loading Billing Register.");
            }
        }

        public IActionResult Create(string type = "Sales")
        {
            if (type != "Sales" && type != "Purchase")
                return BadRequest();

            ViewBag.DocType = type;
            ViewBag.Title = type == "Sales" ? "Sales Billing" : "Purchase Billing";
            ViewBag.Theme = type == "Sales" ? "success" : "warning";
            ViewBag.ThemeColor = type == "Sales" ? "#198754" : "#ffc107";
            ViewBag.Icon = type == "Sales" ? "bi-receipt" : "bi-bag-check";

            return PartialView("_BillingForm", new InvoiceHeader
            {
                DocType = type,
                DocDate = DateTime.Today
            });
        }

        [HttpGet]
        public IActionResult GetBillingForm(string type)
        {
            if (type != "Sales" && type != "Purchase")
                return BadRequest();

            ViewBag.DocType = type;
            ViewBag.Title = type == "Sales" ? "Sales Billing" : "Purchase Billing";
            ViewBag.Theme = type == "Sales" ? "success" : "warning";
            ViewBag.ThemeColor = type == "Sales" ? "#198754" : "#ffc107";
            ViewBag.Icon = type == "Sales" ? "bi-receipt" : "bi-bag-check";

            // 3. Initialize the Model
            var model = new InvoiceHeader
            {
                DocType = type,
                DocDate = DateTime.Now,
                PlaceOfSupply = "West Bengal",
                // If it's an Invoice, you might want to fetch the next Auto-Number here
            };

            // Return PartialView so only the form HTML is sent back
            return PartialView("_BillingForm", model);
        }

        [HttpGet]
        public async Task<IActionResult> GetBillingFormForEdit(int id)
        {
            InvoiceHeader header = null;

            var param = new Dictionary<string, object>
            {
                { "@HeaderID", id }
            };

            DataSet ds = await _dataService.GetAllDatasetAsync("SP_GetInvoiceForEdit", param);

            if (ds == null || ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
                return NotFound();

            /* ===============================
               1️⃣ MAP HEADER (Table 0)
            =============================== */

            DataRow h = ds.Tables[0].Rows[0];

            header = new InvoiceHeader
            {
                HeaderID = Convert.ToInt32(h["HeaderID"]),
                DocType = h["DocType"].ToString(),
                DocNo = h["DocNo"].ToString(),
                RefNo = h["RefNo"] == DBNull.Value? null: h["RefNo"].ToString(),
                DocDate = Convert.ToDateTime(h["DocDate"]),
                CustomerID = Convert.ToInt32(h["CustomerID"]),
                CustomerName = h["CustomerName"].ToString(),
                TotalTaxableValue = Convert.ToDecimal(h["TotalTaxableValue"]),
                RefDate = h["RefDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(h["RefDate"]),
                TotalDiscount = h["TotalDiscount"] == DBNull.Value ? 0 : Convert.ToDecimal(h["TotalDiscount"]),
                TotalGST = h["TotalGST"] == DBNull.Value ? 0 : Convert.ToDecimal(h["TotalGST"]),
                GrandTotal = h["GrandTotal"] == DBNull.Value ? 0 : Convert.ToDecimal(h["GrandTotal"]),
                RoundingOff = h["RoundingOff"] == DBNull.Value ? 0 : Convert.ToDecimal(h["RoundingOff"]),
                InvoiceItems = new List<InvoiceDetail>()
            };

            /* ===============================
               2️⃣ MAP DETAILS (Table 1)
            =============================== */

            foreach (DataRow d in ds.Tables[1].Rows)
            {
                header.InvoiceItems.Add(new InvoiceDetail
                {
                    DetailID = Convert.ToInt32(d["DetailID"]),
                    HeaderID = Convert.ToInt32(d["HeaderID"]),
                    ProductID = Convert.ToInt32(d["ProductID"]),
                    ProductName = d["ProductName"]?.ToString(),

                    primaryQty = d["PrimaryQty"] == DBNull.Value ? 0 : Convert.ToDecimal(d["PrimaryQty"]),
                    secondaryQty = d["SecondaryQty"] == DBNull.Value ? 0 : Convert.ToDecimal(d["SecondaryQty"]),
                    unitId = Convert.ToInt32(d["PrimaryUnitID"]),     // 🔥 REQUIRED
                    secUnitId = d["SecondaryUnitID"] == DBNull.Value
                        ? (int?)null
                        : Convert.ToInt32(d["SecondaryUnitID"]),
                    primaryUnitName = d["PrimaryUnitName"]?.ToString(),
                    secondaryUnitName = d["SecondaryUnitName"]?.ToString(),

                    Unit = d["ActiveUnit"]?.ToString(),
                    conversion = d["Conversion"] == DBNull.Value ? 1 : Convert.ToDecimal(d["Conversion"]),

                    freeQty = d["FreeQty"] == DBNull.Value ? 0 : Convert.ToDecimal(d["FreeQty"]),

                    mRP = d["MRP"] == DBNull.Value ? 0 : Convert.ToDecimal(d["MRP"]),
                    purchaseRate = d["PurchaseRate"] == DBNull.Value ? 0 : Convert.ToDecimal(d["PurchaseRate"]),
                    saleRate = d["SaleRate"] == DBNull.Value ? 0 : Convert.ToDecimal(d["SaleRate"]),
                    Rate = d["ActualRate"] == DBNull.Value ? 0 : Convert.ToDecimal(d["ActualRate"]),

                    GSTPercentage = d["GSTPercentage"] == DBNull.Value ? 0 : Convert.ToDecimal(d["GSTPercentage"]),
                    discount = d["Discount"] == DBNull.Value ? 0 : Convert.ToDecimal(d["Discount"]),
                    netAmount = d["NetAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(d["NetAmount"]),
                    lineTotal = d["LineTotal"] == DBNull.Value ? 0 : Convert.ToDecimal(d["LineTotal"])
                });
            }

            /* ===============================
               3️⃣ VIEWBAG
            =============================== */

            ViewBag.DocType = header.DocType;
            ViewBag.Title = header.DocType == "Sales" ? "Sales Billing" : "Purchase Billing";
            ViewBag.Theme = header.DocType == "Sales" ? "success" : "warning";
            ViewBag.ThemeColor = header.DocType == "Sales" ? "#198754" : "#ffc107";
            ViewBag.Icon = header.DocType == "Sales" ? "bi-receipt" : "bi-bag-check";

            return PartialView("_BillingForm", header);
        }
        // ✅ 1. Search Customer (Remote Search for Select2)
        [HttpGet]
        public async Task<JsonResult> SearchCustomer(string term ,string userType)
        {
            var parameters = new Dictionary<string, object> { { "@SearchTerm", term ?? "" },{ "@UserType", userType } };

            // Calling your DataService GetDataTable method
            DataTable dt = await _dataService.GetDataAsync("SP_Get_Customer_Search", parameters);

            var results = new List<object>();
            foreach (DataRow dr in dt.Rows)
            {
                results.Add(new
                {
                    id = dr["id"],
                    text = dr["text"].ToString(),
                    state = dr["state"].ToString() // Passed to JS for POS auto-fill
                });
            }

            return Json(results);
        }

        // ✅ 2. Search Product (Remote Search for Table Rows)
        [HttpGet]
        public async Task<JsonResult> SearchItems(string term)
        {
            var parameters = new Dictionary<string, object> { { "@SearchTerm", term ?? "" } };
            DataTable dt = await _dataService.GetDataAsync("SP_GetProductsForBilling", parameters);

            var list = new List<object>();
            foreach (DataRow dr in dt.Rows)
            {
                list.Add(new
                {
                    id = dr.Field<int>("id"),
                    text = dr.Field<string>("text"),

                    saleRate = dr.Field<decimal?>("saleRate") ?? 0m,
                    purchaseRate = dr.Field<decimal?>("purchaseRate") ?? 0m,
                    gstPer = dr.Field<decimal?>("gst") ?? 0m,
                    mrp = dr.Field<decimal?>("mrp") ?? 0m,

                    unit = dr.Field<string>("unit") ?? "Nos",
                    secUnit = dr.Field<string>("secUnit") ?? "-",

                    unitId = dr.Field<int?>("unitId") ?? 0,
                    secUnitId = dr.Field<int?>("secUnitId") ?? 0,

                    conv = dr.Field<decimal?>("conv") ?? 1m,
                    currentStock = dr.Field<decimal?>("currentStock") ?? 0m,
                    currentSecondaryStock = dr.Field<decimal?>("currentSecondaryStock") ?? 0m,

                    reorder = dr.Field<decimal?>("Reorder") ?? 0m
                });
            }
            return Json(list);
        } 
        [HttpPost]
        public async Task<IActionResult> CreateParty(string name, string mobile, string userType)
        {
            // 1️⃣ Validate only name
            if (string.IsNullOrWhiteSpace(name))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Name is required"
                });
            }

            // 2️⃣ Normalize input
            name = name.Trim();
            mobile = string.IsNullOrWhiteSpace(mobile) ? null : mobile.Trim();
            userType = string.IsNullOrWhiteSpace(userType) ? "Customer" : userType.Trim();

            // 3️⃣ Prepare parameters
            var parameters = new Dictionary<string, object>
            {
                { "@CustomerName", name },
                { "@Mobile", mobile ?? "" },     // ✅ mobile optional
                { "@UserType", userType }
            };

            // 4️⃣ Call stored procedure
            DataTable dt = await _dataService.GetDataAsync(
                "SP_Save_Supplier_Customer",
                parameters
            );

            // 5️⃣ Validate SP response
            if (dt == null || dt.Rows.Count == 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Unable to create party"
                });
            }

            // 6️⃣ Extract result
            int partyId = Convert.ToInt32(dt.Rows[0]["id"]);
            string partyName = dt.Rows[0]["text"].ToString();

            // 7️⃣ Return POS-friendly response
            return Json(new
            {
                success = true,
                id = partyId,
                text = partyName
            });
        }
        
        [HttpPost]
        public async Task<IActionResult> SaveInvoice([FromBody] SaveInvoiceRequest req)
        {
            try
            {
                /* =========================================================
                   1️⃣ BASIC VALIDATION
                ========================================================= */
                if (req == null || req.Header == null || req.Details == null || req.Details.Count == 0)
                    return BadRequest(new { success = false, message = "Invalid invoice data." });

                int fyId = HttpContext.Session.GetInt32("FYID") ?? 0;
                if (fyId == 0)
                    return Unauthorized(new { success = false, message = "Financial Year not found in session." });

                string createdBy = User.Identity?.Name ?? "SYSTEM";

                string docPrefix = req.Header.DocType == "Purchase"? HttpContext.Session.GetString("Prefix_PUR"): HttpContext.Session.GetString("Prefix_INV");

                if (string.IsNullOrEmpty(docPrefix))
                    return BadRequest(new { success = false, message = "Document prefix not configured." });

                /* =========================================================
                   2️⃣ SERVER SIDE STOCK VALIDATION (FOR SALES ONLY)
                ========================================================= */
                if (req.Header.DocType == "Sales")
                {
                    var originalSalesQtyByProduct = new Dictionary<int, decimal>();

                    if (req.Header.HeaderID > 0)
                    {
                        var editParams = new Dictionary<string, object>
                        {
                            { "@HeaderID", req.Header.HeaderID }
                        };

                        DataSet existingInvoice = await _dataService.GetAllDatasetAsync("SP_GetInvoiceForEdit", editParams);

                        if (existingInvoice != null && existingInvoice.Tables.Count > 1)
                        {
                            foreach (DataRow row in existingInvoice.Tables[1].Rows)
                            {
                                int productId = Convert.ToInt32(row["ProductID"]);
                                decimal secondaryQty = row["SecondaryQty"] == DBNull.Value ? 0m : Convert.ToDecimal(row["SecondaryQty"]);
                                decimal freeQty = row["FreeQty"] == DBNull.Value ? 0m : Convert.ToDecimal(row["FreeQty"]);

                                originalSalesQtyByProduct[productId] =
                                    originalSalesQtyByProduct.GetValueOrDefault(productId) + secondaryQty + freeQty;
                            }
                        }
                    }

                    var requestedSalesQtyByProduct = req.Details
                        .GroupBy(x => x.ProductID)
                        .Select(g => new
                        {
                            ProductID = g.Key,
                            ProductName = g.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.ProductName))?.ProductName,
                            SalesQty = g.Sum(x => x.SecondaryQty + x.FreeQty)
                        });

                    foreach (var item in requestedSalesQtyByProduct)
                    {
                        var stockParams = new Dictionary<string, object>
                        {
                            { "@ProductID", item.ProductID },
                            { "@FYID", fyId },
                        };

                        DataTable stockDt = await _dataService.GetDataAsync("SP_GetCurrentStockForProduct", stockParams);

                        if (stockDt.Rows.Count == 0)
                            return BadRequest(new { success = false, message = "Stock record missing." });

                        decimal currentStock = stockDt.Columns.Contains("CurrentSecondaryStock")
                            ? Convert.ToDecimal(stockDt.Rows[0]["CurrentSecondaryStock"])
                            : Convert.ToDecimal(stockDt.Rows[0]["CurrentStock"]);

                        decimal availableStock = currentStock + originalSalesQtyByProduct.GetValueOrDefault(item.ProductID);

                        if (item.SalesQty > availableStock)
                        {
                            string productName = string.IsNullOrWhiteSpace(item.ProductName)
                                ? $"Product ID {item.ProductID}"
                                : item.ProductName;

                            return BadRequest(new
                            {
                                success = false,
                                message = $"Insufficient stock for {productName}. Available: {availableStock}, required: {item.SalesQty}."
                            });
                        }
                    }
                }

                /* =========================================================
                   3️⃣ CALCULATE TOTALS (SERVER SAFE)
                ========================================================= */
                decimal subTaxable = req.Details.Sum(x => x.NetAmount);
                decimal totalGST = req.Details.Sum(x => x.CGSTAmount + x.SGSTAmount + x.IGSTAmount);

                decimal overallDiscAmt = req.Header.DiscountMode == "PER"
                    ? subTaxable * (req.Header.DiscountValue / 100m)
                    : req.Header.DiscountValue;

                decimal netBeforeRound = (subTaxable - overallDiscAmt) + totalGST;
                decimal rounded = Math.Round(netBeforeRound, 0, MidpointRounding.AwayFromZero);
                decimal roundOff = rounded - netBeforeRound;

                /* =========================================================
                   4️⃣ PREPARE JSON FOR STORED PROCEDURE
                ========================================================= */
                string itemDetailsJson = System.Text.Json.JsonSerializer.Serialize(
                    req.Details.Select(x => new
                    {
                        x.ProductID,
                        x.ActiveUnit,
                        x.Conversion,
                        x.PrimaryQty,
                        x.PrimaryUnit,
                        x.SecondaryQty,
                        x.SecondaryUnit,
                        x.FreeQty,
                        x.TotalQty,
                        x.MRP,
                        x.ActualRate,
                        x.PurchaseRate,
                        x.SaleRate,
                        Discount = x.Discount,
                        x.GSTPercentage,
                        x.CGSTAmount,
                        x.SGSTAmount,
                        x.IGSTAmount,
                        x.NetAmount,
                        x.LineTotal
                    })
                );

                /* =========================================================
                   5️⃣ CALL STORED PROCEDURE
                   SP MUST RETURN:
                   SELECT SCOPE_IDENTITY() AS InvoiceID
                ========================================================= */
                var parameters = new Dictionary<string, object>
                {
                    { "@HeaderID",req.Header.HeaderID },
                    { "@FYID", fyId },
                    { "@DocType", req.Header.DocType },
                    { "@RefNo", req.Header.RefNo },
                    { "@RefDate", req.Header.RefDate },
                    { "@DocPrefix", docPrefix },
                    { "@DocDate", DateTime.Now },
                    { "@CustomerID", req.Header.CustomerID ?? 0 },
                    { "@TotalTaxableValue", subTaxable - overallDiscAmt },
                    { "@TotalGST", totalGST },
                    { "@GrandTotal", rounded },
                    { "@TotalDiscount", overallDiscAmt },
                    { "@RoundingOff", roundOff },
                    { "@NetAmount", netBeforeRound }, 
                    { "@CreatedBy", createdBy },
                    { "@ItemDetailsJson", itemDetailsJson }
                };  

                DataTable dt = await _dataService.GetDataAsync("SP_Save_ERP_Transaction", parameters);

                if (dt.Rows.Count == 0)
                    return BadRequest(new { success = false, message = "Invoice save failed." });

                int invoiceId = Convert.ToInt32(dt.Rows[0]["InvoiceID"]);

                /* =========================================================
                   6️⃣ RETURN RESPONSE
                ========================================================= */
                string? printUrl = null;

                if (req.Header.DocType != "Purchase")
                {
                    printUrl = Url.Action("PrintInvoice", "Billing", new { id = invoiceId });
                }

                return Ok(new
                {
                    success = true,
                    invoiceId,
                    printUrl
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
        [HttpPost]
        public IActionResult AfterPurchaseSave(int id)
        {
            if (id <= 0) return BadRequest(new { success = false, message = "Invalid id." });

            // TODO: stock update / GRN finalize / audit etc.
            return Ok(new { success = true });
        }

        public async Task<IActionResult> PrintInvoice(int id)
        {
            if (id <= 0)
                return NotFound("Invalid invoice ID.");

            var parameters = new Dictionary<string, object>
            {
                { "@InvoiceID", id }
            };

            DataSet ds = await _dataService.GetAllDatasetAsync("SP_GetInvoiceForPrint", parameters);

            if (ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
                return NotFound("Invoice not found.");

            var headerRow = ds.Tables[0].Rows[0];

            var model = new InvoicePrintVM
            {
                InvoiceID = id,
                BillNo = headerRow["DocNo"].ToString(),
                DocDate = Convert.ToDateTime(headerRow["DocDate"]),
                RefDate = headerRow["RefDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(headerRow["RefDate"]),
                CustomerName = headerRow["CustomerName"].ToString(),
                TotalDiscount = ds.Tables[0].Columns.Contains("TotalDiscount") && headerRow["TotalDiscount"] != DBNull.Value ? Convert.ToDecimal(headerRow["TotalDiscount"]) : 0,
                RoundingOff = ds.Tables[0].Columns.Contains("RoundingOff") && headerRow["RoundingOff"] != DBNull.Value ? Convert.ToDecimal(headerRow["RoundingOff"]) : 0,
                GrandTotal = Convert.ToDecimal(headerRow["GrandTotal"]),
                Items = new List<InvoicePrintItemVM>()
            };

            foreach (DataRow row in ds.Tables[1].Rows)
            {
                model.Items.Add(new InvoicePrintItemVM
                {
                    SN = row["SN"] == DBNull.Value ? 0 : Convert.ToInt32(row["SN"]),
                    ProductName = row["ProductName"]?.ToString() ?? "",

                    PrimaryQty = row["PrimaryQty"] == DBNull.Value ? 0 : Convert.ToDecimal(row["PrimaryQty"]),
                    SecondaryQty = row["SecondaryQty"] == DBNull.Value ? 0 : Convert.ToDecimal(row["SecondaryQty"]),
                    PrimaryQtyWithUnit = ds.Tables[1].Columns.Contains("PrimaryQtyWithUnit") ? row["PrimaryQtyWithUnit"]?.ToString() ?? "" : "",
                    SecondaryQtyWithUnit = ds.Tables[1].Columns.Contains("SecondaryQtyWithUnit") ? row["SecondaryQtyWithUnit"]?.ToString() ?? "" : "",
                    FreeQty = row["FreeQty"] == DBNull.Value ? 0 : Convert.ToDecimal(row["FreeQty"]),

                    MRP = row["MRP"] == DBNull.Value ? 0 : Convert.ToDecimal(row["MRP"]),
                    Rate = row["Rate"] == DBNull.Value ? 0 : Convert.ToDecimal(row["Rate"]),
                    Amount = row["Amount"] == DBNull.Value ? 0 : Convert.ToDecimal(row["Amount"])
                });
            }

            return View("PrintInvoiceHalf", model);
        }
        [HttpGet]
        public async Task<IActionResult> PrintInvoiceHalf(int id)
        {
            if (id <= 0)
                return Content("Invalid Invoice ID.");

            var parameters = new Dictionary<string, object>
            {
                { "@InvoiceID", id }
            };

           DataSet ds = await _dataService.GetAllDatasetAsync("SP_GetInvoiceForPrint", parameters);

            if (ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
                return NotFound("Invoice not found.");

            var headerRow = ds.Tables[0].Rows[0];

            var model = new InvoicePrintVM
            {
                InvoiceID = id,
                BillNo = headerRow["DocNo"].ToString(),
                DocDate = Convert.ToDateTime(headerRow["DocDate"]),
                RefDate = headerRow["RefDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(headerRow["RefDate"]),
                CustomerName = headerRow["CustomerName"].ToString(),
                TotalDiscount = ds.Tables[0].Columns.Contains("TotalDiscount") && headerRow["TotalDiscount"] != DBNull.Value ? Convert.ToDecimal(headerRow["TotalDiscount"]) : 0,
                RoundingOff = ds.Tables[0].Columns.Contains("RoundingOff") && headerRow["RoundingOff"] != DBNull.Value ? Convert.ToDecimal(headerRow["RoundingOff"]) : 0,
                GrandTotal = Convert.ToDecimal(headerRow["GrandTotal"]),
                Items = new List<InvoicePrintItemVM>()
            };

            foreach (DataRow row in ds.Tables[1].Rows)
            {
                model.Items.Add(new InvoicePrintItemVM
                {
                    SN = row["SN"] == DBNull.Value ? 0 : Convert.ToInt32(row["SN"]),
                    ProductName = row["ProductName"]?.ToString() ?? "",

                    PrimaryQty = row["PrimaryQty"] == DBNull.Value ? 0 : Convert.ToDecimal(row["PrimaryQty"]),
                    SecondaryQty = row["SecondaryQty"] == DBNull.Value ? 0 : Convert.ToDecimal(row["SecondaryQty"]),
                    PrimaryQtyWithUnit = ds.Tables[1].Columns.Contains("PrimaryQtyWithUnit") ? row["PrimaryQtyWithUnit"]?.ToString() ?? "" : "",
                    SecondaryQtyWithUnit = ds.Tables[1].Columns.Contains("SecondaryQtyWithUnit") ? row["SecondaryQtyWithUnit"]?.ToString() ?? "" : "",
                    FreeQty = row["FreeQty"] == DBNull.Value ? 0 : Convert.ToDecimal(row["FreeQty"]),

                    MRP = row["MRP"] == DBNull.Value ? 0 : Convert.ToDecimal(row["MRP"]),
                    Rate = row["Rate"] == DBNull.Value ? 0 : Convert.ToDecimal(row["Rate"]),
                    Amount = row["Amount"] == DBNull.Value ? 0 : Convert.ToDecimal(row["Amount"])
                });
            }


            return View("PrintInvoiceHalf", model); // IMPORTANT: Layout = null inside view
        }
        [HttpPost]
        public async Task<IActionResult> DeleteBill(int id)
        {
            try
            {
                if (id <= 0)
                    return Json(new { success = false, message = "Invalid invoice ID." });

                int? fyId = HttpContext.Session.GetInt32("FYID");
                if (!fyId.HasValue || fyId == 0)
                    return Json(new { success = false, message = "Session expired." });

                var param = new Dictionary<string, object>
                {
                    { "@HeaderID", id },
                    { "@FYID", fyId }
                };

                await _dataService.AddAsync("SP_Delete_ERP_Transaction", param);

                return Json(new { success = true, message = "Invoice deleted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error deleting invoice." });
            }
        }

    }
}
