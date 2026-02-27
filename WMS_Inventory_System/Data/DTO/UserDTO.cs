using System.ComponentModel.DataAnnotations;

namespace WMS_Inventory_System.Data.DTO
{
    public class UserDTO
    {
        [Key]
        public int UserId { get; set; }

        [Required]
        [StringLength(50)]
        public string? Username { get; set; }

        [Required]
        public string? Password { get; set; }

        public string? FullName { get; set; }

        public string? Role { get; set; }

        public bool? IsActive { get; set; }

        public DateTime? DateCreated { get; set; }

        public string? SessionToken { get; set; }
    }
}
