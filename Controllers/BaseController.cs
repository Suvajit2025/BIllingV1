using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

public class BaseController : Controller
{
    public override async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var controller = context.RouteData.Values["controller"]?.ToString();
        var action = context.RouteData.Values["action"]?.ToString();

        bool isAccountAction =
            controller == "Account" &&
            (action == "Login" || action == "Expired" || action == "Logout");

        /* -----------------------------------------
         * 1️⃣ SESSION VALIDATION (LOGIN CHECK)
         * -----------------------------------------*/
        if (!isAccountAction)
        {
            var fyId = HttpContext.Session.GetInt32("FYID");
            var companyName = HttpContext.Session.GetString("CompanyName");

            if (fyId == null || string.IsNullOrEmpty(companyName))
            {
                context.Result = new RedirectToActionResult("Login", "Account", null);
                return;
            }
        }

        /* -----------------------------------------
         * 2️⃣ SUBSCRIPTION CHECK
         * -----------------------------------------*/
        if (!isAccountAction)
        {
            var sub = await SubscriptionService.GetStatus();

            if (sub.IsExpired)
            {
                context.Result = new RedirectToActionResult("Expired", "Account", null);
                return;
            }

            /* -----------------------------------------
             * 3️⃣ DATA FOR LAYOUT
             * -----------------------------------------*/
            ViewData["ShowSubWarning"] = sub.ShouldWarn;
            ViewData["DaysLeft"] = sub.DaysLeft;
            ViewData["SupportContact"] = sub.Contact;
        }

        await next();
    }
}
