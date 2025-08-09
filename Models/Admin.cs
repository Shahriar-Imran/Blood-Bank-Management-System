using System.ComponentModel.DataAnnotations;

namespace BloodBankManagementSystem.Models
{
    public class Admin
    {
        [Key]
        public int AdminId { get; set; } // Primary key
        [Required]
        public string Password { get; set; } // Admin password
    }
}