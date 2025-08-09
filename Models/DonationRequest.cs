using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BloodBankManagementSystem.Models
{
    public class DonationRequest
    {
        public int DonationRequestId { get; set; }

        // Donor
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }
        public virtual User User { get; set; }

        // Requester
        [ForeignKey(nameof(Requester))]
        public int RequesterId { get; set; }
        public virtual User Requester { get; set; }

        public string BloodType { get; set; }
        public DateTime RequestDate { get; set; }
        public string Status { get; set; }
        public DateTime? DonationDate { get; set; }
    }
}
