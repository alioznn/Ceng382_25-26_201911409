using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyRazorAuthApp.Data;
using MyRazorAuthApp.Models;

namespace MyRazorAuthApp.Controllers
{
    public class ShipperController : Controller
    {
        private readonly AppDbContext _context;

        public ShipperController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var shippers = _context.Shippers
                .Include(s => s.ContactInfos.Where(c => c.IsActive))
                .ToList();

            return View(shippers);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Create(Shipper shipper)
        {
            if (!ModelState.IsValid)
            {
                return View(shipper);
            }

            _context.Shippers.Add(shipper);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }
        [HttpGet]
        public IActionResult AddContact(int shipperId)
        {
            var contact = new ContactInfo
            {
                ShipperId = shipperId
            };

            return View(contact);
        }

        [HttpPost]
        public IActionResult AddContact(ContactInfo contact)
        {
            if (!ModelState.IsValid)
                return View(contact);

            _context.ContactInfos.Add(contact);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }
        public IActionResult SoftDeleteContact(int id)
        {
            var contact = _context.ContactInfos.FirstOrDefault(x => x.Id == id);

            if (contact != null)
            {
                contact.IsActive = false;
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        public IActionResult HardDeleteContact(int id)
        {
            var contact = _context.ContactInfos.FirstOrDefault(x => x.Id == id);

            if (contact != null)
            {
                _context.ContactInfos.Remove(contact);
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }
        [HttpGet]
        public IActionResult EditContact(int id)
        {
            var contact = _context.ContactInfos.FirstOrDefault(x => x.Id == id);

            if (contact == null)
                return RedirectToAction("Index");

            return View(contact);
        }

        [HttpPost]
        public IActionResult EditContact(ContactInfo contact)
        {
            if (!ModelState.IsValid)
                return View(contact);

            _context.ContactInfos.Update(contact);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }
    }
}