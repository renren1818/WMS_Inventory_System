using System.ComponentModel.DataAnnotations.Schema;

namespace WMS_Inventory_System.Models
{
    public class SearchLocationResult
    {
        public int? Id { get; set; }
        public string? SlotNo { get; set; }
        public decimal? SKU { get; set; }
        public decimal? IUPC { get; set; }
        public string? LPN { get; set; }
        public string? IDESCR { get; set; }
        public decimal? Qty { get; set; }
        public string? Status { get; set; }
        public string? AuditStatus { get; set; }

        [NotMapped]
        public int TotalCount { get; set; }
    }
}
