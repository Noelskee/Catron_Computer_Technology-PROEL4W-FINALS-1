using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Catron_Computer_Technology_PROEL4W_FINALS_.Data;
using Catron_Computer_Technology_PROEL4W_FINALS_.Models;
using Catron_Computer_Technology_PROEL4W_FINALS_.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace Catron_Computer_Technology_PROEL4W_FINALS_.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        #region Login and Registration Actions

        // GET: Account/Login
        public IActionResult Login()
        {
            var viewModel = new LoginPageViewModel();

            // Load messages from TempData
            if (TempData["Message"] != null)
            {
                var messageType = TempData["MessageType"]?.ToString();
                if (messageType == "success")
                {
                    viewModel.SuccessMessage = TempData["Message"].ToString();
                }
                else
                {
                    viewModel.ErrorMessage = TempData["Message"].ToString();
                }
            }

            return View(viewModel);
        }

        // POST: Account/Logout (from Login page)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult LogoutFromLogin()
        {
            // Clear all session data
            HttpContext.Session.Clear();

            // Set success message
            TempData["Message"] = "You have been successfully logged out.";
            TempData["MessageType"] = "success";

            return RedirectToAction("Login");
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginInputModel model)
        {
            try
            {
                // Validate inputs
                if (string.IsNullOrWhiteSpace(model.Username) ||
                    string.IsNullOrWhiteSpace(model.Password))
                {
                    var viewModel = new LoginPageViewModel
                    {
                        LoginInput = model,
                        ErrorMessage = "Please enter both username and password"
                    };
                    return View(viewModel);
                }

                // Find user
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == model.Username);

                if (user == null)
                {
                    var viewModel = new LoginPageViewModel
                    {
                        LoginInput = model,
                        ErrorMessage = "Invalid username or password"
                    };
                    return View(viewModel);
                }

                // Verify password
                if (!PasswordHasher.VerifyPassword(model.Password, user.PasswordHash))
                {
                    var viewModel = new LoginPageViewModel
                    {
                        LoginInput = model,
                        ErrorMessage = "Invalid username or password"
                    };
                    return View(viewModel);
                }

                // Check if active
                if (!user.IsActive)
                {
                    var viewModel = new LoginPageViewModel
                    {
                        LoginInput = model,
                        ErrorMessage = "Your account has been deactivated"
                    };
                    return View(viewModel);
                }

                // Update last login
                user.LastLoginAt = DateTime.Now;
                await _context.SaveChangesAsync();

                // Create session
                HttpContext.Session.SetInt32("UserId", user.UserId);
                HttpContext.Session.SetString("Username", user.Username);
                HttpContext.Session.SetString("Email", user.Email);
                HttpContext.Session.SetString("FirstName", user.FirstName ?? "");
                HttpContext.Session.SetString("LastName", user.LastName ?? "");

                // Redirect to products
                return RedirectToAction("Index", "Products");
            }
            catch (Exception ex)
            {
                var viewModel = new LoginPageViewModel
                {
                    LoginInput = model,
                    ErrorMessage = "Login error: " + ex.Message
                };
                return View(viewModel);
            }
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterInputModel model)
        {
            try
            {
                // Clear any previous messages
                TempData.Remove("Message");
                TempData.Remove("MessageType");

                // Validate username
                if (string.IsNullOrWhiteSpace(model.Username))
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Username is required"
                    };
                    return View("Login", viewModel);
                }

                if (model.Username.Length < 3)
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Username must be at least 3 characters"
                    };
                    return View("Login", viewModel);
                }

                if (model.Username.Length > 50)
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Username must be less than 50 characters"
                    };
                    return View("Login", viewModel);
                }

                // Validate email
                if (string.IsNullOrWhiteSpace(model.Email))
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Email is required"
                    };
                    return View("Login", viewModel);
                }

                // Basic email validation
                if (!model.Email.Contains("@") || !model.Email.Contains("."))
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Please enter a valid email address"
                    };
                    return View("Login", viewModel);
                }

                // Validate password
                if (string.IsNullOrWhiteSpace(model.Password))
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Password is required"
                    };
                    return View("Login", viewModel);
                }

                if (model.Password.Length < 6)
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Password must be at least 6 characters"
                    };
                    return View("Login", viewModel);
                }

                // Check password strength
                bool hasUppercase = false;
                bool hasLowercase = false;
                bool hasNumber = false;
                bool hasSpecial = false;

                foreach (char c in model.Password)
                {
                    if (char.IsUpper(c)) hasUppercase = true;
                    if (char.IsLower(c)) hasLowercase = true;
                    if (char.IsDigit(c)) hasNumber = true;
                    if ("@$!%*?&".Contains(c)) hasSpecial = true;
                }

                if (!hasUppercase || !hasLowercase || !hasNumber || !hasSpecial)
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Password must contain uppercase, lowercase, number, and special character (@$!%*?&)"
                    };
                    return View("Login", viewModel);
                }

                // Validate confirm password
                if (string.IsNullOrWhiteSpace(model.ConfirmPassword))
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Please confirm your password"
                    };
                    return View("Login", viewModel);
                }

                if (model.Password != model.ConfirmPassword)
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Passwords do not match"
                    };
                    return View("Login", viewModel);
                }

                // Check if username already exists
                var existingUser = await _context.Users
                    .AnyAsync(u => u.Username == model.Username);

                if (existingUser)
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Username already exists. Please choose a different username."
                    };
                    return View("Login", viewModel);
                }

                // Check if email already exists
                var existingEmail = await _context.Users
                    .AnyAsync(u => u.Email == model.Email);

                if (existingEmail)
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Email already registered. Please use a different email."
                    };
                    return View("Login", viewModel);
                }

                // Create new user
                var newUser = new User
                {
                    Username = model.Username.Trim(),
                    Email = model.Email.Trim(),
                    FirstName = string.IsNullOrWhiteSpace(model.FirstName) ? null : model.FirstName.Trim(),
                    LastName = string.IsNullOrWhiteSpace(model.LastName) ? null : model.LastName.Trim(),
                    PasswordHash = PasswordHasher.HashPassword(model.Password),
                    CreatedAt = DateTime.Now,
                    IsActive = true
                };

                // Add to database
                _context.Users.Add(newUser);

                // Save changes
                int result = await _context.SaveChangesAsync();

                if (result > 0)
                {
                    // Success - clear the ShowRegister flag
                    TempData.Remove("ShowRegister");

                    // Set success message
                    TempData["Message"] = "Account created successfully! Please login with your credentials.";
                    TempData["MessageType"] = "success";

                    return RedirectToAction("Login");
                }
                else
                {
                    TempData["ShowRegister"] = "true";
                    var viewModel = new LoginPageViewModel
                    {
                        RegisterInput = model,
                        ErrorMessage = "Failed to save user to database. Please try again."
                    };
                    return View("Login", viewModel);
                }
            }
            catch (DbUpdateException dbEx)
            {
                TempData["ShowRegister"] = "true";
                var viewModel = new LoginPageViewModel
                {
                    RegisterInput = model,
                    ErrorMessage = "Database error: " + (dbEx.InnerException?.Message ?? dbEx.Message)
                };
                return View("Login", viewModel);
            }
            catch (Exception ex)
            {
                TempData["ShowRegister"] = "true";
                var viewModel = new LoginPageViewModel
                {
                    RegisterInput = model,
                    ErrorMessage = "Error: " + ex.Message
                };
                return View("Login", viewModel);
            }
        }

        // POST: Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            // Clear all session data
            HttpContext.Session.Clear();

            // Set success message
            TempData["Message"] = "You have been successfully logged out.";
            TempData["MessageType"] = "success";

            return RedirectToAction("Login");
        }

        #endregion

        #region My Orders Actions

        // GET: Account/MyOrders
        public async Task<IActionResult> MyOrders()
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            try
            {
                // Get all orders for this user with order items and products
                var orders = await _context.Orders
                    .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                    .Where(o => o.UserId == userId.Value)
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();

                // Load messages from TempData
                if (TempData["Message"] != null)
                {
                    ViewBag.Message = TempData["Message"].ToString();
                    ViewBag.MessageType = TempData["MessageType"]?.ToString() ?? "info";
                }

                return View(orders);
            }
            catch (Exception ex)
            {
                ViewBag.Message = "Error loading orders: " + ex.Message;
                ViewBag.MessageType = "error";
                return View(new List<Order>());
            }
        }

        // POST: Account/CancelOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int orderId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            try
            {
                var order = await _context.Orders
                    .FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId.Value);

                if (order == null)
                {
                    TempData["Message"] = "Order not found.";
                    TempData["MessageType"] = "error";
                    return RedirectToAction("MyOrders");
                }

                if (order.OrderStatus == "Delivered" || order.OrderStatus == "Cancelled")
                {
                    TempData["Message"] = "Cannot cancel this order.";
                    TempData["MessageType"] = "error";
                    return RedirectToAction("MyOrders");
                }

                order.OrderStatus = "Cancelled";
                await _context.SaveChangesAsync();

                TempData["Message"] = "Order cancelled successfully.";
                TempData["MessageType"] = "success";
                return RedirectToAction("MyOrders");
            }
            catch (Exception ex)
            {
                TempData["Message"] = "Error cancelling order: " + ex.Message;
                TempData["MessageType"] = "error";
                return RedirectToAction("MyOrders");
            }
        }

        #endregion

        #region My Profile Actions

        // GET: Account/MyProfile
        public async Task<IActionResult> MyProfile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            var currentUser = await _context.Users.FindAsync(userId.Value);
            if (currentUser == null)
            {
                return RedirectToAction("Login");
            }

            // Load messages from TempData
            if (TempData["Message"] != null)
            {
                ViewBag.Message = TempData["Message"].ToString();
                ViewBag.MessageType = TempData["MessageType"]?.ToString() ?? "info";
            }

            // Create view model
            var viewModel = new MyProfileViewModel
            {
                CurrentUser = currentUser,
                ProfileInput = new ProfileInputModel
                {
                    Username = currentUser.Username,
                    Email = currentUser.Email,
                    FirstName = currentUser.FirstName,
                    LastName = currentUser.LastName
                }
            };

            return View(viewModel);
        }

        // POST: Account/UpdateProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(ProfileInputModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            var currentUser = await _context.Users.FindAsync(userId.Value);
            if (currentUser == null)
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Message = "Please correct the errors in the form.";
                ViewBag.MessageType = "error";

                var viewModel = new MyProfileViewModel
                {
                    CurrentUser = currentUser,
                    ProfileInput = model
                };
                return View("MyProfile", viewModel);
            }

            try
            {
                // Check if username is taken by another user
                if (model.Username != currentUser.Username)
                {
                    var existingUser = await _context.Users
                        .AnyAsync(u => u.Username == model.Username && u.UserId != userId.Value);

                    if (existingUser)
                    {
                        ViewBag.Message = "Username is already taken.";
                        ViewBag.MessageType = "error";

                        var viewModel = new MyProfileViewModel
                        {
                            CurrentUser = currentUser,
                            ProfileInput = model
                        };
                        return View("MyProfile", viewModel);
                    }
                }

                // Check if email is taken by another user
                if (model.Email != currentUser.Email)
                {
                    var existingEmail = await _context.Users
                        .AnyAsync(u => u.Email == model.Email && u.UserId != userId.Value);

                    if (existingEmail)
                    {
                        ViewBag.Message = "Email is already registered.";
                        ViewBag.MessageType = "error";

                        var viewModel = new MyProfileViewModel
                        {
                            CurrentUser = currentUser,
                            ProfileInput = model
                        };
                        return View("MyProfile", viewModel);
                    }
                }

                // Update user profile
                currentUser.Username = model.Username;
                currentUser.Email = model.Email;
                currentUser.FirstName = model.FirstName;
                currentUser.LastName = model.LastName;

                await _context.SaveChangesAsync();

                // Update session
                HttpContext.Session.SetString("Username", currentUser.Username);
                HttpContext.Session.SetString("Email", currentUser.Email);
                HttpContext.Session.SetString("FirstName", currentUser.FirstName ?? "");
                HttpContext.Session.SetString("LastName", currentUser.LastName ?? "");

                TempData["Message"] = "Profile updated successfully!";
                TempData["MessageType"] = "success";

                return RedirectToAction("MyProfile");
            }
            catch (Exception ex)
            {
                ViewBag.Message = "Error updating profile: " + ex.Message;
                ViewBag.MessageType = "error";

                var viewModel = new MyProfileViewModel
                {
                    CurrentUser = currentUser,
                    ProfileInput = model
                };
                return View("MyProfile", viewModel);
            }
        }

        // POST: Account/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(PasswordInputModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            var currentUser = await _context.Users.FindAsync(userId.Value);
            if (currentUser == null)
            {
                return RedirectToAction("Login");
            }

            if (model == null || string.IsNullOrWhiteSpace(model.CurrentPassword))
            {
                TempData["Message"] = "Please enter your current password.";
                TempData["MessageType"] = "error";
                return RedirectToAction("MyProfile");
            }

            // Verify current password
            if (!PasswordHasher.VerifyPassword(model.CurrentPassword, currentUser.PasswordHash))
            {
                TempData["Message"] = "Current password is incorrect.";
                TempData["MessageType"] = "error";
                return RedirectToAction("MyProfile");
            }

            // Validate new password
            if (string.IsNullOrWhiteSpace(model.NewPassword) || model.NewPassword.Length < 6)
            {
                TempData["Message"] = "New password must be at least 6 characters.";
                TempData["MessageType"] = "error";
                return RedirectToAction("MyProfile");
            }

            if (model.NewPassword != model.ConfirmNewPassword)
            {
                TempData["Message"] = "New passwords do not match.";
                TempData["MessageType"] = "error";
                return RedirectToAction("MyProfile");
            }

            // Check password strength
            bool hasUppercase = false;
            bool hasLowercase = false;
            bool hasNumber = false;
            bool hasSpecial = false;

            foreach (char c in model.NewPassword)
            {
                if (char.IsUpper(c)) hasUppercase = true;
                if (char.IsLower(c)) hasLowercase = true;
                if (char.IsDigit(c)) hasNumber = true;
                if ("@$!%*?&".Contains(c)) hasSpecial = true;
            }

            if (!hasUppercase || !hasLowercase || !hasNumber || !hasSpecial)
            {
                TempData["Message"] = "Password must contain uppercase, lowercase, number, and special character (@$!%*?&)";
                TempData["MessageType"] = "error";
                return RedirectToAction("MyProfile");
            }

            try
            {
                // Update password
                currentUser.PasswordHash = PasswordHasher.HashPassword(model.NewPassword);
                await _context.SaveChangesAsync();

                TempData["Message"] = "Password changed successfully!";
                TempData["MessageType"] = "success";

                return RedirectToAction("MyProfile");
            }
            catch (Exception ex)
            {
                TempData["Message"] = "Error changing password: " + ex.Message;
                TempData["MessageType"] = "error";
                return RedirectToAction("MyProfile");
            }
        }

        #endregion

        #region Wishlist Actions

        // GET: Account/Wishlist
        public IActionResult Wishlist()
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            // Load messages from TempData
            if (TempData["Message"] != null)
            {
                ViewBag.Message = TempData["Message"].ToString();
                ViewBag.MessageType = TempData["MessageType"]?.ToString() ?? "info";
            }

            return View();
        }

        #endregion

        #region Settings Actions

        // GET: Account/Settings
        public IActionResult Settings()
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            // Load messages from TempData
            if (TempData["Message"] != null)
            {
                ViewBag.Message = TempData["Message"].ToString();
                ViewBag.MessageType = TempData["MessageType"]?.ToString() ?? "info";
            }

            return View();
        }

        #endregion
    }

    #region Input Models and View Models

    public class LoginInputModel
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public class RegisterInputModel
    {
        public string Username { get; set; }
        public string Email { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
    }

    public class LoginPageViewModel
    {
        public LoginInputModel LoginInput { get; set; } = new LoginInputModel();
        public RegisterInputModel RegisterInput { get; set; } = new RegisterInputModel();
        public string SuccessMessage { get; set; }
        public string ErrorMessage { get; set; }
    }

    public class ProfileInputModel
    {
        [Required]
        [StringLength(50, MinimumLength = 3)]
        public string Username { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [StringLength(50)]
        public string FirstName { get; set; }

        [StringLength(50)]
        public string LastName { get; set; }
    }

    public class PasswordInputModel
    {
        [Required]
        public string CurrentPassword { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 6)]
        public string NewPassword { get; set; }

        [Required]
        [Compare("NewPassword")]
        public string ConfirmNewPassword { get; set; }
    }

    public class MyProfileViewModel
    {
        public User CurrentUser { get; set; }
        public ProfileInputModel ProfileInput { get; set; }
        public PasswordInputModel PasswordInput { get; set; }
    }

    #endregion
}