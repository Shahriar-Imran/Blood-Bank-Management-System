using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BloodBankManagementSystem.Models
{
    public class User
    {
        public int UserId { get; set; }

        [Required]
        public string Name { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }
        public string BloodGroup { get; set; }
        public string? Image { get; set; }
        public string? ImagePath { get; set; }

        [Required]
        public string UserName { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }
        public bool IsAvailableDonor { get; set; } = false;

        // Navigation properties for requests
        public virtual ICollection<DonationRequest> DonationRequestsAsDonor { get; set; }
        public virtual ICollection<DonationRequest> DonationRequestsAsRequester { get; set; }
    }
}
