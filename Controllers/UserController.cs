using BloodBankManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace BloodBankManagementSystem.Controllers
{
    public class UserController : Controller
    {
        private readonly BloodBankContext db;

        public UserController(BloodBankContext context)
        {
            db = context;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (HttpContext.Session.GetInt32("UserId") == null)
            {
                context.Result = RedirectToAction("Login", "Account");
            }
            base.OnActionExecuting(context);
        }

        public ActionResult Dashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Exclude self-requests
            var incomingRequests = db.DonationRequests
                .Where(r => r.UserId == userId && r.Status == "Pending" && r.UserId != r.RequesterId)
                .Include(r => r.Requester)
                .ToList();

            ViewBag.IncomingRequests = incomingRequests;
            return View();
        }




        public IActionResult ApproveRequest(int requestId)
        {
            var request = db.DonationRequests.FirstOrDefault(r => r.DonationRequestId == requestId);

            if (request != null && request.Status == "Pending")
            {
                // Approve the selected request
                request.Status = "Approved";

                // Find all other pending requests for this donor and remove them
                var otherPendingRequests = db.DonationRequests
                    .Where(r => r.UserId == request.UserId && r.Status == "Pending" && r.DonationRequestId != requestId)
                    .ToList();

                foreach (var pending in otherPendingRequests)
                {
                    db.DonationRequests.Remove(pending);
                }

                db.SaveChanges();
                TempData["SuccessMessage"] = "You have approved the blood request. All other pending requests have been removed.";
            }
            else
            {
                TempData["ErrorMessage"] = "Request not found or already processed.";
            }

            return RedirectToAction("Dashboard");
        }

        public ActionResult ViewBloodAvailability()
{
    var userId = HttpContext.Session.GetInt32("UserId");
    var bloodStocks = db.BloodStocks.ToList();

    var now = DateTime.Now;

    // Get all donation requests from the database first
    var allDonationRequests = db.DonationRequests
        .Where(dr => dr.DonationDate != null || dr.Status != "Completed")
        .ToList();

    // Group and filter in memory
    var donorIds = allDonationRequests
        .GroupBy(dr => dr.UserId)
        .Where(g =>
            g.Any(r => r.Status != "Completed") ||
            !g.Any(r => r.Status == "Completed" && r.DonationDate != null) ||
            now.Subtract(
                g.Where(r => r.Status == "Completed" && r.DonationDate != null)
                 .OrderByDescending(r => r.DonationDate)
                 .Select(r => r.DonationDate.Value)
                 .FirstOrDefault()
            ).TotalDays > 120
        )
        .Select(g => g.Key)
        .ToList();

    var bloodDonors = db.Users
        .Where(u => donorIds.Contains(u.UserId) && u.IsAvailableDonor)
        .ToList();

    var pendingRequestedDonorIds = db.DonationRequests
        .Where(r => r.RequesterId == userId && r.Status == "Pending")
        .Select(r => r.UserId)
        .ToList();

    ViewBag.BloodStocks = bloodStocks;
    ViewBag.BloodDonors = bloodDonors;
    ViewBag.CurrentUserId = userId;
    ViewBag.PendingRequestedDonorIds = pendingRequestedDonorIds;

    return View();
}


        public IActionResult RequestDonation()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userBloodGroup = HttpContext.Session.GetString("BloodGroup");

            if (userId == null || string.IsNullOrEmpty(userBloodGroup))
            {
                TempData["ErrorMessage"] = "User information is missing. Please log in again.";
                return RedirectToAction("Dashboard");
            }

            var user = db.Users.FirstOrDefault(u => u.UserId == userId.Value);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction("Dashboard");
            }

            var lastCompletedDonation = db.DonationRequests
                .Where(r => r.UserId == userId && r.Status == "Completed" && r.DonationDate != null)
                .OrderByDescending(r => r.DonationDate)
                .FirstOrDefault();

            if (lastCompletedDonation != null)
            {
                var daysSinceLastDonation = (DateTime.Now - lastCompletedDonation.DonationDate.Value).TotalDays;
                if (daysSinceLastDonation < 120)
                {
                    TempData["ErrorMessage"] = $"You can only request to donate blood after 120 days. {120 - (int)daysSinceLastDonation} days remaining.";
                    return RedirectToAction("Dashboard");
                }
            }

            var lastRequest = db.DonationRequests
                .Where(r => r.UserId == userId && r.Status == "Pending" && r.DonationDate == null)
                .OrderByDescending(r => r.DonationDate)
                .FirstOrDefault();

            if (lastRequest != null)
            {
                TempData["ErrorMessage"] = "You already have a pending donation request.";
                return RedirectToAction("Dashboard");
            }

            // Allow new donation request
            var donationRequest = new DonationRequest
            {
                UserId = userId.Value,
                RequesterId = userId.Value, // Self-request for donation
                BloodType = userBloodGroup,
                RequestDate = DateTime.Now,
                Status = "Pending"
            };

            user.IsAvailableDonor = true;
            db.Users.Update(user);

            db.DonationRequests.Add(donationRequest);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Your blood donation request has been submitted successfully.";
            return RedirectToAction("Dashboard");
        }

        public IActionResult RequestDonor(int donorId)
        {
            var requesterId = HttpContext.Session.GetInt32("UserId");

            if (requesterId == null)
            {
                TempData["ErrorMessage"] = "Please log in to request a donor.";
                return RedirectToAction("Login", "Account");
            }

            // Validate donor and requester exist
            var donor = db.Users.FirstOrDefault(u => u.UserId == donorId);
            var requester = db.Users.FirstOrDefault(u => u.UserId == requesterId.Value);
            if (donor == null || requester == null)
            {
                TempData["ErrorMessage"] = "Invalid donor or requester.";
                return RedirectToAction("ViewBloodAvailability");
            }

            // Check if a pending request already exists from this requester to this donor
            bool alreadyRequested = db.DonationRequests.Any(r =>
                r.UserId == donorId &&
                r.RequesterId == requesterId.Value &&
                r.Status == "Pending"
            );
            if (alreadyRequested)
            {
                TempData["ErrorMessage"] = "You already have a pending request for this donor.";
                return RedirectToAction("ViewBloodAvailability");
            }

            // Create a new donation request for the donor
            var donationRequest = new DonationRequest
            {
                UserId = donorId, // Donor's ID
                RequesterId = requesterId.Value, // Requester's ID
                BloodType = HttpContext.Session.GetString("BloodGroup"),
                RequestDate = DateTime.Now,
                Status = "Pending"
            };

            db.DonationRequests.Add(donationRequest);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Your request has been sent to the donor.";
            return RedirectToAction("ViewBloodAvailability");
        }

        public IActionResult ViewMyRequests()
        {
            int userId = (int)HttpContext.Session.GetInt32("UserId");

            // Requests sent by the user to other donors
            var sentRequests = db.DonationRequests
                .Include(r => r.User) // Donor info
                .Where(r => r.RequesterId == userId)
                .OrderByDescending(r => r.RequestDate)
                .ToList();

            // Donation requests where the user is the donor (history)
            var donationHistory = db.DonationRequests
                .Include(r => r.Requester) // Requester info
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RequestDate)
                .ToList();

            ViewBag.SentRequests = sentRequests;
            ViewBag.DonationHistory = donationHistory;

            return View();
        }
    }
}
