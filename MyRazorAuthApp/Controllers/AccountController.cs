using Microsoft.AspNetCore.Mvc;
using MyRazorAuthApp.Data;
using MyRazorAuthApp.Models;

namespace MyRazorAuthApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public AccountController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var existingUser = _context.Users.FirstOrDefault(x => x.Email == model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("", "This email is already registered.");
                return View(model);
            }

            string fileName = null;

            if (model.ProfilePhoto != null)
            {
                string uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");

                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                fileName = Guid.NewGuid().ToString() + Path.GetExtension(model.ProfilePhoto.FileName);
                string filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    model.ProfilePhoto.CopyTo(stream);
                }
            }

            var user = new AppUser
            {
                Name = model.Name,
                Surname = model.Surname,
                Address = model.Address,
                Email = model.Email,
                Password = model.Password,
                ProfilePhotoPath = fileName
            };

            _context.Users.Add(user);
            _context.SaveChanges();

            TempData["Success"] = "Registration completed successfully.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = _context.Users.FirstOrDefault(x =>
                x.Email == model.Email && x.Password == model.Password);

            if (user == null)
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View(model);
            }

            HttpContext.Session.SetString("UserEmail", user.Email);
            HttpContext.Session.SetString("UserName", user.Name + " " + user.Surname);

            return RedirectToAction("Index", "Home");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
        public IActionResult Users()
        {
            var users = _context.Users.ToList();

            string carouselFolder = Path.Combine(_environment.WebRootPath, "carousel");

            List<string> carouselImages = new List<string>();

            if (Directory.Exists(carouselFolder))
            {
                carouselImages = Directory.GetFiles(carouselFolder)
                    .Select(file => Path.GetFileName(file))
                    .ToList();
            }

            ViewBag.CarouselImages = carouselImages;

            return View(users);
        }

        [HttpPost]
        public IActionResult UploadCarouselImages(List<IFormFile> carouselImages)
        {
            string uploadsFolder = Path.Combine(_environment.WebRootPath, "carousel");

            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            if (carouselImages != null && carouselImages.Count > 0)
            {
                foreach (var image in carouselImages)
                {
                    if (image.Length > 0)
                    {
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName);
                        string filePath = Path.Combine(uploadsFolder, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            image.CopyTo(stream);
                        }
                    }
                }
            }

            return RedirectToAction("Users");
        }

    }
}