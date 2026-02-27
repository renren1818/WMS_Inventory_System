using System.ComponentModel.DataAnnotations;

namespace WMS_Inventory_System.Models
{
    public class AuditUpdateViewModel
    {
        public int Id { get; set; }
        public string? Location { get; set; }
        public decimal? SKU { get; set; }
        public decimal? UPC { get; set; }
        public decimal? Quantity { get; set; }
        public decimal? EditedQuantity { get; set; }

        [RegularExpression(@"^(LP-\d{8})?$", ErrorMessage = "LPN must be in the format LP-######## or empty.")]
        public string? LPN { get; set; }

        public string? Status { get; set; }

        public DateTime? ExpiryDate { get; set; }
    }
}
