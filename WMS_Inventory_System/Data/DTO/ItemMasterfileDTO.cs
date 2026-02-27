using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WMS_Inventory_System.Data.DTO
{
    [Table("ItemMasterfile")]
    public class ItemMasterfileDTO
    {
        [Key]
        public int Id { get; set; }

        [Column("INUMBR")]
        public decimal SKU { get; set; }

        [Column("IUPC")]
        public decimal UPC { get; set; }

        [Column("IDESCR")]
        public string Description { get; set; }
    }
}