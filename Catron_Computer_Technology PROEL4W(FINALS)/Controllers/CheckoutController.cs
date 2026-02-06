using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Catron_Computer_Technology_PROEL4W_FINALS_.Data;
using Catron_Computer_Technology_PROEL4W_FINALS_.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Catron_Computer_Technology_PROEL4W_FINALS_.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CheckoutController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Checkout/Index
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult checkout()
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }


        // GET: Checkout/Payment
        public IActionResult Payment()
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var viewModel = new PaymentPageViewModel
            {
                OrderInput = new OrderInputModel()
            };

            return View(viewModel);
        }

        // POST: Checkout/ProcessPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(OrderInputModel model)
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                var viewModel = new PaymentPageViewModel
                {
                    OrderInput = model,
                    ErrorMessage = "Please fill in all required fields"
                };
                return View("Payment", viewModel);
            }

            // Validate payment method specific fields
            if (model.PaymentMethod == "Credit Card" || model.PaymentMethod == "Debit Card")
            {
                if (string.IsNullOrWhiteSpace(model.CardNumber) ||
                    string.IsNullOrWhiteSpace(model.ExpiryDate) ||
                    string.IsNullOrWhiteSpace(model.CVV))
                {
                    var viewModel = new PaymentPageViewModel
                    {
                        OrderInput = model,
                        ErrorMessage = "Please fill in all card details"
                    };
                    return View("Payment", viewModel);
                }

                // Validate card number (basic validation - 16 digits)
                if (model.CardNumber.Replace(" ", "").Length != 16)
                {
                    var viewModel = new PaymentPageViewModel
                    {
                        OrderInput = model,
                        ErrorMessage = "Invalid card number. Must be 16 digits."
                    };
                    return View("Payment", viewModel);
                }

                // Validate CVV (3 digits)
                if (model.CVV.Length != 3)
                {
                    var viewModel = new PaymentPageViewModel
                    {
                        OrderInput = model,
                        ErrorMessage = "Invalid CVV. Must be 3 digits."
                    };
                    return View("Payment", viewModel);
                }
            }
            else if (model.PaymentMethod == "G Cash")
            {
                if (string.IsNullOrWhiteSpace(model.GCashNumber))
                {
                    var viewModel = new PaymentPageViewModel
                    {
                        OrderInput = model,
                        ErrorMessage = "Please enter your GCash number"
                    };
                    return View("Payment", viewModel);
                }

                // Validate GCash number (11 digits for Philippines)
                if (model.GCashNumber.Replace(" ", "").Length != 11)
                {
                    var viewModel = new PaymentPageViewModel
                    {
                        OrderInput = model,
                        ErrorMessage = "Invalid GCash number. Must be 11 digits."
                    };
                    return View("Payment", viewModel);
                }
            }

            try
            {
                // Parse cart data from hidden field
                if (string.IsNullOrWhiteSpace(model.CartData))
                {
                    var viewModel = new PaymentPageViewModel
                    {
                        OrderInput = model,
                        ErrorMessage = "Your cart is empty"
                    };
                    return View("Payment", viewModel);
                }

                var cartItems = JsonSerializer.Deserialize<List<CartItem>>(model.CartData);
                if (cartItems == null || !cartItems.Any())
                {
                    var viewModel = new PaymentPageViewModel
                    {
                        OrderInput = model,
                        ErrorMessage = "Your cart is empty"
                    };
                    return View("Payment", viewModel);
                }

                // Calculate totals
                decimal subtotal = cartItems.Sum(item => item.Price * item.Quantity);
                decimal shippingFee = 150;
                decimal totalAmount = subtotal + shippingFee;

                // Generate order number
                string orderNumber = "ORD" + DateTime.Now.Ticks.ToString().Substring(8);

                // Create order
                var order = new Order
                {
                    OrderNumber = orderNumber,
                    UserId = userId.Value,
                    FullName = model.FullName,
                    Address = model.Address,
                    Landmark = model.Landmark,
                    Email = model.Email,
                    ContactNumber = model.ContactNumber,
                    PaymentMethod = model.PaymentMethod,
                    Subtotal = subtotal,
                    ShippingFee = shippingFee,
                    TotalAmount = totalAmount,
                    OrderStatus = "Pending",
                    OrderDate = DateTime.Now
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // Create order items
                foreach (var cartItem in cartItems)
                {
                    var orderItem = new OrderItem
                    {
                        OrderId = order.OrderId,
                        ProductId = cartItem.ProductId,
                        ProductTitle = cartItem.Title,
                        Price = cartItem.Price,
                        Quantity = cartItem.Quantity,
                        OptionSelected = cartItem.OptionSelected,
                        Subtotal = cartItem.Price * cartItem.Quantity
                    };

                    _context.OrderItems.Add(orderItem);
                }

                await _context.SaveChangesAsync();

                // Store order ID in session for confirmation page
                HttpContext.Session.SetInt32("LastOrderId", order.OrderId);
                HttpContext.Session.SetString("LastOrderNumber", order.OrderNumber);

                return RedirectToAction("OrderConfirmation");
            }
            catch (Exception ex)
            {
                var viewModel = new PaymentPageViewModel
                {
                    OrderInput = model,
                    ErrorMessage = "An error occurred while processing your order: " + ex.Message
                };
                return View("Payment", viewModel);
            }
        }

        // GET: Checkout/OrderConfirmation
        public async Task<IActionResult> OrderConfirmation()
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Get the last order ID from session
            var lastOrderId = HttpContext.Session.GetInt32("LastOrderId");
            if (lastOrderId == null)
            {
                return RedirectToAction("Index", "Products");
            }

            // Get the order details
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderId == lastOrderId.Value);

            if (order == null)
            {
                return RedirectToAction("Index", "Products");
            }

            // Clear the session data
            HttpContext.Session.Remove("LastOrderId");
            HttpContext.Session.Remove("LastOrderNumber");

            return View(order);
        }
    }

    #region Input Models and View Models

    public class OrderInputModel
    {
        [Required(ErrorMessage = "Full name is required")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Address is required")]
        public string Address { get; set; }

        public string Landmark { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Contact number is required")]
        [Phone(ErrorMessage = "Invalid phone number")]
        public string ContactNumber { get; set; }

        [Required(ErrorMessage = "Payment method is required")]
        public string PaymentMethod { get; set; }

        public string CartData { get; set; }

        // For Credit/Debit Card
        public string CardNumber { get; set; }
        public string ExpiryDate { get; set; }
        public string CVV { get; set; }

        // For GCash
        public string GCashNumber { get; set; }
    }

    public class PaymentPageViewModel
    {
        public OrderInputModel OrderInput { get; set; } = new OrderInputModel();
        public string ErrorMessage { get; set; }
        public string SuccessMessage { get; set; }
    }

    public class CartItem
    {
        public int ProductId { get; set; }
        public string Title { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string OptionSelected { get; set; }
        public string Image { get; set; }
    }

    #endregion
}