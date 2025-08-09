using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BloodBankManagementSystem.Models
{
    public class BloodStock
    {
        public int BloodStockId { get; set; }
        [Required]
        
        public string BloodType { get; set; }
        [Required]
        public int unitsAvailable { get; set; }
        public string status { get; set; }
    }
}
