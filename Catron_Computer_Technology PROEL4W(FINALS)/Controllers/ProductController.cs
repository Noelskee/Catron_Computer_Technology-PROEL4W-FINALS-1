using System.Diagnostics;
using Catron_Computer_Technology_PROEL4W_FINALS_.Models;
using Microsoft.AspNetCore.Mvc;

namespace Catron_Computer_Technology_PROEL4W_FINALS_.Controllers
{
    public class ProductController : Controller
    {
        
        private readonly ILogger<ProductController> _logger;

        public ProductController(ILogger<ProductController> logger)
        {
            _logger = logger;   
            

        }
        public IActionResult Products()
        {
            return View();
        }

        public IActionResult ProductOverview() 
        {
            return View();
        }
    }
}
