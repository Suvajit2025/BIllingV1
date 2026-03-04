using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ERPv1.Models;
using ERPv1.HelperClass;
using System.Data;


namespace ERPv1.Controllers
{
    [Authorize]
    public class ProductController : BaseController
    {
        private readonly DataService _dataService;

        public ProductController(DataService dataService)
        {
            _dataService = dataService;
        }

        // ✅ Updated Action to support Goods and Services
        public async Task<IActionResult> Index(string type = "Goods")
        {
            ViewBag.UserName = User.Identity?.Name;
            ViewBag.FullName = User.Claims.FirstOrDefault(c => c.Type == "FullName")?.Value;
            ViewBag.ActiveType = type; // "Goods" or "Service"

            // 1. Fetch Product List filtered by Type
            var parameters = new Dictionary<string, object>
            {
                { "@ProductID", 0 },
                { "@ItemType", type } // Your SP should handle this filter
            };
            DataTable dt = await _dataService.GetDataAsync("SP_Get_Product", parameters);
            ViewBag.ProductList = dt;

            // 2. Fetch Units (Services might use 'Hours' or 'Days', Goods use 'Pcs', 'Kg')
            DataTable dtUnits = await _dataService.GetDataAsync("SP_Get_Unit", new Dictionary<string, object>());
            ViewBag.UnitList = dtUnits;

            var parameter = new Dictionary<string, object>
            {
                { "@CustomerID", 0 },
                { "@FilterType", "Manufacturer" } // Your SP should filter by this string
            };

            DataTable dtmanu = await _dataService.GetDataAsync("SP_Get_Customer", parameter);
            ViewBag.CustomerList = dtmanu;

            return View();
        }

        // ✅ Dynamic Auto-ID based on Type
        [HttpGet]
        public async Task<JsonResult> GetNextCode(string itemType)
        {
            var parameters = new Dictionary<string, object> { { "@ItemType", itemType } };
            DataTable dt = await _dataService.GetDataAsync("SP_GetNextProductCode", parameters);

            string code = dt.Rows.Count > 0 ? dt.Rows[0][0].ToString() : "ERR";
            return Json(new { nextCode = code });
        }

        // ✅ Action to Save or Update
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveProduct(ProductDTO model)
        {
            if (!ModelState.IsValid)
            {
                await ReloadProductList(model.ItemType);
                return View("Index", model);
            }

            model.CreatedBy = User.Identity?.Name ?? "Admin";

            // Normalize strings
            model.ProductName = Clean(model.ProductName?.Trim());
            model.ProductCode = Clean(model.ProductCode?.Trim());
            model.ShortCutKey = Clean(model.ShortCutKey?.Trim());
            model.PartNo = Clean(model.PartNo);
            model.HSNCode = Clean(model.HSNCode);

            string Clean(string val)
            {
                if (string.IsNullOrWhiteSpace(val))
                    return null;

                val = val.Trim();

                if (val == "[object Object]")
                    return null;

                return val;
            }
            if (string.IsNullOrWhiteSpace(model.ProductName))
            {
              
                ModelState.AddModelError("", "Product name cannot be empty.");
                await ReloadProductList(model.ItemType);
                return View("Index", model);
            }
            if (model.PrimaryUnitId <= 0)
            {
                ModelState.AddModelError("", "Primary Unit is required.");
                await ReloadProductList(model.ItemType);
                return View("Index", model);
            }

            var parameters = new Dictionary<string, object>
            {
                { "@ProductID", model.ProductID },
                { "@ProductName", model.ProductName },
                { "@ProductCode", model.ProductCode },
                { "@ShortCutKey", (object?)model.ShortCutKey ?? DBNull.Value },
                { "@PartNo", (object?)model.PartNo ?? DBNull.Value },
                { "@HSNCode", (object?)model.HSNCode ?? DBNull.Value },
                { "@ItemType", model.ItemType },
                { "@PrimaryUnitId", model.PrimaryUnitId },
                { "@SecondaryUnitId", model.SecondaryUnitId > 0 ? model.SecondaryUnitId : DBNull.Value },
                { "@ConversionFactor", model.ConversionFactor },
                { "@SaleRate", model.SaleRate },
                { "@PurchaseRate", model.PurchaseRate },
                { "@MRP",model.MRP },
                { "@ManufacturerId", model.ManufacturerId },
                { "@Reorder", model.reorderstock },
                { "@CreatedBy", model.CreatedBy }
            };

            await _dataService.AddAsync("SP_SaveProduct", parameters);

            TempData["Success"] = "Product saved successfully!";
            return RedirectToAction("Index", new { type = model.ItemType });
        }



        [HttpGet]
        public async Task<JsonResult> GetProduct(int id,string itemType)
        {
            var parameters = new Dictionary<string, object>
            {
                { "@ProductID", id },
                {"@ItemType",itemType }
            };

            DataTable dt = await _dataService.GetDataAsync("SP_Get_Product", parameters);

            if (dt.Rows.Count == 0)
                return Json(null);

            DataRow row = dt.Rows[0];

            return Json(new
            {
                productID = row["ProductID"],
                productName = row["ProductName"],
                productCode = row["ProductCode"],
                shortCutKey = row["ShortCutKey"],
                partNo = row["PartNo"],
                hsnCode = row["HSNCode"],
                itemType = row["ItemType"],

                manufacturerId = row["ManufacturerId"],

                // 🔑 IDs – NOT names
                primaryUnitId = row["PrimaryUnitId"],
                secondaryUnitId = row["SecondaryUnitId"],

                conversionFactor = row["ConversionFactor"],
                saleRate = row["SaleRate"],
                purchaseRate = row["PurchaseRate"],
                mrp = row["MRP"],

                reorderstock = row["ReorderLevel"],
                isActive = row["IsActive"]
            });
        }


        [HttpPost]
        public async Task<JsonResult> DeleteProduct(int id)
        {
            try
            {
                var parameters = new Dictionary<string, object> { { "@ProductID", id } };
                await _dataService.DeleteAsync("SP_Delete_Product", parameters);

                return Json(new { success = true, message = "Item deleted successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        private async Task ReloadProductList(string type)
        {
            ViewBag.ActiveType = type;

            // Product list
            ViewBag.ProductList = await _dataService.GetDataAsync(
                "SP_Get_Product",
                new Dictionary<string, object>
                {
            { "@ProductID", 0 },
            { "@ItemType", type }
                }
            );

            // Unit list
            ViewBag.UnitList = await _dataService.GetDataAsync(
                "SP_Get_Unit",
                new Dictionary<string, object>()
            );

            // Manufacturer list
            ViewBag.CustomerList = await _dataService.GetDataAsync(
                "SP_Get_Customer",
                new Dictionary<string, object>
                {
            { "@CustomerID", 0 },
            { "@FilterType", "Manufacturer" }
                }
            );
        }

    }
}