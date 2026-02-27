namespace WMS_Inventory_System.Models
{
    public class VerifierUpdateModel
    {
        public int Id { get; set; }
        public decimal? UPC { get; set; }
        public decimal? SKU { get; set; }
        public string? LPN { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public decimal? Quantity { get; set; }
        public decimal? EditedQuantity { get; set; }
    }
}
