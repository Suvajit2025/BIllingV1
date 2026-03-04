using ERPv1.HelperClass;
using ERPv1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;

namespace ERPv1.Controllers
{
    [Authorize]
    public class CustomerController : BaseController
    {
        private readonly DataService _dataService;
        private readonly DapperDataService _dapperDataService;

        public CustomerController(DataService dataService, DapperDataService dapperDataService)
        {
            _dataService = dataService;
            _dapperDataService = dapperDataService;
        }
        // ✅ List View
        public async Task<IActionResult> Index(string type = "Customer")
        {
            ViewBag.UserName = User.Identity?.Name;
            ViewBag.FullName = User.Claims.FirstOrDefault(c => c.Type == "FullName")?.Value;
            // Fetch all products to show in the responsive table
            var parameters = new Dictionary<string, object>
            {
                { "@CustomerID", 0 },
                { "@FilterType", type } // Your SP should filter by this string
            };
             
            DataTable dt = await _dataService.GetDataAsync("SP_Get_Customer", parameters);
            ViewBag.CustomerList = dt;
            ViewBag.ActiveType = type;
            return View();

        }
        [HttpGet]
        public async Task<JsonResult> GetNextCode(string type)
        {
            var parameters = new Dictionary<string, object> { { "@UserType", type } };
            DataTable dt = await _dataService.GetDataAsync("SP_GetNextCode", parameters);

            string code = dt.Rows.Count > 0 ? dt.Rows[0][0].ToString() : "";
            return Json(new { nextCode = code });
        }
        // ✅ Get Single for Edit (AJAX)
        [HttpGet]
        public async Task<JsonResult> GetCustomer(int id, string type)
        {
            var parameters = new Dictionary<string, object>
            {
                { "@CustomerID", id },
                { "@FilterType", type }   // Customer / Supplier / Manufacturer
            };

            DataTable dt = await _dataService.GetDataAsync("SP_Get_Customer", parameters);

            if (dt.Rows.Count == 0)
                return Json(null);

            DataRow row = dt.Rows[0];

            return Json(new
            {
                customerID = Convert.ToInt32(row["CustomerID"]),
                customerCode = row["CustomerCode"]?.ToString(),
                customerName = row["CustomerName"]?.ToString(),

                mobile = row["Mobile"]?.ToString(),
                email = row["Email"]?.ToString(),
                gstin = row["GSTIN"]?.ToString(),

                state = row["State"]?.ToString(),
                stateCode = row["StateCode"]?.ToString(),
                city = row["City"]?.ToString(),
                pin = row["PIN"]?.ToString(),

                billingAddress = row["BillingAddress"]?.ToString(),
                shippingAddress = row["ShippingAddress"]?.ToString(),

                discount = row["Discount"] != DBNull.Value
                    ? Convert.ToDecimal(row["Discount"])
                    : 0,

                openingBalance = row["OpeningBalance"] != DBNull.Value
                    ? Convert.ToDecimal(row["OpeningBalance"])
                    : 0,

                isActive = Convert.ToBoolean(row["IsActive"]),
                userType = row["UserType"]?.ToString()
            });
        }


        // ✅ Save / Update
        [HttpPost]
        public async Task<IActionResult> SaveCustomer(CustomerDTO model)
        {
            var parameters = new Dictionary<string, object>
            {
                { "@CustomerID", model.CustomerID },
                {"@CustomerCode",model.CustomerCode },
                { "@CustomerName", model.CustomerName },
                {"@Email",model.Email },
                { "@Mobile", model.Mobile ?? "" },
                { "@GSTIN", model.GSTIN ?? "" },
                { "@State", model.State },
                { "@StateCode", model.StateCode },
                { "@PIN",model.PIN },
                { "@BillingAddress", model.BillingAddress ?? "" },
                { "@ShippingAddress", model.ShippingAddress ?? "" },
                { "@City", model.City ?? "" },
                { "@Discount",model.Discount },
                { "@OpeningBalance", model.OpeningBalance },
                { "@UserType", model.UserType }
            };

            await _dataService.AddAsync("SP_SaveCustomer", parameters);
            TempData["Success"] = $"{model.UserType} saved successfully!";

            // ✅ Redirect back to the specific list the user was viewing
            return RedirectToAction("Index", new { type = model.UserType });
        }

        [HttpPost]
        public async Task<JsonResult> DeleteCustomer(int id)
        {
            try
            {
                // We use the same 'Universal' DataService approach
                var parameters = new Dictionary<string, object> { { "@CustomerID", id } };

                // Execute the delete (Soft Delete logic inside the SP)
                await _dataService.DeleteAsync("SP_Delete_Customer", parameters);

                return Json(new { success = true, message = "Contact has been deactivated successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
    }
}
