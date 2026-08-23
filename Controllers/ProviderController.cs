using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceGo.Data;
using ServiceGo.Models;
using System.Linq;

namespace ServiceGo.Controllers
{
    public class ProviderController : Controller
    {
        private readonly AppDbContext _context;

        public ProviderController(AppDbContext context)
        {
            _context = context;
        }


        // 1. Dashboard Action: Logged-in provider ki profile load karna
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            // Session se logged-in user ki email nikalna
            var providerEmail = HttpContext.Session.GetString("UserEmail");

            Register providerFromDb = null;

            if (!string.IsNullOrEmpty(providerEmail))
            {
                // Session email ke zariye database se provider dhoondna
                providerFromDb = await _context.Register
                    .FirstOrDefaultAsync(p => p.Email == providerEmail && p.Role == "Provider");
            }

            var providerProfile = new ProviderProfile();

            if (providerFromDb != null)
            {
                providerProfile.ProviderId = "PRO-" + providerFromDb.Id;
                providerProfile.FullName = providerFromDb.Name;
                providerProfile.Location = providerFromDb.LocalAddress ?? providerFromDb.City;
                providerProfile.Phone = providerFromDb.PhoneNumber;
                providerProfile.Email = providerFromDb.Email;

                // ✅ YAHAN CHANGE KIYA HAI: 0 ki bajaye Register table se real WalletBalance uthaye ga
                providerProfile.WalletBalance = providerFromDb.WalletBalance;

                providerProfile.PendingApprovalsCount = await _context.Booking
                    .CountAsync(b => b.ProviderId == providerFromDb.Id && (b.Status == "Pending" || b.Status == null));
            }
            else
            {
                // Fallback agar session na ho ya provider database mein na miley
                providerProfile.ProviderId = "PRO-4";
                providerProfile.FullName = "Aiza Khan";
                providerProfile.Location = "Rawalpindi, Pakistan";
                providerProfile.Phone = "+92-0000000000";
                providerProfile.Email = providerEmail ?? "aiza@gmail.com";
                providerProfile.WalletBalance = 0;
                providerProfile.PendingApprovalsCount = 0;
            }

            return View(providerProfile);
        }
        // 2. API Endpoint: Logged-in provider ki active booking requests JSON format mein bhejna
        [HttpGet]
        public async Task<JsonResult> GetActiveJobs()
        {
            var providerEmail = HttpContext.Session.GetString("UserEmail");
            int providerId = 0;

            if (!string.IsNullOrEmpty(providerEmail))
            {
                var provider = await _context.Register
                    .FirstOrDefaultAsync(p => p.Email == providerEmail && p.Role == "Provider");

                if (provider != null)
                {
                    providerId = provider.Id;
                }
            }

            if (providerId == 0)
            {
                return Json(new List<ProviderDashboardViewModel>());
            }

            var activeJobs = await _context.Booking
                .Where(j => j.ProviderId == providerId && (j.Status == "Pending" || j.Status == null))
                .Select(j => new ProviderDashboardViewModel
                {
                    Id = j.Id,
                    CustomerFormattedId = "CUS-" + j.CustomerID,
                    CustomerName = j.CustomerName,
                    Phone = j.CustomerPhone,
                    ServiceName = j.ServiceName,
                    ServiceType = j.ServiceType,
                    IssueDescription = j.ProblemDetails,
                    ImageUrl = j.ImagePath,
                    Location = j.Address,
                    LiveLocationUrl = "https://maps.google.com/?q=" + j.Coordinates,
                    Distance = !string.IsNullOrEmpty(j.Distance) ? j.Distance : "0",
                    VisitCharge = !string.IsNullOrEmpty(j.VisitCharges) ? Convert.ToDecimal(j.VisitCharges).ToString() : "0",
                    Commission = !string.IsNullOrEmpty(j.PlatformCommission) ? Convert.ToDecimal(j.PlatformCommission).ToString() : "0",
                    Date = j.BookingDate.ToString("yyyy-MM-dd"),
                    Time = j.BookingTime,
                    HasRescheduleRequest = false,
                    ReqDate = "",
                    ReqTime = ""
                })
                .ToListAsync();

            return Json(activeJobs);
        }

        // 3. POST: Submit Wallet Request (Yeh data WalletRequests table mein save karega)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitWalletRequest(decimal Amount, IFormFile receiptImage)
        {
            var providerEmail = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(providerEmail))
            {
                return RedirectToAction("Login", "Account");
            }

            var providerFromDb = await _context.Register
                .FirstOrDefaultAsync(p => p.Email == providerEmail && p.Role == "Provider");

            if (providerFromDb == null)
            {
                return RedirectToAction("Login", "Account");
            }

            string uniqueFileName = null;

            if (receiptImage != null && receiptImage.Length > 0)
            {
                string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/receipts");

                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(receiptImage.FileName);
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await receiptImage.CopyToAsync(fileStream);
                }
            }

            var walletRequest = new WalletRequest
            {
                ProviderId = providerFromDb.Id,
                ProviderName = providerFromDb.Name ?? "Provider", // Yahan 'FullName' ki jagah 'Name' kar diya gaya hai
                Amount = Amount,
                ReceiptImagePath = uniqueFileName != null ? "/uploads/receipts/" + uniqueFileName : null,
                Status = "Pending",
                RequestDate = DateTime.Now
            };

            _context.WalletRequests.Add(walletRequest);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Wallet request submitted successfully!";
            return RedirectToAction("Dashboard");
        }
        // --- 1. PROFILE PAGE LOAD & DATA FETCH (GET) ---
        [HttpGet]
        public IActionResult Profile()
        {
            string loggedInEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(loggedInEmail))
            {
                loggedInEmail = User.Identity?.Name;
            }

            if (string.IsNullOrEmpty(loggedInEmail))
            {
                return RedirectToAction("login", "Home");
            }

            // Database se logged-in user ka data fetch karein
            var provider = _context.Register.FirstOrDefault(p => p.Email == loggedInEmail);
            if (provider == null)
            {
                return NotFound();
            }

            // Register model ka data same matching properties ke sath ProviderProfile view model mein map karein
            var model = new ProviderProfile
            {
                Id = provider.Id,
                ProviderId = provider.ProviderId,
                Name = provider.Name,
                FatherName = provider.FatherName,
                Email = provider.Email,
                CNIC = provider.CNIC,
                PhoneNumber = provider.PhoneNumber,
                City = provider.City,
                LocalAddress = provider.LocalAddress,
                PermanentAddress = provider.PermanentAddress,

                SelectedServices = provider.SelectedServices,
                SelectedServiceTypes = provider.SelectedServiceTypes,
                ExperienceList = provider.ExperienceList,

                ShopAddressInput = provider.ShopAddressInput,
                ShopLat = provider.ShopLat,
                ShopLng = provider.ShopLng,

                HomeAddressInput = provider.HomeAddressInput,
                HomeLat = provider.HomeLat,
                HomeLng = provider.HomeLng,

                AvailableDays = provider.AvailableDays ?? string.Empty,
                StartTime = provider.StartTime,
                EndTime = provider.EndTime,

                // Existing Files Paths mapping for preview
                ProfilePicPath = provider.ProfilePicPath,
                CNICFrontPath = provider.CNICFrontPath,
                CNICBackPath = provider.CNICBackPath,
                CertificatePath = provider.CertificatePath,
                AffidavitPath = provider.AffidavitPath,
                VideoPath = provider.VideoPath,

                // Additional Info
                Status = provider.Status,
                Rating = provider.Rating,
                ReviewsCount = provider.ReviewsCount
            };

            return View(model);
        }

        // --- 2. PROFILE UPDATE (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProviderProfile model)
        {
            string loggedInEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(loggedInEmail))
            {
                loggedInEmail = User.Identity?.Name;
            }

            if (string.IsNullOrEmpty(loggedInEmail))
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return Json(new { success = false, message = "Session expired. Please login again." });
                }
                return RedirectToAction("login", "Home");
            }

            var provider = _context.Register.FirstOrDefault(p => p.Email == loggedInEmail);
            if (provider == null)
            {
                return NotFound();
            }

            // --- Data Mapping (Exact Match Properties) ---
            provider.Name = model.Name;
            provider.FatherName = model.FatherName;
            provider.CNIC = model.CNIC;
            provider.PhoneNumber = model.PhoneNumber;
            provider.City = model.City;
            provider.LocalAddress = model.LocalAddress;
            provider.PermanentAddress = model.PermanentAddress;
            provider.SelectedServices = model.SelectedServices;
            provider.SelectedServiceTypes = model.SelectedServiceTypes;
            provider.ExperienceList = model.ExperienceList;

            provider.ShopAddressInput = model.ShopAddressInput;
            provider.ShopLat = model.ShopLat;
            provider.ShopLng = model.ShopLng;

            provider.HomeAddressInput = model.HomeAddressInput;
            provider.HomeLat = model.HomeLat;
            provider.HomeLng = model.HomeLng;

            provider.AvailableDays = model.AvailableDays;
            provider.StartTime = model.StartTime;
            provider.EndTime = model.EndTime;

            // --- File Uploads Handling ---
            string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            async Task<string> SaveFileAsync(IFormFile file)
            {
                if (file == null || file.Length == 0) return null;
                string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(file.FileName);
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }
                return "/uploads/" + uniqueFileName;
            }

            if (model.ProfileInput != null)
                provider.ProfilePicPath = await SaveFileAsync(model.ProfileInput);

            if (model.CNICFrontInput != null)
                provider.CNICFrontPath = await SaveFileAsync(model.CNICFrontInput);

            if (model.CNICBackInput != null)
                provider.CNICBackPath = await SaveFileAsync(model.CNICBackInput);

            if (model.Certificate != null)
                provider.CertificatePath = await SaveFileAsync(model.Certificate);

            if (model.Affidavit != null)
                provider.AffidavitPath = await SaveFileAsync(model.Affidavit);

            if (model.ProviderVideo != null)
                provider.VideoPath = await SaveFileAsync(model.ProviderVideo);

            // Database Update & Save
            _context.Register.Update(provider);
            await _context.SaveChangesAsync();

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.ContentType?.Contains("multipart/form-data") == true)
            {
                return Json(new { success = true, message = "Profile updated successfully!" });
            }

            TempData["SuccessMessage"] = "Profile updated successfully!";
            return RedirectToAction("Profile");
        }
        [HttpGet]
        public async Task<IActionResult> History()
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login", "Home");

            // Provider ki table (Register) se current logged-in provider ka record nikalain
            var provider = await _context.Register.FirstOrDefaultAsync(p => p.Email == email);
            if (provider == null) return RedirectToAction("Login", "Home");

            // Provider ki history mein sirf wo bookings aayengi jo Completed ya Cancelled hain aur is Provider ki hain
            var historyList = await _context.Booking
                .Where(b => b.ProviderId == provider.Id && (b.Status == "Completed" || b.Status == "Cancelled"))
                .OrderByDescending(b => b.Id)
                .ToListAsync();

            // Agar booking mein CustomerName missing ho toh CustomerSignup table se utha lein
            foreach (var item in historyList)
            {
                if (string.IsNullOrEmpty(item.CustomerName) && !string.IsNullOrEmpty(item.CustomerID))
                {
                    var cust = await _context.CustomerSignup.FirstOrDefaultAsync(c => c.CustomerCode == item.CustomerID);
                    if (cust != null)
                    {
                        item.CustomerName = cust.Name;
                    }
                }
            }

            return View(historyList);
        }
        public IActionResult RatingFeedback()
        {
            return View();
        }
     

        [HttpGet]
        public async Task<IActionResult> Messages(string customerCode, string customerName)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
            {
                return RedirectToAction("Login", "Home");
            }

            var provider = await _context.Register.FirstOrDefaultAsync(r => r.Email == email);
            if (provider == null)
            {
                return RedirectToAction("Login", "Home");
            }

            string providerIdStr = provider.Id.ToString();
            string providerCodeFormatted = "PRO-" + provider.Id;

            // Provider ke sath tamam messages fetch karna (bheje ya mosool hue)
            var allMessages = await _context.Messages
                .Where(m => m.SenderId == providerIdStr || m.ReceiverId == providerIdStr ||
                            m.SenderId == providerCodeFormatted || m.ReceiverId == providerCodeFormatted)
                .ToListAsync();

            // Dusri taraf ke tamam unique IDs/Codes nikalna
            var customerCodes = allMessages
                .Select(m => (m.SenderId == providerIdStr || m.SenderId == providerCodeFormatted) ? m.ReceiverId : m.SenderId)
                .Where(id => !string.IsNullOrEmpty(id) && id != providerIdStr && id != providerCodeFormatted)
                .Distinct()
                .ToList();

            if (!string.IsNullOrEmpty(customerCode) && !customerCodes.Contains(customerCode))
            {
                customerCodes.Add(customerCode);
            }

            var chatsData = new List<object>();
            foreach (var cCode in customerCodes)
            {
                string cName = "Customer";

                var customerInfo = await _context.CustomerSignup
                    .FirstOrDefaultAsync(c => c.CustomerCode == cCode || c.Id.ToString() == cCode);

                if (customerInfo != null)
                {
                    cName = customerInfo.Name;
                }
                else
                {
                    var regInfo = await _context.Register
                        .FirstOrDefaultAsync(r => r.Id.ToString() == cCode || r.ProviderId == cCode);
                    if (regInfo != null)
                    {
                        cName = regInfo.Name;
                    }
                    else if (cCode == customerCode && !string.IsNullOrEmpty(customerName))
                    {
                        cName = Uri.UnescapeDataString(customerName);
                    }
                }

                chatsData.Add(new
                {
                    CustomerId = cCode,
                    CustomerName = cName
                });
            }

            ViewBag.Chats = chatsData;
            ViewBag.ActiveCustomerCode = customerCode ?? "";

            string activeCustomerName = "Select a chat";
            List<Message> activeMessages = new List<Message>();

            if (!string.IsNullOrEmpty(customerCode))
            {
                activeMessages = allMessages
                    .Where(m => ((m.SenderId == providerIdStr || m.SenderId == providerCodeFormatted) && m.ReceiverId == customerCode) ||
                                (m.SenderId == customerCode && (m.ReceiverId == providerIdStr || m.ReceiverId == providerCodeFormatted)))
                    .OrderBy(m => m.Timestamp)
                    .ToList();

                var activeMatch = chatsData.FirstOrDefault(c => ((dynamic)c).CustomerId == customerCode);
                if (activeMatch != null)
                {
                    activeCustomerName = ((dynamic)activeMatch).CustomerName;
                }
                else if (!string.IsNullOrEmpty(customerName))
                {
                    activeCustomerName = Uri.UnescapeDataString(customerName);
                }
            }

            ViewBag.ActiveCustomerName = activeCustomerName;

            return View(activeMessages);
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(string customerCode, string messageText)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
            {
                return Json(new { status = "error", message = "Unauthorized" });
            }

            var provider = await _context.Register.FirstOrDefaultAsync(r => r.Email == email);
            if (provider == null || string.IsNullOrEmpty(customerCode) || string.IsNullOrWhiteSpace(messageText))
            {
                return Json(new { status = "error", message = "Invalid data" });
            }

            var newMessage = new Message
            {
                SenderId = provider.Id.ToString(),
                ReceiverId = customerCode,
                SenderName = provider.Name ?? provider.Email,
                TextContent = messageText.Trim(),
                IsFromCustomer = false, // Provider bhej raha hai is liye false
                Timestamp = DateTime.Now
            };

            _context.Messages.Add(newMessage);
            await _context.SaveChangesAsync();

            return Json(new
            {
                status = "success",
                id = newMessage.MessageId,
                text = messageText.Trim(),
                time = newMessage.Timestamp.ToString("hh:mm tt")
            });
        }

        [HttpPost]
        public async Task<IActionResult> SendAudioMessage(string customerCode, IFormFile audioFile)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
            {
                return Json(new { status = "error", message = "Unauthorized" });
            }

            var provider = await _context.Register.FirstOrDefaultAsync(r => r.Email == email);
            if (provider == null || string.IsNullOrEmpty(customerCode) || audioFile == null || audioFile.Length == 0)
            {
                return Json(new { status = "error", message = "Invalid data" });
            }

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = Guid.NewGuid().ToString() + ".webm";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await audioFile.CopyToAsync(stream);
            }

            var relativeUrl = "/uploads/" + uniqueFileName;

            var audioMessage = new Message
            {
                SenderId = provider.Id.ToString(),
                ReceiverId = customerCode,
                SenderName = provider.Name ?? provider.Email,
                TextContent = relativeUrl,
                AudioUrl = relativeUrl,
                IsFromCustomer = false,
                Timestamp = DateTime.Now
            };

            _context.Messages.Add(audioMessage);
            await _context.SaveChangesAsync();

            return Json(new
            {
                status = "success",
                id = audioMessage.MessageId,
                audioUrl = relativeUrl,
                time = audioMessage.Timestamp.ToString("hh:mm tt")
            });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteMessage(int messageId)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
            {
                return Json(new { status = "error", message = "Unauthorized" });
            }

            var msg = await _context.Messages.FirstOrDefaultAsync(m => m.MessageId == messageId);
            if (msg == null) return Json(new { status = "error", message = "Message not found" });

            _context.Messages.Remove(msg);
            await _context.SaveChangesAsync();

            return Json(new { status = "success" });
        }

        [HttpGet]
        public async Task<IActionResult> Complaint(string customerId, string customerName, string customerEmail)
        {
            var providerEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(providerEmail))
                return RedirectToAction("Login", "Home");

            var provider = await _context.Register.FirstOrDefaultAsync(p => p.Email == providerEmail && p.Role == "Provider");
            if (provider != null)
            {
                ViewBag.ProviderId = provider.Id.ToString();
            }

            ViewBag.CustomerId = customerId;
            ViewBag.CustomerName = customerName;
            ViewBag.CustomerEmail = customerEmail;

            var lastComplaint = await _context.Complaints.OrderByDescending(c => c.Id).FirstOrDefaultAsync();
            int nextId = lastComplaint != null ? lastComplaint.Id + 1 : 1;
            ViewBag.NextComplaintId = "CMP-" + nextId;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complaint(ComplaintModel model)
        {
            var providerEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(providerEmail))
                return RedirectToAction("Login", "Home");

            var provider = await _context.Register.FirstOrDefaultAsync(p => p.Email == providerEmail && p.Role == "Provider");
            if (provider != null)
            {
                model.ProviderId = provider.Id.ToString();
                model.ProviderName = provider.Name;
            }

            // AGAR CustomerEmail form se NULL aaye, toh CustomerId ke zariye database se nikal lo
            if (string.IsNullOrEmpty(model.CustomerEmail) && !string.IsNullOrEmpty(model.CustomerId))
            {
                if (int.TryParse(model.CustomerId, out int custId))
                {
                    var customer = await _context.Register.FirstOrDefaultAsync(c => c.Id == custId);
                    if (customer != null)
                    {
                        model.CustomerEmail = customer.Email;
                        model.CustomerName ??= customer.Name;
                    }
                }
            }

            // Fallback agar phir bhi email na mile (taake crash na ho)
            if (string.IsNullOrEmpty(model.CustomerEmail))
            {
                model.CustomerEmail = "unknown@customer.com";
            }

            // 💡 Naya Fix: Agar Other select nahi hua ya OtherIssue khali hai, toh database constraint error se bachne ke liye empty string set kardein
            if (string.IsNullOrEmpty(model.OtherIssue))
            {
                model.OtherIssue = "";
            }

            // Baqi string fields ke liye bhi null check taake database mein null na jaye
            model.CustomerName ??= "Unknown Customer";
            model.IssueCategory ??= "General";
            model.ComplaintDetails ??= "No details provided.";

            // Generate Complaint ID
            var lastComplaint = await _context.Complaints.OrderByDescending(c => c.Id).FirstOrDefaultAsync();
            int nextId = lastComplaint != null ? lastComplaint.Id + 1 : 1;
            model.ComplaintId = "CMP-" + nextId;

            model.CreatedAt = DateTime.Now;

            // Database Save
            _context.Complaints.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your complaint has been successfully sent to the admin!";

            return RedirectToAction("Complaint", new { customerId = model.CustomerId, customerName = model.CustomerName, customerEmail = model.CustomerEmail });
        }
        [HttpGet]
        public async Task<IActionResult> Notifications()
        {
            var providerEmail = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(providerEmail))
            {
                return RedirectToAction("Login", "Home");
            }

            var provider = await _context.Register
                .FirstOrDefaultAsync(r => r.Email.ToLower() == providerEmail.ToLower());

            if (provider == null)
            {
                return RedirectToAction("Login", "Home");
            }

            string providerIdStr = provider.Id.ToString();
            string providerCodeFormatted = provider.ProviderId; // ya "PRO-" + provider.Id

            // Database se provider ki notifications fetch karein
            var notifications = await _context.Notifications
                .Where(n => n.UserId == providerIdStr || n.UserId == providerCodeFormatted || n.UserId == providerEmail)
                .OrderByDescending(n => n.Timestamp)
                .ToListAsync();

            return View(notifications);
        }
        public IActionResult logout()
        {
            return View();
        }

      
    }
}