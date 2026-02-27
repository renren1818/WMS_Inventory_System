using System.ComponentModel.DataAnnotations;

namespace WMS_Inventory_System.Models
{
    public class CounterViewModel
    {
        //public int? Id { get; set; }

        [Required(ErrorMessage = "Location is required.")]
        public string? Location { get; set; }

        public string? UPC { get; set; }

        public string? SKU { get; set; }
        public string? Description { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
        public int Quantity { get; set; }
    }
}
