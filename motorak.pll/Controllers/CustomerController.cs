using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Motorak.BLL.ModelVM.Customer;
using Motorak.BLL.Services.Abstractions;
using Motorak.Utility;

namespace Motorak.PLL.Controllers
{
    public class CustomerController : Controller
    {
        private readonly ICustomerService _customerService;
        public CustomerController(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        // Only Admin can list all customers
        [Authorize(Roles = Seed.Role_Admin)]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var (status, message, customers) = await _customerService.GetAllCustomersAsync();
            if (!status || customers == null)
            {
                ViewBag.Error = message;
                return View("No Customers Found");
            }
            return View(customers);
        }

        // Any authenticated user can view a customer's details
        // (In real app you might restrict to the same user, but this is basic)
        [Authorize]
        public async Task<IActionResult> CustomerDetails(int id)
        {
            var (status, message, customer) = await _customerService.GetCustomerByIdAsync(id);
            if (!status || customer == null)
            {
                ViewBag.Error = message;
                return View("Customer Not Found");
            }
            return View(customer);
        }

        // Only Admin can create a new customer (usually through registration, but kept for admin)
        [Authorize(Roles = Seed.Role_Admin)]
        [HttpGet]
        public IActionResult Create() => View();

        [Authorize(Roles = Seed.Role_Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateCustomerModel model)
        {
            if (!ModelState.IsValid) return View(model);
            var (status, message) = await _customerService.CreateCustomerAsync(model);
            if (!status)
            {
                ModelState.AddModelError("", message);
                return View(model);
            }
            return RedirectToAction(nameof(Index));
        }

        // Only Admin can edit a customer (simplified for basic security)
        [Authorize(Roles = Seed.Role_Admin)]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var (status, message, customer) = await _customerService.GetCustomerByIdAsync(id);
            if (!status || customer == null)
            {
                ViewBag.Error = message;
                return View(message);
            }
            if (customer.IsDeleted)
            {
                ViewBag.Error = "This customer has been deleted.";
                return View("Customer Deleted");
            }
            var model = new EditCustomerModel
            {
                Id = customer.Id,
                Name = customer.Name,
                PhoneNumber = customer.PhoneNumber
            };
            return View(model);
        }

        [Authorize(Roles = Seed.Role_Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditCustomerModel model)
        {
            if (!ModelState.IsValid) return View(model);
            var (status, message) = await _customerService.EditCustomerAsync(model);
            if (!status)
            {
                ModelState.AddModelError("", message);
                return View(model);
            }
            return RedirectToAction(nameof(Index));
        }

        // Only Admin can delete a customer
        [Authorize(Roles = Seed.Role_Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var (status, message) = await _customerService.DeleteCustomerAsync(id);
            if (!status)
            {
                TempData["Error"] = "Could not delete Customer.";
                return RedirectToAction(nameof(Index));
            }
            TempData["Success"] = "Customer Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}