namespace WMS_Inventory_System.Models
{
    public class VarianceReportViewModel
    {
        public decimal? SKU { get; set; }
        public string? SlotNo { get; set; }
        //public decimal? SystemQty { get; set; }
        //public decimal? TotalPhysicalQty { get; set; }
        //public decimal? Variance { get; set; }
        //public int? NumberOfSlots { get; set; }
        public int? VerifiedBy { get; set; }
        public DateTime? VerifiedDateTime { get; set; }
    }
}
