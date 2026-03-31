using System.ComponentModel.DataAnnotations;

namespace WMS_Inventory_System.Data.DTO
{
    public class UpdatedLPNDTO
    {
        [Key]
        public int Id { get; set; }
        public string? LPNFrom { get; set; }
        public string? LPNTo { get; set; }
        public int? UserId { get; set; }
        public DateTime? DatetimeEdited { get; set; }
    }
}
