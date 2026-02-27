using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WMS_Inventory_System.Data.DTO
{
    public class AuditTrailDTO
    {
        //public int Id { get; set; }

        [Column("SlotNo")]
        [Display(Name = "Slot Location")]
        public string? Location { get; set; }

        [Display(Name = "UPC")]
        public decimal? UPC { get; set; }

        [Display(Name = "SKU")]
        public decimal? SKU { get; set; }

        [Display(Name = "LPN")]
        public string? LPN { get; set; }

        [Display(Name = "Verifier Status")]
        public string? Status { get; set; }

        [Display(Name = "Expiry Date")]
        public DateTime? ExpiryDate { get; set; }

        [Display(Name = "Quantity")]
        [Column("Qty")]
        public decimal? Quantity { get; set; }

        [Display(Name = "Edited Quantity")]
        [Column("EditedQty")]
        public decimal? EditedQuantity { get; set; }

        [Display(Name = "InvStat")]
        public int? InvStat { get; set; }

        [Display(Name = "DateTime Edited")]
        [Column("DateTimeEdited")]
        public DateTime? DateTimeEdited { get; set; }



        [Column("AuditStatus")]
        [Display(Name = "Audit Status")]
        public string? AuditStatus { get; set; }

        [Display(Name = "Created By")]
        public string? CreatedByName { get; set; }

        [Column("DateTimeCreated")]
        [Display(Name = "DateTime Created")]
        public DateTime? DateTimeCreated { get; set; }

        [Display(Name = "Audited By")]
        public string? AuditedByName { get; set; }

        [Column("DateTimeAudited")]
        [Display(Name = "DateTime Audited")]
        public DateTime? DateTimeAudited { get; set; }

        [Display(Name = "Verified By")]
        public string? VerifiedByName { get; set; }

        [Column("VerifiedDateTime")]
        [Display(Name = "DateTime Verified")]
        public DateTime? VerifiedDateTime { get; set; }
    }
}
