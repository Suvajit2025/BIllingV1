namespace ERPv1.Models
{
    public class InvoiceModal
    {
    }
    public class InvoiceHeaderDTO
    {
        public int HeaderID { get; set; }
        public int FYID { get; set; }
        public string DocType { get; set; } = "";          // Purchase / Sales / TaxInvoice etc.
        public string? DocNo { get; set; }
        public string? DocPrefix { get; set; }
        public DateTime DocDate { get; set; } = DateTime.Now;

        // Make nullable because UI may allow empty for Purchase
        public int? CustomerID { get; set; }

        public string? VehicleNo { get; set; }
        public string? PlaceOfSupply { get; set; }

        // Add these two (because your UI has AMT/PER)
        public string DiscountMode { get; set; } = "AMT";  // AMT / PER
        public decimal DiscountValue { get; set; }         // the value entered in UI (₹ or %)

        // Totals (compute server-side recommended)
        public decimal TotalTaxableValue { get; set; }
        public decimal TotalGST { get; set; }
        public decimal TotalDiscount { get; set; }
        public decimal RoundingOff { get; set; }
        public decimal GrandTotal { get; set; }
        public decimal NetAmount { get; set; }
        public string RefNo { get; set; }
        public DateTime? RefDate { get; set; }
        public string CreatedBy { get; set; } = "";
    }

    public class InvoiceDetailDTO
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = "";

        // Unit toggle from UI
        public char ActiveUnit { get; set; } = 'P';   // 'P' or 'S'
        public decimal Conversion { get; set; } = 1;  // data-conv

        // IMPORTANT: your UI currently has unit NAMES only.
        // Send UnitId from SearchItems response (recommended).
        public int PrimaryUnit { get; set; }
        public int SecondaryUnit { get; set; }

        // Qty (UI qty is in ActiveUnit)
        public decimal PrimaryQty { get; set; }
        public decimal SecondaryQty { get; set; }

        // Free qty in ActiveUnit from UI
        public decimal FreeQty { get; set; }

        // Always keep total in primary unit for stock
        public decimal TotalQty { get; set; }
        public decimal StockQty { get; set; }

        public decimal MRP { get; set; } = 0;
        public decimal PurchaseRate { get; set; } = 0;
        public decimal SaleRate { get; set; } = 0;

        public decimal ActualRate { get; set; }       // UI rate-input (rate in ActiveUnit)

        public decimal GSTPercentage { get; set; }
        public decimal CGSTAmount { get; set; } = 0;
        public decimal SGSTAmount { get; set; } = 0;
        public decimal IGSTAmount { get; set; } = 0;

        // UI has Disc% so keep Discount as % (or rename)
        public decimal Discount { get; set; }         // Disc% from UI

        public decimal NetAmount { get; set; }        // taxable after line discount
        public decimal LineTotal { get; set; }        // taxable + GST
    }
    public class SaveInvoiceRequest
    {
        public InvoiceHeaderDTO Header { get; set; } = new();
        public List<InvoiceDetailDTO> Details { get; set; } = new();
    }
    public class InvoicePrintVM
    {
        public int InvoiceID { get; set; }
        public string BillNo { get; set; }
        public DateTime DocDate { get; set; }
        public DateTime? RefDate { get; set; }
        public string CustomerName { get; set; }
        public decimal TotalDiscount { get; set; }
        public decimal RoundingOff { get; set; }
        public decimal GrandTotal { get; set; }

        public List<InvoicePrintItemVM> Items { get; set; }
    }

    public class InvoicePrintItemVM
    {
        public int SN { get; set; }
        public string ProductName { get; set; }
        public decimal PrimaryQty { get; set; }
        public decimal SecondaryQty { get; set; }
        public string PrimaryQtyWithUnit { get; set; } = "";
        public string SecondaryQtyWithUnit { get; set; } = "";
        public decimal FreeQty { get; set; }
        public decimal MRP { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount { get; set; }
    }
}
