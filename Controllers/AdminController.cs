using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using BloodBankManagementSystem.Models;

namespace BloodBankManagementSystem.Controllers
{
    public class AdminController : Controller
    {
        private readonly BloodBankContext db;

        public AdminController(BloodBankContext context)
        {
            db = context;
        }

        // Admin login view
        [HttpGet]
        public IActionResult EnterPassword()
        {
            return View();
        }

        // Validate admin password
        [HttpPost]
        public IActionResult ValidatePassword(string Password)
        {
            var admin = db.Admins.FirstOrDefault();
            if (admin != null && admin.Password == Password)
            {
                HttpContext.Session.SetString("IsAdminAuthenticated", "true");
                return RedirectToAction("Dashboard");
            }

            TempData["ErrorMessage"] = "Invalid admin password.";
            return RedirectToAction("EnterPassword");
        }

        // Restrict access to authenticated admins
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (HttpContext.Session.GetString("IsAdminAuthenticated") != "true" &&
                context.ActionDescriptor.RouteValues["action"] != nameof(EnterPassword) &&
                context.ActionDescriptor.RouteValues["action"] != nameof(ValidatePassword))
            {
                context.Result = RedirectToAction("EnterPassword");
            }
            base.OnActionExecuting(context);
        }

        // Admin dashboard
        public IActionResult Dashboard()
        {
            ViewBag.TotalUsers = db.Users.Count();
            ViewBag.TotalDonations = db.DonationRequests.Count();
            ViewBag.TotalBloodUnits = db.BloodStocks.Sum(b => b.unitsAvailable);
            ViewBag.BloodStockLabels = db.BloodStocks.Select(b => b.BloodType).ToArray();
            ViewBag.BloodStockData = db.BloodStocks.Select(b => b.unitsAvailable).ToArray();
            ViewBag.DonationStatusLabels = new[] { "Pending", "Approved", "Completed" };
            ViewBag.DonationStatusData = new[] {
                db.DonationRequests.Count(r => r.Status == "Pending"),
                db.DonationRequests.Count(r => r.Status == "Approved"),
                db.DonationRequests.Count(r => r.Status == "Completed")
            };

            return View();
        }
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ChangePassword(string NewPassword)
        {
            var admin = db.Admins.FirstOrDefault();
            if (admin != null)
            {
                admin.Password = NewPassword;
                db.SaveChanges();
                TempData["SuccessMessage"] = "Password updated successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to update password.";
            }
            return RedirectToAction("Dashboard");
        }

        // View Blood Requests
        /*public IActionResult ViewBloodRequests()
        {
            var bloodRequests = db.BloodRequests
                .Include(r => r.User)
                .OrderByDescending(r => r.RequestDate)
                .ToList();

            return View(bloodRequests);
        }
        */

        // View Donation Requests
        public IActionResult ViewDonationRequests()
        {
            var donationRequests = db.DonationRequests
                .Include(r => r.User)
                .Include(r => r.Requester)
                .Where(r => r.Status == "Approved")
                .OrderByDescending(r => r.RequestDate)
                .ToList();

            return View(donationRequests);
        }

        // Complete Blood Request
        /*public IActionResult CompleteBloodRequest(int requestId)
        {
            var request = db.BloodRequests.FirstOrDefault(r => r.RequestId == requestId);
            if (request != null)
            {
                request.Status = "Completed";
                db.SaveChanges();

                TempData["SuccessMessage"] = "Blood request has been marked as completed.";
            }
            else
            {
                TempData["ErrorMessage"] = "Blood request not found.";
            }
            return RedirectToAction("ViewBloodRequests");
        }
        */

        // Complete Donation Request
        public IActionResult CompleteDonationRequest(int donationRequestId)
        {
            var donationRequest = db.DonationRequests
                .Include(r => r.User)
                .FirstOrDefault(r => r.DonationRequestId == donationRequestId);

            if (donationRequest != null && donationRequest.Status == "Approved")
            {
                donationRequest.Status = "Completed";
                donationRequest.DonationDate = DateTime.Now;

                // Decrease blood availability
                var bloodStock = db.BloodStocks.FirstOrDefault(b => b.BloodType == donationRequest.BloodType);
                if (bloodStock != null && bloodStock.unitsAvailable > 0)
                {
                    bloodStock.unitsAvailable -= 1;
                }

                // Set donor as unavailable
                var donor = donationRequest.User;
                if (donor != null)
                {
                    donor.IsAvailableDonor = false;
                    db.Users.Update(donor);
                }

                db.SaveChanges();

                TempData["SuccessMessage"] = "Donation request has been marked as completed.";
            }
            else
            {
                TempData["ErrorMessage"] = "Donation request not found or not approved.";
            }

            return RedirectToAction("ViewDonationRequests");
        }
    }
}