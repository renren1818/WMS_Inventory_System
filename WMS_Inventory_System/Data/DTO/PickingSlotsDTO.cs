using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WMS_Inventory_System.Data.DTO
{
    [Table("PickingSlots")]
    public class PickingSlotsDTO
    {
        [Key]
        public int Id { get; set; }

        [Column("SlotNo")]
        public string? SlotNumber { get; set; }

    }
}
