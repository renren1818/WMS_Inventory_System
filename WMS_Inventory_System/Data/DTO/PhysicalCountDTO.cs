using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WMS_Inventory_System.Data.DTO
{
    [Table("PhysicalCount")]
    public class PhysicalCountDTO
    {
        [Key]
        public int Id { get; set; }

        [Column("SlotNo")]
        public string? Location { get; set; }

        public decimal? UPC { get; set; }

        public decimal? SKU { get; set; }

        public string? LPN { get; set; }

        public string? Status { get; set; }

        public DateTime? ExpiryDate { get; set; }

        [Column("Qty")]
        public decimal? Quantity { get; set; }

        [Column("EditedQty")]
        public decimal? EditedQuantity { get; set; }

        public int? InvStat { get; set; }

        [Column("Createdby")]
        public int? CreatedBy { get; set; }

        [Column("DateTimeCreated")]
        public DateTime? DateTimeCreated { get; set; }

        [Column("Verifiedby")]
        public int? VerifiedBy { get; set; }

        [Column("DateTimeEdited")]
        public DateTime? DateTimeEdited { get; set; }

        [Column("VerifiedDateTime")]
        public DateTime? VerifiedDateTime { get; set; }



        [Column("AuditedBy")]
        public int? AuditedBy { get; set; }

        [Column("DateTimeAudited")]
        public DateTime? DateTimeAudited { get; set; }

        [Column("AuditStatus")]
        public string? AuditStatus { get; set; }
    }
}
