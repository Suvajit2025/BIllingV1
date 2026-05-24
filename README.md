# Simple ERP Billing

Simple ERP Billing is an ASP.NET Core MVC application for small business invoicing, inventory, customer/supplier management, and sales reporting. The app uses SQL Server stored procedures for its business data, cookie authentication for login, and session values for financial-year and company context.

## Tech Stack

- ASP.NET Core MVC on .NET 8
- SQL Server with ADO.NET and Dapper data-access helpers
- Razor views
- Bootstrap, Bootstrap Icons, jQuery, DataTables, Select2, Chart.js, Toastr, and SweetAlert2
- ClosedXML for Excel export
- iTextSharp for PDF export
- Newtonsoft.Json for local configuration files

## Main Features

- Login with cookie authentication and financial-year selection
- Dashboard with daily sales, stock valuation, fast-moving products, dead stock, and stock alerts
- Product master for goods/services, units, rates, GST, manufacturers, reorder stock, and active status
- Customer, supplier, and manufacturer master data
- Sales and purchase billing with editable bill forms
- Invoice printing, including half-page print layout
- Bill register filtering by date, party, document type, and financial year
- Customer-wise sales report
- Stock ledger and stock/sales report
- Excel and PDF exports for stock reports
- SQL Server database backup action
- Local subscription, company profile, financial year, and document prefix configuration

## Project Structure

```text
Controllers/       MVC controllers for account, dashboard, billing, masters, reports, and backup
DataAccess/        Low-level ADO.NET and Dapper wrappers
Helpers/           Service wrappers and local configuration/subscription helpers
Models/            DTOs and view models used by login, products, customers, and billing
Views/             Razor pages and partial views
wwwroot/           CSS, JavaScript, PWA assets, and client-side libraries
Properties/        Launch settings and publish profiles
appsettings.json   ASP.NET Core settings and SQL Server connection string
subscription.json  License, company, financial-year, and document-prefix settings
libman.json        Client-side library restore manifest
```

## Prerequisites

- .NET 8 SDK
- SQL Server or SQL Server Express
- Visual Studio 2022, Visual Studio Code, or another .NET-capable editor
- A database containing the stored procedures used by the application

## Configuration

Update the SQL Server connection string in `appsettings.json`:

```json
"ConnectionStrings": {
  "Default": "Server=YOUR_SERVER;Database=Simple_ERP_DB;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Update business settings in `subscription.json`:

- `Subscription`: license status, expiry date, warning period, and support contact
- `CompanyProfile`: company name, GSTIN, address, phone, state, and state code
- `FinancialYears`: available financial years shown during login
- `DocPrefix`: invoice and purchase document prefixes

Note: `ConfigHelper` reads `Subscription.json` while this repository stores `subscription.json`. This works on Windows because the file system is case-insensitive, but rename or adjust the helper before deploying to a case-sensitive host.

## Database Expectations

The application relies on stored procedures rather than Entity Framework migrations. The database should provide, at minimum, these procedures referenced by the controllers:

- `SP_Validate_UserLogin`
- `SP_GetDashboardMasterData`
- `SP_Get_Product`
- `SP_Get_Unit`
- `SP_Get_Customer`
- `SP_GetNextProductCode`
- `SP_SaveProduct`
- `SP_Delete_Product`
- `SP_GetNextCode`
- `SP_SaveCustomer`
- `SP_Delete_Customer`
- `SP_GetBillRegister_Filtered`
- `SP_GetInvoiceForEdit`
- `SP_Get_Customer_Search`
- `SP_GetProductsForBilling`
- `SP_Save_Supplier_Customer`
- `SP_GetCurrentStockForProduct`
- `SP_Save_ERP_Transaction`
- `SP_GetInvoiceForPrint`
- `SP_Delete_ERP_Transaction`
- `SP_GetStockAndSalesReport`

The app also uses table-valued parameter helpers in `DataAccess`, so keep the matching SQL user-defined table types available if your stored procedures require them.

## Run Locally

Restore and build:

```powershell
dotnet restore
dotnet build
```

Run the app:

```powershell
dotnet run
```

Default launch URLs from `Properties/launchSettings.json`:

- HTTP: `http://localhost:5258`
- HTTPS: `https://localhost:7085`
- IIS Express: `http://localhost:9806`

The default route opens `Account/Login`.

## Authentication and Session Flow

1. The user logs in through `Account/Login`.
2. `SP_Validate_UserLogin` validates the username and password.
3. The selected financial year is loaded from `subscription.json`.
4. The app stores financial year, company profile, and document prefixes in session.
5. Protected controllers inherit from `BaseController`, which checks session and subscription status before allowing access.

## Client Libraries

Client-side libraries are tracked in `libman.json` and checked into `wwwroot`. If you use LibMan in Visual Studio, restore libraries after changing `libman.json`.

## Backup

`DatabaseController.Backup` creates a SQL Server `.bak` file under `D:\INVI_BACKUP_<year>` when the `D:` drive exists, otherwise it falls back to `C:\INVI_BACKUP_<year>`. The SQL Server service account must have write permission to the target folder.

## Publishing Notes

- Keep production connection strings out of source control where possible.
- Confirm `subscription.json` contains the correct active financial year and document prefixes before deployment.
- Use HTTPS and change `CookieSecurePolicy` from `None` to an HTTPS-friendly setting for production.
- Verify case sensitivity for `subscription.json` if deploying outside Windows.
- Make sure the production SQL Server has all stored procedures and table types expected by the app.

