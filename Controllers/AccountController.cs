using ERPv1.HelperClass;
using ERPv1.Helpers;
using ERPv1.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Security.Claims;

namespace ERPv1.Controllers
{
    public class AccountController : Controller
    {
        private readonly DataService _dataService; // Your ADO.NET Logic

        public AccountController(DataService dataService)
        {
            _dataService = dataService;
        }
        public IActionResult Index()
        {
            return View();
        } 
        [HttpGet]
        public IActionResult Login()
        {
            // 1. Fetch Configuration from your new Helper
            var config = ConfigHelper.GetAppConfig();

            if (config == null || config.FinancialYears == null)
            {
                ViewBag.Error = "System configuration file (Subscription.json) is missing or corrupt.";
                return View(new LoginDTO());
            }

            // 2. Pass the list to the dropdown, sorted so Active Year is first
            ViewBag.FinancialYears = config.FinancialYears
                                           .OrderByDescending(x => x.IsActive)
                                           .ToList();

            return View(new LoginDTO());
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginDTO model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.FinancialYears = ConfigHelper.GetFinancialYears();
                return View(model);
            }

            var parameters = new Dictionary<string, object>
            {
                { "@UserName", model.Username },
                { "@Password", model.Password }
            };

            // 1. Validate user via Stored Procedure
            var userTable = await _dataService.GetDataAsync("SP_Validate_UserLogin", parameters);

            if (userTable != null && userTable.Rows.Count > 0)
            {
                var userRow = userTable.Rows[0];

                // --- A. SET CLAIMS (AUTHENTICATION) ---
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, userRow["Username"].ToString()),
                    new Claim(ClaimTypes.Role, userRow["Role"]?.ToString() ?? "User"),
                    new Claim("FullName", userRow["FullName"]?.ToString() ?? userRow["Username"].ToString()) 
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(2) // Cookie life
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                // --- B. SET SESSION (ERP CONTEXT) ---
                // Load the config to get Financial Year and Prefix details
                var config = ConfigHelper.GetAppConfig();
                var selectedFY = config.FinancialYears.FirstOrDefault(x => x.FYID == model.SelectedFYID);

                if (selectedFY != null)
                {
                    // Mandatory ERP Session Details
                    HttpContext.Session.SetInt32("FYID", selectedFY.FYID);
                    HttpContext.Session.SetString("FYCode", selectedFY.Code);
                    HttpContext.Session.SetString("FYStart", selectedFY.StartDate);
                    HttpContext.Session.SetString("FYEnd", selectedFY.EndDate);

                    // Mandatory Prefixes for Auto-Numbering
                    HttpContext.Session.SetString("Prefix_INV", config.DocPrefix.TaxInvoice);
                    HttpContext.Session.SetString("Prefix_PUR", config.DocPrefix.Purchase); 

                    // Company Profile for Header/Footer
                    HttpContext.Session.SetString("CompanyName", config.CompanyProfile.CompanyName);
                    HttpContext.Session.SetString("Address", config.CompanyProfile.Address);
                    HttpContext.Session.SetString("Telephone", config.CompanyProfile.Telephone);
                    HttpContext.Session.SetString("GSTIN", config.CompanyProfile.GSTIN);
                    HttpContext.Session.SetString("State", config.CompanyProfile.State);
                }

                return RedirectToAction("Index", "Dashboard");
            }

            // If login fails
            ViewBag.Error = "Invalid username, password, or financial year.";
            ViewBag.FinancialYears = ConfigHelper.GetFinancialYears();
            return View(model);
        }

        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            // 1. Sign out from the Authentication Cookie (Removes the .AspNetCore.Cookies)
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // 2. Clear ALL Session Data (FYID, FYCode, Prefix_INV, etc.)
            // Session.Clear() removes the keys but keeps the session ID. 
            // Session.Abandon() or creating a new session is handled by the browser on next request.
            HttpContext.Session.Clear();

            // 3. Optional: Remove specific persistent cookies if you created any custom ones
            if (Request.Cookies["Invi.AuthCookie"] != null)
            {
                Response.Cookies.Delete("Invi.AuthCookie");
            }

            // 4. Security: Prevent "Back Button" access to the Dashboard
            // This tells the browser: "The content is gone, do not store it in memory"
            Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "-1";

            // 5. Success Message
            TempData["SuccessMessage"] = "You have been logged out successfully.";

            // 6. Redirect to Login (User will have to re-select Financial Year)
            return RedirectToAction("Login", "Account");
        }
        [HttpGet]
        public IActionResult Expired()
        {
            return View();
        }
    }
}
