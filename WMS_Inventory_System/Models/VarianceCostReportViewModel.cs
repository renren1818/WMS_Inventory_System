using System.ComponentModel.DataAnnotations;

namespace WMS_Inventory_System.Models
{
    public class VarianceCostReportViewModel
    {
        [Display(Name = "SKU")]
        public decimal? SKU { get; set; }

        [Display(Name = "UPC")]
        public decimal? UPC { get; set; }

        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Display(Name = "MMS Quantity")]
        public decimal? SystemQty { get; set; }

        [Display(Name = "Actual Onhand")]
        public decimal? TotalPhysicalQty { get; set; }

        [Display(Name = "Variance Quantity")]
        public decimal? VarianceQty { get; set; }

        [Display(Name = "Unit Cost")]
        public decimal? Cost { get; set; }

        [Display(Name = "Total Variance Cost")]
        public decimal? TotalVarianceCost { get; set; }
    }
}
