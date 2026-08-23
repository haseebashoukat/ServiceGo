using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceGo.Data;
using ServiceGo.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json; // Ye line add karein
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace ServiceGo.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context; // Field
        private readonly IWebHostEnvironment _environment;


        // Yahan ye constructor hona CHAHIYE
        public HomeController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet]
        public IActionResult Register()
        {
            // TempData se data le kar ViewBag mein set karein
            ViewBag.ProviderId = TempData["ProviderId"];
            ViewBag.Email = TempData["Email"];

            // Agar TempData null hai (direct access), toh handling (optional)
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(Register model)
        {
            // 1. CNIC & Phone Format Validations
            var cnicRegex = @"^\d{5}-\d{7}-\d{1}$";
            if (string.IsNullOrWhiteSpace(model.CNIC) || !System.Text.RegularExpressions.Regex.IsMatch(model.CNIC, cnicRegex))
                ModelState.AddModelError("CNIC", "Invalid CNIC format.");

            var phoneRegex = @"^\+92\d{10}$";
            if (string.IsNullOrWhiteSpace(model.PhoneNumber) || !System.Text.RegularExpressions.Regex.IsMatch(model.PhoneNumber, phoneRegex))
                ModelState.AddModelError("PhoneNumber", "Invalid Phone format.");

            // ❌ ModelState.Remove wali lines yahan se bilkul khatam kar di gayi hain,
            // kyunke ab aapka Model khud Validate interface ke zariye condition manage kar raha hai.

            // 2. Model State Check (Detailed Error Debugging)
            if (!ModelState.IsValid)
            {
                var errorDetails = ModelState
                    .Where(x => x.Value.Errors.Count > 0)
                    .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) })
                    .ToList();

                return Json(new { success = false, message = "Validation Failed", details = errorDetails });
            }

            try
            {
                // 3. Saving Files (SaveFile method)
                if (model.CNICFrontInput != null)
                {
                    string res = await SaveFile(model.CNICFrontInput);
                    if (res != null && res.StartsWith("ERROR:")) return Json(new { success = false, message = res });
                    model.CNICFrontPath = res;
                }

                if (model.CNICBackInput != null)
                {
                    string res = await SaveFile(model.CNICBackInput);
                    if (res != null && res.StartsWith("ERROR:")) return Json(new { success = false, message = res });
                    model.CNICBackPath = res;
                }

                if (model.ProfileInput != null)
                {
                    string res = await SaveFile(model.ProfileInput);
                    if (res != null && res.StartsWith("ERROR:")) return Json(new { success = false, message = res });
                    model.ProfilePicPath = res;
                }

                if (model.Certificate != null)
                {
                    string res = await SaveFile(model.Certificate);
                    if (res != null && res.StartsWith("ERROR:")) return Json(new { success = false, message = res });
                    model.CertificatePath = res;
                }

                if (model.Affidavit != null)
                {
                    string res = await SaveFile(model.Affidavit);
                    if (res != null && res.StartsWith("ERROR:")) return Json(new { success = false, message = res });
                    model.AffidavitPath = res;
                }

                if (model.ProviderVideo != null)
                {
                    string res = await SaveFile(model.ProviderVideo);
                    if (res != null && res.StartsWith("ERROR:")) return Json(new { success = false, message = res });
                    model.VideoPath = res;
                }

                // 4. Save to Database
                _context.Register.Add(model);
                await _context.SaveChangesAsync();

                return Json(new { success = true, redirectUrl = Url.Action("RegistrationPending", "Home") });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "System Error: " + ex.Message });
            }
        }

        // Updated Safe Helper Method
        private async Task<string> SaveFile(IFormFile file)
        {
            if (file == null || file.Length == 0) return null;

            long maxFileSize = file.ContentType.Contains("video") ? 50 * 1024 * 1024 : 5 * 1024 * 1024;
            if (file.Length > maxFileSize)
                return $"ERROR: File {file.FileName} is too large.";

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".mp4", ".avi" };
            var extension = Path.GetExtension(file.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
                return "ERROR: Invalid file type.";

            string uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

            string uniqueFileName = Guid.NewGuid().ToString() + extension;
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return "/uploads/" + uniqueFileName;
        }
        [HttpGet]
        public IActionResult ProviderRegistrationStep1()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProviderRegistrationStep1(string Name, string Email, string Password, string ConfirmPassword)
        {
            // 1. Basic Validation
            if (string.IsNullOrEmpty(Name) || string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(Password) || string.IsNullOrEmpty(ConfirmPassword))
            {
                ModelState.AddModelError("", "Please fill in all required fields.");
                return View();
            }

            if (Password != ConfirmPassword)
            {
                ModelState.AddModelError("ConfirmPassword", "Passwords do not match.");
                return View();
            }

            // 2. Check if Provider exists and is Blocked
            _context.ChangeTracker.Clear();

            var existingProvider = await _context.ProviderSignup
                .FirstOrDefaultAsync(p => p.Email.ToLower() == Email.Trim().ToLower());

            if (existingProvider != null && existingProvider.Status == "Blocked")
            {
                ViewBag.ShowBlockedModal = true;
                ViewBag.BlockedReason = "Your account has been blocked by the administrator.";
                return View();
            }

            // 3. Email Duplication Check (Both Provider and Customer tables)
            var emailExistsInProvider = existingProvider != null;
            var emailExistsInCustomer = await _context.CustomerSignup.AnyAsync(c => c.Email.ToLower() == Email.ToLower());

            if (emailExistsInProvider || emailExistsInCustomer)
            {
                ModelState.AddModelError("Email", "This email address is already registered.");
                return View();
            }

            // 4. Saving New Provider (Original logic with Status = "Active")
            var newProvider = new ProviderSignup
            {
                Name = Name,
                Email = Email,
                Password = Password,
                Status = "Active"
            };

            _context.ProviderSignup.Add(newProvider);
            await _context.SaveChangesAsync();

            // 5. Redirect with TempData (Original logic)
            TempData["ProviderId"] = newProvider.Id;
            TempData["Email"] = Email;
            return RedirectToAction("Register");
        }

        [HttpGet]
        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUp(string Name, string Email, string Password, string ConfirmPassword)
        {
            // 1. Basic Validation
            if (string.IsNullOrEmpty(Name) || string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(Password) || string.IsNullOrEmpty(ConfirmPassword))
            {
                ModelState.AddModelError("", "Please fill in all required fields.");
                return View();
            }

            if (Password != ConfirmPassword)
            {
                ModelState.AddModelError("ConfirmPassword", "Passwords do not match.");
                return View();
            }

            // 2. Check if customer exists and is Blocked
            var existingCustomer = await _context.CustomerSignup
                .FirstOrDefaultAsync(c => c.Email.ToLower() == Email.Trim().ToLower());

            if (existingCustomer != null && existingCustomer.Status == "Blocked")
            {
                ViewBag.ShowBlockedModal = true;
                ViewBag.BlockedReason = "Your account has been blocked by the administrator.";
                return View();
            }

            // 3. Email Duplication Check (Both Customer and Provider tables)
            var emailExistsInCustomer = existingCustomer != null;
            var emailExistsInProvider = await _context.ProviderSignup.AnyAsync(p => p.Email.ToLower() == Email.ToLower());

            if (emailExistsInCustomer || emailExistsInProvider)
            {
                ModelState.AddModelError("Email", "This email address is already registered.");
                return View();
            }

            // 4. New Customer Creation (Sequence Customer ID: CUS-1, CUS-2...)
            int customerCount = await _context.CustomerSignup.CountAsync();
            string generatedCustomerCode = "CUS-" + (customerCount + 1);

            var newCustomer = new CustomerSignup
            {
                Name = Name,
                Email = Email,
                Password = Password,
                CustomerCode = generatedCustomerCode,
                Status = "Active"
            };

            _context.CustomerSignup.Add(newCustomer);
            await _context.SaveChangesAsync(); // Customer save ho gaya

            // 5. Handle Pending Booking
            var pendingBookingJson = HttpContext.Session.GetString("PendingBooking");
            if (!string.IsNullOrEmpty(pendingBookingJson))
            {
                try
                {
                    var pendingBooking = JsonSerializer.Deserialize<Booking>(pendingBookingJson);

                    if (pendingBooking != null)
                    {
                        pendingBooking.Id = 0; // DB auto-increment ke liye
                        pendingBooking.CustomerID = newCustomer.CustomerCode;
                        pendingBooking.CustomerEmail = Email;

                        // Unique Booking ID generate karein (Book-1, Book-2...)
                        int count = await _context.Booking.CountAsync();
                        pendingBooking.BookingId = "Book-" + (count + 1);

                        _context.Booking.Add(pendingBooking);
                        await _context.SaveChangesAsync(); // Booking save ho gayi

                        HttpContext.Session.Remove("PendingBooking"); // Session saaf kar dein
                    }
                }
                catch (Exception ex)
                {
                    // Agar error aaye to sirf session clear karein takay user stuck na ho
                    HttpContext.Session.Remove("PendingBooking");
                    Console.WriteLine("Booking Save Error: " + ex.Message);
                }
            }

            // 6. Session Setup
            HttpContext.Session.SetString("UserEmail", Email);
            HttpContext.Session.SetString("UserRole", "Customer");
            HttpContext.Session.SetInt32("UserId", newCustomer.Id);
            HttpContext.Session.SetString("UserCode", newCustomer.CustomerCode);

            // 7. Redirect to Dashboard
            return RedirectToAction("CusDashboard", "Customer");
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View(new Login());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(Login model)
        {
            if (!ModelState.IsValid) return View(model);

            // 1. Check Customer Table
            var customer = await _context.CustomerSignup
                .FirstOrDefaultAsync(c => c.Email.Trim().ToLower() == model.Email.Trim().ToLower() && c.Password == model.Password);

            if (customer != null)
            {
                HttpContext.Session.SetString("UserEmail", customer.Email);
                HttpContext.Session.SetString("UserRole", "Customer");
                HttpContext.Session.SetInt32("UserId", customer.Id);
                HttpContext.Session.SetString("UserCode", customer.CustomerCode);
                return RedirectToAction("CusDashboard", "Customer");
            }

            // 2. Check Provider Table (Signup)
            var providerSignup = await _context.ProviderSignup
                .FirstOrDefaultAsync(p => p.Email.Trim().ToLower() == model.Email.Trim().ToLower() && p.Password == model.Password);

            if (providerSignup != null)
            {
                // Provider Profile Check
                var providerProfile = await _context.Register
                    .FirstOrDefaultAsync(r => r.Email.Trim().ToLower() == model.Email.Trim().ToLower());

                if (providerProfile == null)
                {
                    ModelState.AddModelError("", "Profile not found. Please complete your initial registration.");
                    return View(model);
                }

                if (providerProfile.IsRejected == true)
                {
                    ViewBag.ShowRejectionModal = true;
                    ViewBag.RejectionReason = providerProfile.RejectionReason;
                    return View(model);
                }

                if (providerProfile.IsApproved == false)
                {
                    ModelState.AddModelError("", "Your account is not approved yet. Please wait.");
                    return View(model);
                }

                // Provider Login Successful
                HttpContext.Session.SetString("UserEmail", model.Email);
                HttpContext.Session.SetString("UserRole", "Provider");
                return RedirectToAction("Dashboard", "Provider");
            }

            // 3. Agar dono mein se kahin na mile
            ModelState.AddModelError("", "Invalid Email or Password.");
            return View(model);
        }
        public IActionResult ReRegistration()
        {
            ViewBag.RejectionReason = TempData["RejectionMessage"];
            ViewBag.Email = TempData["ProviderEmail"];
            return View();
        }

        [HttpGet]
        public IActionResult Forget()
        {
            return View(new Forget());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Forget(Forget model)
        {
            if (!ModelState.IsValid) return View(model);
            Random random = new Random();
            string generatedOtp = random.Next(1000, 9999).ToString();
            TempData["UserEmail"] = model.Email;
            TempData["SystemOtp"] = generatedOtp;
            return RedirectToAction("VerifyOtp");
        }
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult Choserole()
        {
            return View();
        }
        public IActionResult SearchResult(string city, string service)
        {
            // Yahan "Status" ki jagah "IsApproved" use karein
            var providers = _context.Register.Where(p => p.IsApproved == true).AsQueryable();

            if (!string.IsNullOrEmpty(city))
            {
                providers = providers.Where(p => p.City.Contains(city));
            }

            if (!string.IsNullOrEmpty(service))
            {
                providers = providers.Where(p => p.SelectedServices.Contains(service));
            }

            return View(providers.ToList());
        }



        public IActionResult ViewProfile(int id)
        {
            // Database se data fetch karein
            var provider = _context.Register.FirstOrDefault(p => p.Id == id);

            // Agar provider database mein nahi mila to Home page par redirect karein
            if (provider == null)
            {
                return RedirectToAction("Index", "Home");
            }
            // ViewProfile model mein data map karein
            var viewModel = new Viewprofile
            {
                ProviderId = provider.Id,
                FullName = provider.Name,
                ProfileImage = provider.ProfilePicPath,
                ProviderCode = provider.ProviderId,
                Rating = provider.Rating,
                ReviewsCount = provider.ReviewsCount,
                Status = provider.Status,
                ServiceCategory = provider.SelectedServices,
                ExperienceYears = provider.ExperienceList,
                ServiceType = provider.SelectedServiceTypes,
                WorkingDays = provider.AvailableDays,
                AvailableHours = provider.StartTime + " to " + provider.EndTime,
                CityHub = provider.City,
                ContactNumber = provider.PhoneNumber,

                // Locations mapping (Added .ToString() to prevent type conversion errors)
                ShopAddress = provider.ShopAddressInput,
                ShopLat = provider.ShopLat?.ToString(),
                ShopLng = provider.ShopLng?.ToString(),

                HomeAddress = provider.HomeAddressInput,
                HomeLat = provider.HomeLat?.ToString(),
                HomeLng = provider.HomeLng?.ToString()
            };

            return View(viewModel);
        }
        [HttpGet]
        public IActionResult Booking(int id)
        {
            // Provider ka data fetch karein taake check kar sakein ke wo exist karta hai ya nahi
            var provider = _context.Register.FirstOrDefault(p => p.Id == id);

            if (provider == null)
            {
                return RedirectToAction("Index", "Home");
            }

            // 1. Provider ki services ko comma (,) se split kar ke list bana rahe hain dropdown ke liye
            var servicesList = new List<string>();
            if (!string.IsNullOrEmpty(provider.SelectedServices))
            {
                servicesList = provider.SelectedServices.Split(',').Select(s => s.Trim()).ToList();
            }

            // 2. Provider ki service types ko comma (,) se split kar ke list bana rahe hain
            var serviceTypesList = new List<string>();
            if (!string.IsNullOrEmpty(provider.SelectedServiceTypes))
            {
                serviceTypesList = provider.SelectedServiceTypes.Split(',').Select(s => s.Trim()).ToList();
            }

            // Dropdown aur view ke liye ViewBag mein direct values set kar rahe hain (SelectList hata diya hai)
            ViewBag.ProviderServices = servicesList;
            ViewBag.ProviderServiceTypes = serviceTypesList;

            ViewBag.ProviderId = provider.Id;
            ViewBag.ProviderName = provider.Name;

            // Map aur addresses ke liye exact model properties pass ki ja rahi hain
            ViewBag.ShopLat = provider.ShopLat ?? 0;
            ViewBag.ShopLng = provider.ShopLng ?? 0;
            ViewBag.HomeLat = provider.HomeLat ?? 0;
            ViewBag.HomeLng = provider.HomeLng ?? 0;
            ViewBag.ShopAddress = provider.ShopAddressInput;
            ViewBag.HomeAddress = provider.HomeAddressInput;

            // View ko 'Booking' model chahiye isliye naya Booking object pass kar rahe hain
            var bookingModel = new Booking();

            return View(bookingModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitBooking(Booking model, IFormFile? ProblemImage)
        {
            try
            {
                // 1. Basic Validations (Email & Phone check)
                if (string.IsNullOrWhiteSpace(model.CustomerEmail))
                    return Json(new { success = false, message = "Email field cannot be empty." });

                if (string.IsNullOrWhiteSpace(model.CustomerPhone))
                    return Json(new { success = false, message = "Phone number field cannot be empty." });

                // 2. Check if customer exists
                var customer = await _context.CustomerSignup
                                            .FirstOrDefaultAsync(c => c.Email.ToLower() == model.CustomerEmail.Trim().ToLower());

                // Handle Image First (Taake agar naya ya purana user ho, image secure tarike se save ho jaye)
                string savedImagePath = null;
                if (ProblemImage != null && ProblemImage.Length > 0)
                {
                    var result = await SaveFile(ProblemImage);
                    if (result != null && result.StartsWith("ERROR:"))
                        return Json(new { success = false, message = result });
                    savedImagePath = result;
                }

                // 3. IF NEW USER (Needs Signup)
                if (customer == null)
                {
                    model.Id = 0;

                    // Agar image upload hui hai toh uska path temporarily session ke liye model mein set kar dein
                    model.ImagePath = savedImagePath;
                    model.ProblemImage = null; // Ignore IFormFile for JSON serialization

                    var bookingData = JsonSerializer.Serialize(model);
                    HttpContext.Session.SetString("PendingBooking", bookingData);

                    return Json(new { success = false, needsSignup = true, message = "Please sign up to complete your booking." });
                }

                // 4. IF EXISTING USER (Proceed with Booking)
                ModelState.Remove("BookingId");
                ModelState.Remove("CustomerID");

                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                    return Json(new { success = false, message = "Validation Failed: " + string.Join(", ", errors) });
                }

                // Assign saved image path if available
                if (!string.IsNullOrEmpty(savedImagePath))
                {
                    model.ImagePath = savedImagePath;
                }

                // Save Data (Booking ID format updated to Book-1, Book-2, etc.)
                model.Id = 0;
                int count = await _context.Booking.CountAsync();
                model.BookingId = "Book-" + (count + 1);
                model.CustomerID = customer.CustomerCode;

                _context.Booking.Add(model);
                await _context.SaveChangesAsync();

                // 5. IMPORTANT: Set Session for the existing user so dashboard works
                HttpContext.Session.SetString("UserEmail", customer.Email);
                HttpContext.Session.SetString("UserRole", "Customer");
                HttpContext.Session.SetString("UserCode", customer.CustomerCode);
                HttpContext.Session.SetInt32("UserId", customer.Id);

                return Json(new { success = true, bookingId = model.BookingId, redirectUrl = "/Customer/CusDashboard" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "System Error: " + ex.Message });
            }
        }
        public IActionResult Message(string senderId, string receiverId)
        {
            var chatHistory = new List<Message>
   {
    new Message { MessageId = 1, SenderId = "CUST-98421", ReceiverId = "PRO-1", SenderName = "Ali Khan", TextContent = "Assalam o Alaikum! Kia aap available ho?", IsFromCustomer = true, Timestamp = DateTime.Now.AddMinutes(-5) },
    new Message { MessageId = 2, SenderId = "PRO-1", ReceiverId = "CUST-98421", SenderName = "Ali Khan", TextContent = "Walikum Salam! Yes, I am available. How can I help you?", IsFromCustomer = false, Timestamp = DateTime.Now.AddMinutes(-3) }
   };
            ViewData["ProviderName"] = "Ali Khan";
            return View(chatHistory);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Terms()
        {
            return View();
        }

        [HttpGet]
        public IActionResult RegistrationPending()
        {
            return View();
        }
    }
}






