using System.ComponentModel.DataAnnotations;

namespace ERPv1.Models
{
    public class userAccount
    {
    }
    public class LoginDTO
    {
        [Required(ErrorMessage = "Username is required")] 
        public string Username { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public bool RememberMe { get; set; }
        // Add this
        public int SelectedFYID { get; set; }
    }
     
    public class ProductDTO
    {
        public int ProductID { get; set; }

        [Display(Name = "Item Code")]
        public string? ProductCode { get; set; } // Matches G00001 / S00001 logic

        [Display(Name = "ShortCut key")]
        public string? ShortCutKey { get; set; }

        [Required(ErrorMessage = "Item Type is required")]
        public string? ItemType { get; set; } // "Part" (Goods) or "Service"

        [Required(ErrorMessage = "Product Name is required")]
        public string? ProductName { get; set; }

        public string? PartNo { get; set; }

        public string? HSNCode { get; set; }

        [Required(ErrorMessage = "Manufacturer is required")]
        public int? ManufacturerId { get; set; }

        // Use int? for the IDs to match your dropdown values (@unit["UnitID"])
        [Required(ErrorMessage = "Primary Unit is required")]
        public int? PrimaryUnitId { get; set; }

        public int? SecondaryUnitId { get; set; }

        public decimal ConversionFactor { get; set; } = 1.00m;

        [Range(0, 99999999, ErrorMessage = "Invalid Sale Rate")]
        public decimal SaleRate { get; set; } = 0.00m;

        [Range(0, 99999999, ErrorMessage = "Invalid MRP")]
        public decimal MRP { get; set; } = 0.00m;

        public decimal PurchaseRate { get; set; } = 0.00m; // Added to match your table data

        public decimal GSTPercentage { get; set; } = 18.00m;

        public bool IsActive { get; set; } = true;

        public string? CreatedBy { get; set; }
        public string? PrimaryUnit { get; set; }
        public string? SecondaryUnit { get; set; }

        // These are helper properties for display in the List view
        // Dapper/ADO won't use these for 'Save', but they are useful for 'Get'
        public string? PrimaryUnitSymbol { get; set; }
        public string? SecondaryUnitSymbol { get; set; }
        public string? Manufacturer { get; set; }
        public decimal? reorderstock { get; set; }
    } 
    //public class ProductDTO
    //{
    //    public int ProductID { get; set; }
    //    public string? ItemType { get; set; } // "Part" or "Service"
    //    public string? ProductName { get; set; }
    //    public string? PartNo { get; set; }
    //    public string? HSNCode { get; set; }
    //    public string? PrimaryUnit { get; set; }
    //    public string? SecondaryUnit { get; set; }
    //    public decimal ConversionFactor { get; set; }
    //    public decimal SaleRate { get; set; }
    //    public decimal GSTPercentage { get; set; }
    //    public string? CreatedBy { get; set; }
    //}
    public class CustomerDTO
    {
        public int CustomerID { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [Display(Name = "Business Name")]
        public string CustomerName { get; set; }

        [Display(Name = "Account Code")]
        public string? CustomerCode { get; set; }

        [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Invalid Mobile Number")]
        public string? Mobile { get; set; }

        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string? Email { get; set; }

        [Display(Name = "GSTIN")]
        [StringLength(15, MinimumLength = 15, ErrorMessage = "GSTIN must be 15 characters")]
        public string? GSTIN { get; set; }

        public string UserType { get; set; } = "Customer"; // Customer, Supplier, or Manufacturer

        // Defaulting to Tripura as requested
        public string State { get; set; } = "Tripura";

        public int StateCode { get; set; } = 16;

        public string? City { get; set; }

        [Display(Name = "PIN Code")]
        [RegularExpression(@"^[0-9]{6}$", ErrorMessage = "Invalid PIN Code")]
        public string? PIN { get; set; }

        [Display(Name = "Billing Address")]
        public string? BillingAddress { get; set; }

        [Display(Name = "Shipping Address")]
        public string? ShippingAddress { get; set; }

        [Display(Name = "Discount (%)")]
        [Range(0, 100, ErrorMessage = "Discount must be between 0 and 100")]
        public decimal Discount { get; set; } = 0.00m;

        [Display(Name = "Opening Balance")]
        public decimal OpeningBalance { get; set; } = 0.00m;

        public bool IsActive { get; set; } = true;
    }
    //public class CustomerDTO
    //{
    //    public int CustomerID { get; set; }

    //    [Required(ErrorMessage = "Customer Name is required")]
    //    [Display(Name = "Business Name")]
    //    public string CustomerName { get; set; }

    //    [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Invalid Mobile Number")]
    //    public string Mobile { get; set; }

    //    [EmailAddress(ErrorMessage = "Invalid Email Address")]
    //    public string? Email { get; set; }

    //    [Display(Name = "GSTIN")]
    //    [StringLength(15, MinimumLength = 15, ErrorMessage = "GSTIN must be 15 digits")]
    //    public string? GSTIN { get; set; }

    //    public string UserType { get; set; } = "Customer"; // Customer, Supplier, or Both

    //    public string State { get; set; } = "West Bengal";

    //    public int StateCode { get; set; } = 19; // Defaulting to WB code

    //    public string City { get; set; }

    //    [Display(Name = "Billing Address")]
    //    public string BillingAddress { get; set; }

    //    [Display(Name = "Shipping Address")]
    //    public string ShippingAddress { get; set; }

    //    [Display(Name = "Opening Balance")]
    //    public decimal OpeningBalance { get; set; } = 0.00m;

    //    public bool IsActive { get; set; } = true;
    //}
    public class InvoiceHeader
    {
        [Key]
        public int HeaderID { get; set; }

        // Core Document Info
        [Required]
        public string DocType { get; set; } = "TaxInvoice"; // TaxInvoice, Challan, or Proforma

        [Required]
        public string DocNo { get; set; } = "AUTO"; // Handled by SP or Logic

        [DataType(DataType.Date)]
        public DateTime DocDate { get; set; } = DateTime.Now;

        // Customer Link
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid customer")]
        public int CustomerID { get; set; }

        // Financial Totals
        public decimal TotalTaxableValue { get; set; } = 0;
        public decimal TotalGST { get; set; } = 0;
        public decimal RoundingOff { get; set; } = 0;
        public decimal GrandTotal { get; set; } = 0;

        // Logistics & Flags
        public string VehicleNo { get; set; }
        public string PlaceOfSupply { get; set; } = "West Bengal";
        public bool IsConverted { get; set; } = false;

        public string RefNo { get; set; }
        public DateTime? RefDate {  get; set; }
        public string CustomerName { get; set; }
        public decimal TotalDiscount { get; set; }

        // Audit Trail
        public string CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Navigation Property: List of Items in this Invoice
        public List<InvoiceDetail> InvoiceItems { get; set; } = new List<InvoiceDetail>();
    }

    // Creating the Detail Model in the same file for easier reference
    public class InvoiceDetail
    {
        [Key]
        public int DetailID { get; set; }
        public int HeaderID { get; set; } // Foreign Key to Header
        public int ProductID { get; set; }
        public string ProductName { get; set; } // Optional: For faster UI display
        public decimal Qty { get; set; }
        public string Unit { get; set; }
        public decimal Rate { get; set; }
        public decimal GSTPercentage { get; set; }
        public decimal TotalAmount { get; set; }

        public decimal conversion { get; set; }
        public string primaryUnitName { get; set; }
        public string secondaryUnitName { get; set; }
        public decimal purchaseRate { get; set; }
        public decimal saleRate { get; set; }
        public decimal mRP { get; set; }
        public decimal primaryQty { get; set; }
        public decimal secondaryQty { get; set; }
        public decimal freeQty { get; set; }
        public decimal discount { get; set; }
        public decimal netAmount { get; set; }
        public decimal lineTotal { get; set; }
        public int unitId { get; set; }
        public int? secUnitId { get; set; }
    }
}
