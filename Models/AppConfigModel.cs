namespace ERPv1.Models
{
    public class AppConfigModel
    {
        public CompanyProfile CompanyProfile { get; set; }
        public List<FinancialYear> FinancialYears { get; set; }
        public DocPrefix DocPrefix { get; set; }
    }

    public class CompanyProfile
    {
        public string CompanyName { get; set; }
        public string Address { get; set; }
        public string GSTIN { get; set; }
        public string State { get; set; }
        public string Telephone { get; set; }
    }

    public class FinancialYear
    {
        public int FYID { get; set; }
        public string Code { get; set; }
        public string StartDate { get; set; }
        public string EndDate { get; set; }
        public bool IsActive { get; set; }
    }

    public class DocPrefix
    {
        public string TaxInvoice { get; set; }
        public string Challan { get; set; }
        public string Proforma { get; set; }
        public string Purchase { get; set; }
    }
}
