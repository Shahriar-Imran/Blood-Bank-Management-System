using System.Diagnostics;
using BloodBankManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BloodBankManagementSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly BloodBankContext db;

        public HomeController(ILogger<HomeController> logger, BloodBankContext context)
        {
            _logger = logger;
            db = context;
        }



        public IActionResult Index()
        {
            ViewBag.TotalDonors = db.Users.Count(u => u.IsAvailableDonor);
            ViewBag.TotalDonations = db.DonationRequests.Count(r => r.Status == "Completed");
            ViewBag.UrgentRequests = db.DonationRequests.Count(r => r.Status == "Pending");
            ViewBag.BloodStock = db.BloodStocks
                .OrderBy(b => b.BloodType)
                .Select(b => new { b.BloodType, b.unitsAvailable })
                .ToList();
            ViewBag.RecentDonors = db.DonationRequests
                .Where(r => r.Status == "Completed")
                .OrderByDescending(r => r.DonationDate)
                .Take(5)
                .Include(r => r.User)
                .Select(r => r.User.Name)
                .ToList();

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
