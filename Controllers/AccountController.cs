using BloodBankManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace BloodBankManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly BloodBankContext db;

        public AccountController(BloodBankContext context)
        {
            db = context;
        }
        public ActionResult Login() => View();
        [HttpPost]
        public ActionResult Login(string UserName, string Password)
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == UserName && u.Password == Password);
            if (user != null)
            {
                HttpContext.Session.SetString("Image", user.ImagePath ?? "/images/default-user.png"); // Added image to session
                HttpContext.Session.SetInt32("UserId", user.UserId);
                HttpContext.Session.SetString("UserName", user.Name);
                HttpContext.Session.SetString("Address", user.Address ?? string.Empty);
                HttpContext.Session.SetString("Phone", user.Phone ?? string.Empty);
                HttpContext.Session.SetString("BloodGroup", user.BloodGroup ?? string.Empty);
                HttpContext.Session.SetString("Email", user.Email);

                TempData["SuccessMessage"] = "You have logged in successfully";
                return RedirectToAction("Dashboard", "User"); // Successful login
            }
            ViewBag.ErrorMessage = "Wrong username or password"; // Directly set the error message in ViewBag
            return View();
        }

        public ActionResult Register() => View();
        
        [HttpPost]
        public IActionResult Register(User user, IFormFile Image, string ConfirmPassword)
        {
            // Check if the username already exists
            var existingUser = db.Users.FirstOrDefault(u => u.UserName == user.UserName);
            if (existingUser != null)
            {
                TempData["ErrorMessage"] = "Username already exists. Please choose a different username.";
                return RedirectToAction("Register");
            }

            // Validate password length
            if (user.Password.Length < 6)
            {
                TempData["ErrorMessage"] = "Password must be at least 6 characters.";
                return RedirectToAction("Register");
            }

            // Validate password and confirm password match
            if (user.Password != ConfirmPassword)
            {
                TempData["ErrorMessage"] = "Password and Confirm Password must match.";
                return RedirectToAction("Register");
            }

            // Handle image upload (if applicable)
            try
            {
                if (Image != null && Image.Length > 0)
                {
                    var imagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                    if (!Directory.Exists(imagePath))
                    {
                        Directory.CreateDirectory(imagePath);
                    }

                    var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(Image.FileName)}";
                    var filePath = Path.Combine(imagePath, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        Image.CopyTo(stream);
                    }

                    user.ImagePath = $"/images/{fileName}";
                }
                else
                {
                    user.ImagePath = "/images/default-user.png";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Image upload failed: {ex.Message}";
                return RedirectToAction("Register");
            }

            // Save the user to the database
            db.Users.Add(user);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Registration successful. You can now log in.";
            return RedirectToAction("Login");
        }
        // GET: Account/ChangePassword
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // POST: Account/ChangePassword
        [HttpPost]
        public IActionResult ChangePassword(string OldPassword, string NewPassword, string ConfirmPassword)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["ErrorMessage"] = "Session expired. Please log in again.";
                return RedirectToAction("Login");
            }

            var user = db.Users.FirstOrDefault(u => u.UserId == userId.Value);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction("Login");
            }

            if (user.Password != OldPassword)
            {
                TempData["ErrorMessage"] = "Old password is incorrect.";
                return View();
            }

            if (NewPassword != ConfirmPassword)
            {
                TempData["ErrorMessage"] = "New password and confirm password do not match.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(NewPassword) || NewPassword.Length < 6)
            {
                TempData["ErrorMessage"] = "New password must be at least 6 characters.";
                return View();
            }

            user.Password = NewPassword;
            db.Users.Update(user);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Password changed successfully.";
            return RedirectToAction("Dashboard", "User");
        }

        public ActionResult Logout()
        {
            HttpContext.Session.Clear(); // Clear all session data
            return RedirectToAction("Login"); // Redirect to the login page
        }
    }
}
