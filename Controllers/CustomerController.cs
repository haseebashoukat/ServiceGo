using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceGo.Data;
using ServiceGo.Models;

namespace ServiceGo.Controllers
{
    public class CustomerController : Controller
    {
        private readonly AppDbContext _context;

        public CustomerController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> CusDashboard()
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login", "Home");

            var customer = await _context.CustomerSignup.FirstOrDefaultAsync(c => c.Email == email);

            // Yahan condition laga di hai taake Cancelled ya Completed bookings dashboard par na ayen
            var bookings = await _context.Booking
                .Where(b => b.CustomerEmail == email && b.Status != "Cancelled" && b.Status != "Completed")
                .ToListAsync();

            var bookingList = new List<BookingDetailViewModel>();

            foreach (var b in bookings)
            {
                Register provider = null;
                if (b.ProviderId > 0)
                {
                    provider = await _context.Register.FirstOrDefaultAsync(r => r.Id == b.ProviderId);
                }

                string selectedLat = null;
                string selectedLng = null;
                string finalAddress = b.Address;

                string serviceType = b.ServiceType?.Trim() ?? string.Empty;

                if (provider != null)
                {
                    if (serviceType.Equals("Shop", StringComparison.OrdinalIgnoreCase))
                    {
                        finalAddress = !string.IsNullOrEmpty(provider.ShopAddressInput) ? provider.ShopAddressInput : b.Address;
                        selectedLat = provider.ShopLat?.ToString();
                        selectedLng = provider.ShopLng?.ToString();
                    }
                    else if (serviceType.Equals("Home", StringComparison.OrdinalIgnoreCase))
                    {
                        finalAddress = !string.IsNullOrEmpty(provider.HomeAddressInput) ? provider.HomeAddressInput : b.Address;
                        selectedLat = provider.HomeLat?.ToString();
                        selectedLng = provider.HomeLng?.ToString();
                    }
                }

                if (string.IsNullOrEmpty(selectedLat) && !string.IsNullOrEmpty(b.Coordinates))
                {
                    var coords = b.Coordinates.Split(',');
                    if (coords.Length == 2)
                    {
                        selectedLat = coords[0].Trim();
                        selectedLng = coords[1].Trim();
                    }
                }

                // Agar Booking table mein ProviderName missing hai lekin ProviderId mojood hai, toh Register table se naam utha lein
                string resolvedProviderName = !string.IsNullOrEmpty(b.ProviderName) ? b.ProviderName : (provider?.Name ?? "Not Assigned");

                var detail = new BookingDetailViewModel
                {
                    Id = b.Id.ToString(),
                    BookingId = b.BookingId,
                    BookingDate = b.BookingDate,
                    BookingTime = b.BookingTime,
                    ServiceName = b.ServiceName,
                    ServiceType = b.ServiceType,
                    Status = string.IsNullOrEmpty(b.Status) ? "Pending" : b.Status,

                    ProblemDescription = b.ProblemDetails,
                    ProblemImage = b.ImagePath,

                    CustomerName = customer?.Name ?? b.CustomerName,
                    CustomerId = b.CustomerID,
                    CustomerPhone = b.CustomerPhone,

                    Address = finalAddress,

                    MapLink = !string.IsNullOrEmpty(selectedLat) && !string.IsNullOrEmpty(selectedLng)
                        ? $"https://www.google.com/maps?q={selectedLat},{selectedLng}"
                        : (!string.IsNullOrEmpty(finalAddress) ? $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(finalAddress)}" : "#"),

                    ShopLat = serviceType.Equals("Shop", StringComparison.OrdinalIgnoreCase) ? selectedLat : null,
                    ShopLng = serviceType.Equals("Shop", StringComparison.OrdinalIgnoreCase) ? selectedLng : null,
                    ShopAddressInput = serviceType.Equals("Shop", StringComparison.OrdinalIgnoreCase) ? finalAddress : null,

                    HomeLat = serviceType.Equals("Home", StringComparison.OrdinalIgnoreCase) ? selectedLat : null,
                    HomeLng = serviceType.Equals("Home", StringComparison.OrdinalIgnoreCase) ? selectedLng : null,
                    HomeAddressInput = serviceType.Equals("Home", StringComparison.OrdinalIgnoreCase) ? finalAddress : null,

                    ProviderId = b.ProviderId.ToString(),
                    ProviderName = resolvedProviderName,
                    ProviderPhone = provider?.PhoneNumber ?? "N/A",
                    ProviderLocation = provider?.City ?? "N/A",
                    ProviderServiceType = provider?.SelectedServices ?? b.ServiceName,

                    Rating = provider != null ? provider.Rating : 0,
                    AvailableDays = provider?.AvailableDays ?? "N/A",
                    AvailableTime = provider != null ? $"{provider.StartTime} - {provider.EndTime}" : "N/A",

                    VisitCharges = Convert.ToDecimal(b.VisitCharges),
                };

                bookingList.Add(detail);
            }

            var viewModel = new CustomerDashboardViewModel
            {
                CustomerName = customer?.Name ?? "User",
                CustomerEmail = email,
                CustomerPhone = bookingList.FirstOrDefault()?.CustomerPhone ?? "N/A",
                CustomerId = customer?.CustomerCode ?? "CUS-ID",
                Bookings = bookingList
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> History()
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login", "Home");

            // History mein sirf wo bookings aayengi jo Completed ya Cancelled ho chuki hain
            var historyList = await _context.Booking
                .Where(b => b.CustomerEmail == email && (b.Status == "Completed" || b.Status == "Cancelled"))
                .OrderByDescending(b => b.Id)
                .ToListAsync();

            // Agar kisi history booking mein ProviderName khali ho lekin ProviderId mojood ho, toh usay Register table se fill kar dein
            foreach (var item in historyList)
            {
                if (string.IsNullOrEmpty(item.ProviderName) && item.ProviderId > 0)
                {
                    var prov = await _context.Register.FirstOrDefaultAsync(r => r.Id == item.ProviderId);
                    if (prov != null)
                    {
                        item.ProviderName = prov.Name;
                    }
                }
            }

            return View(historyList);
        }

     

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> CancelBooking(string id)
        {
            if (int.TryParse(id, out int bookingId))
            {
                var booking = await _context.Booking.FindAsync(bookingId);
                if (booking != null)
                {
                    booking.Status = "Cancelled";
                    _context.Booking.Update(booking);
                    await _context.SaveChangesAsync();
                }
            }
            return RedirectToAction("CusDashboard");
        }

        [HttpPost]
        public async Task<IActionResult> RescheduleBooking(string id, string newDate, string newTime)
        {
            if (int.TryParse(id, out int bookingId))
            {
                var booking = await _context.Booking.FindAsync(bookingId);
                if (booking != null && DateTime.TryParse(newDate, out DateTime parsedDate))
                {
                    booking.BookingDate = parsedDate;
                    booking.BookingTime = newTime;
                    _context.Booking.Update(booking);
                    await _context.SaveChangesAsync();
                }
            }
            return RedirectToAction("CusDashboard");
        }

        [HttpPost]
        public async Task<IActionResult> RateProvider(string bookingId, string providerId, int rating, string comment)
        {
            if (int.TryParse(providerId, out int pId))
            {
                var provider = await _context.Register.FindAsync(pId);
                if (provider != null)
                {
                    provider.Rating = rating;
                    _context.Register.Update(provider);
                }
            }
            await _context.SaveChangesAsync();
            return RedirectToAction("CusDashboard");
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login", "Home");

            var customer = await _context.CustomerSignup.FirstOrDefaultAsync(c => c.Email == email);
            if (customer == null) return NotFound();

            string customerIdFormatted = "CUS-" + customer.Id;

            var latestBooking = await _context.Booking
                .Where(b => b.CustomerEmail == email || b.CustomerID == customerIdFormatted || b.CustomerName == customer.Name)
                .OrderByDescending(b => b.Id)
                .FirstOrDefaultAsync();

            double? latitude = null;
            double? longitude = null;

            if (latestBooking != null && !string.IsNullOrEmpty(latestBooking.Coordinates))
            {
                var coords = latestBooking.Coordinates.Split(',');
                if (coords.Length == 2)
                {
                    if (double.TryParse(coords[0], out double lat) && double.TryParse(coords[1], out double lng))
                    {
                        latitude = lat;
                        longitude = lng;
                    }
                }
            }

            var viewModel = new CustomerProfileViewModel
            {
                CustomerId = customerIdFormatted,
                Name = customer.Name,
                Email = customer.Email,
                Phone = latestBooking != null ? latestBooking.CustomerPhone : null,
                Address = latestBooking != null ? latestBooking.Address : null,
                ProfileImage = null,
                JoinedDate = DateTime.Now.ToString("MMM yyyy"),
                Latitude = latitude,
                Longitude = longitude
            };

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> Profile(CustomerProfileViewModel model, IFormFile profileImageFile)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login", "Home");

            var customer = await _context.CustomerSignup.FirstOrDefaultAsync(c => c.Email == email);
            if (customer != null)
            {
                customer.Name = model.Name;
                customer.Email = model.Email;

                _context.CustomerSignup.Update(customer);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Profile updated successfully!";
            }

            return RedirectToAction("Profile");
        }
        [HttpGet]
        public async Task<IActionResult> Messages(string providerId, string providerName)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
            {
                return RedirectToAction("Login", "Home");
            }

            var customer = await _context.CustomerSignup.FirstOrDefaultAsync(c => c.Email == email);
            if (customer == null)
            {
                return RedirectToAction("Login", "Home");
            }

            var allMessages = await _context.Messages
                .Where(m => m.SenderId == customer.CustomerCode.ToString() || m.ReceiverId == customer.CustomerCode.ToString())
                .ToListAsync();

            var providerIds = allMessages
                .Select(m => m.SenderId == customer.CustomerCode.ToString() ? m.ReceiverId : m.SenderId)
                .Distinct()
                .ToList();

            if (!string.IsNullOrEmpty(providerId) && !providerIds.Contains(providerId))
            {
                providerIds.Add(providerId);
            }

            var chatsData = new List<object>();
            foreach (var provId in providerIds)
            {
                string provName = "Unknown Provider";

                if (int.TryParse(provId, out int pId))
                {
                    var providerInfo = await _context.Register.FirstOrDefaultAsync(r => r.Id == pId);
                    if (providerInfo != null)
                    {
                        provName = providerInfo.Name;
                    }
                }

                if ((provName == "Unknown Provider" || string.IsNullOrEmpty(provName)) && provId == providerId && !string.IsNullOrEmpty(providerName))
                {
                    provName = Uri.UnescapeDataString(providerName);
                }

                chatsData.Add(new
                {
                    ProviderId = provId,
                    ProviderName = provName
                });
            }

            ViewBag.Chats = chatsData;
            ViewBag.ActiveProviderId = providerId ?? "";

            string activeProviderName = "Select a chat";
            List<Message> activeMessages = new List<Message>();

            if (!string.IsNullOrEmpty(providerId))
            {
                activeMessages = allMessages
                    .Where(m => (m.SenderId == customer.CustomerCode.ToString() && m.ReceiverId == providerId) ||
                                (m.SenderId == providerId && m.ReceiverId == customer.CustomerCode.ToString()))
                    .OrderBy(m => m.Timestamp)
                    .ToList();

                var activeMatch = chatsData.FirstOrDefault(c => ((dynamic)c).ProviderId == providerId);
                if (activeMatch != null)
                {
                    activeProviderName = ((dynamic)activeMatch).ProviderName;
                }
                else if (!string.IsNullOrEmpty(providerName))
                {
                    activeProviderName = Uri.UnescapeDataString(providerName);
                }
            }

            ViewBag.ActiveProviderName = activeProviderName;

            return View(activeMessages);
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(string providerId, string messageText)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
            {
                return Json(new { status = "error", message = "Unauthorized" });
            }

            var customer = await _context.CustomerSignup.FirstOrDefaultAsync(c => c.Email == email);
            if (customer == null || string.IsNullOrEmpty(providerId) || string.IsNullOrWhiteSpace(messageText))
            {
                return Json(new { status = "error", message = "Invalid data" });
            }

            var newMessage = new Message
            {
                SenderId = customer.CustomerCode.ToString(),
                ReceiverId = providerId,
                SenderName = customer.Name ?? customer.Email,
                TextContent = messageText.Trim(),
                IsFromCustomer = true,
                Timestamp = DateTime.Now
            };

            _context.Messages.Add(newMessage);
            await _context.SaveChangesAsync();

            return Json(new
            {
                status = "success",
                id = newMessage.MessageId, // MessageId استعمال کیا گیا ہے
                text = messageText.Trim(),
                time = newMessage.Timestamp.ToString("hh:mm tt")
            });
        }

        [HttpPost]
        public async Task<IActionResult> SendAudioMessage(string providerId, IFormFile audioFile)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
            {
                return Json(new { status = "error", message = "Unauthorized" });
            }

            var customer = await _context.CustomerSignup.FirstOrDefaultAsync(c => c.Email == email);
            if (customer == null || string.IsNullOrEmpty(providerId) || audioFile == null || audioFile.Length == 0)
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
                SenderId = customer.CustomerCode.ToString(),
                ReceiverId = providerId,
                SenderName = customer.Name ?? customer.Email,
                TextContent = relativeUrl,
                AudioUrl = relativeUrl, // آپ کے ماڈل کی AudioUrl پراپرٹی
                IsFromCustomer = true,
                Timestamp = DateTime.Now
            };

            _context.Messages.Add(audioMessage);
            await _context.SaveChangesAsync();

            return Json(new
            {
                status = "success",
                id = audioMessage.MessageId, // MessageId استعمال کیا گیا ہے
                audioUrl = relativeUrl,
                time = audioMessage.Timestamp.ToString("hh:mm tt")
            });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteMessage(int messageId, string deleteType)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
            {
                return Json(new { status = "error", message = "Unauthorized" });
            }

            // MessageId کے ذریعے ریکارڈ تلاش کریں
            var msg = await _context.Messages.FirstOrDefaultAsync(m => m.MessageId == messageId);
            if (msg == null) return Json(new { status = "error", message = "Message not found" });

            _context.Messages.Remove(msg);
            await _context.SaveChangesAsync();

            return Json(new { status = "success" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complaint(ComplaintModel model, string OtherIssueText)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login", "Home");

            // Customer details session ya database se nikal kar set karna
            var customer = await _context.CustomerSignup.FirstOrDefaultAsync(c => c.Email == email);
            if (customer != null)
            {
                model.CustomerId = "CUS-" + customer.Id;
                model.CustomerName = customer.Name;
                model.CustomerEmail = customer.Email;
            }
            else
            {
                model.CustomerEmail = email;
            }

            // Agar user ne 'Other' select kia hai aur text box mein kuch likha hai
            if (model.OtherIssue == "Other" && !string.IsNullOrEmpty(OtherIssueText))
            {
                model.OtherIssue = OtherIssueText;
            }

            // Database constraint error se bachne ke liye null-check
            if (string.IsNullOrEmpty(model.OtherIssue))
            {
                model.OtherIssue = "";
            }

            // Baqi fields ke liye bhi safe defaults
            model.CustomerName ??= "Unknown Customer";
            model.IssueCategory ??= "General";
            model.ComplaintDetails ??= "No details provided.";
            model.ProviderName ??= "Not Assigned";

            // Generate Unique Complaint ID
            var lastComplaint = await _context.Complaints.OrderByDescending(c => c.Id).FirstOrDefaultAsync();
            int nextId = lastComplaint != null ? lastComplaint.Id + 1 : 1;
            model.ComplaintId = "CMP-" + nextId;

            model.CreatedAt = DateTime.Now;

            _context.Complaints.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Aapki complaint kamyabi se darj ho chuki hai!";
            return RedirectToAction("CusDashboard");
        }
        [HttpGet]
        public async Task<IActionResult> Notifications()
        {
            // Session se customer ki email ya code len
            var customerEmail = HttpContext.Session.GetString("UserEmail");
            var customerCode = HttpContext.Session.GetString("UserCode");

            if (string.IsNullOrEmpty(customerEmail) && string.IsNullOrEmpty(customerCode))
            {
                return RedirectToAction("Login", "Home");
            }

            // Database se notifications fetch karein jo is customer ki hon
            var notifications = await _context.Notifications
                .Where(n => n.UserId == customerEmail || n.UserId == customerCode)
                .OrderByDescending(n => n.Timestamp)
                .ToListAsync();

            return View(notifications);
        }
    }
}