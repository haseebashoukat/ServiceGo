using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceGo.Data;
using ServiceGo.Models;

namespace ServiceGo.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public AdminController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        [HttpGet]
        public IActionResult Dashboard()
        {
            var model = new AdminDashboard
            {
                TotalCustomers = _context.CustomerSignup.Count(),
                TotalProviders = _context.Register.Count(r => r.Role == "Provider" && r.IsApproved == true),
                PendingComplaints = _context.Complaints.Count()
            };

            return View(model);
        }

        // --- 1. PENDING PROVIDERS ---
        public async Task<IActionResult> PendingProviders()
        {
            var pending = await _context.Register
                .Where(p => p.IsApproved == false && p.IsRejected == false)
                .ToListAsync();

            return View(pending);
        }

        // --- 2. ACTIVE PROVIDERS ---
        public async Task<IActionResult> ActiveProviders()
        {
            var active = await _context.Register
                .Where(p => p.IsApproved == true)
                .ToListAsync();

            return View(active);
        }

        [HttpPost]
        public async Task<IActionResult> ApproveProvider(string id)
        {
            var provider = await _context.Register.FirstOrDefaultAsync(p => p.ProviderId == id);
            if (provider != null)
            {
                provider.IsApproved = true;
                provider.IsRejected = false;
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        // --- 3. REJECTED PROVIDERS ---
        public async Task<IActionResult> RejectedProviders()
        {
            var list = await _context.Register
                .Where(p => p.IsRejected && p.IsApproved == false)
                .ToListAsync();
            return View(list);
        }

        [HttpPost]
        public async Task<IActionResult> RejectProvider(string id, string reason)
        {
            var p = await _context.Register.FirstOrDefaultAsync(x => x.ProviderId == id);
            if (p != null)
            {
                p.IsRejected = true;
                p.IsApproved = false;
                p.RejectionReason = reason;
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        // --- 4. BLOCKED PROVIDERS ---
        public async Task<IActionResult> BlockedProviders()
        {
            var blockedList = await _context.Register
                .Where(p => p.IsApproved == false && p.IsRejected == true)
                .ToListAsync();

            return View(blockedList);
        }

        [HttpPost]
        public async Task<IActionResult> BlockProvider(string id)
        {
            string cleanId = id?.Replace("PRO-", "");

            var provider = await _context.Register.FirstOrDefaultAsync(p => p.ProviderId == cleanId || p.ProviderId == id);
            if (provider != null)
            {
                provider.IsApproved = false;
                provider.IsRejected = true;
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        [HttpPost]
        public async Task<IActionResult> UnblockProvider(string id)
        {
            string cleanId = id?.Replace("PRO-", "");

            var provider = await _context.Register.FirstOrDefaultAsync(p => p.ProviderId == cleanId || p.ProviderId == id);
            if (provider != null)
            {
                provider.IsApproved = true;
                provider.IsRejected = false;
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        // --- CUSTOMER MANAGEMENT ---
        public IActionResult ActiveCustomers()
        {
            var activeCustomers = (from c in _context.CustomerSignup
                                   where c.Status == "Active" || c.Status == null
                                   join b in _context.Booking on c.CustomerCode equals b.CustomerID into bookingGroup
                                   from b in bookingGroup.DefaultIfEmpty()
                                   select new ActiveCustomerViewModel
                                   {
                                       CustomerId = c.Id,
                                       CustomerCode = c.CustomerCode ?? ("CUS-" + c.Id),
                                       Name = c.Name ?? "N/A",
                                       Email = c.Email ?? "N/A",
                                       Phone = b != null ? b.CustomerPhone : "N/A",
                                       Address = b != null ? b.Address : "Not Provided",
                                       JoinedDate = "Recently",
                                       Status = c.Status ?? "Active"
                                   })
                                   .GroupBy(x => x.CustomerCode)
                                   .Select(g => g.First())
                                   .ToList();

            return View(activeCustomers);
        }

        [HttpPost]
        public IActionResult BlockCustomer(string id)
        {
            var customer = _context.CustomerSignup.FirstOrDefault(c => c.CustomerCode == id);

            if (customer != null)
            {
                customer.Status = "Blocked";
                _context.SaveChanges();
            }

            return RedirectToAction("ActiveCustomers");
        }

        [HttpPost]
        public IActionResult UnblockCustomer(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                string cleanId = id.Replace("CUS-", "");

                if (int.TryParse(cleanId, out int customerId))
                {
                    var customer = _context.CustomerSignup.FirstOrDefault(c => c.Id == customerId);
                    if (customer != null)
                    {
                        customer.Status = "Active";
                        _context.SaveChanges();
                    }
                }
            }

            return RedirectToAction("BlockedCustomers");
        }

        public IActionResult BlockedCustomers()
        {
            var blockedList = (from c in _context.CustomerSignup
                               where c.Status == "Blocked"
                               join b in _context.Booking on c.CustomerCode equals b.CustomerID into bookingGroup
                               from b in bookingGroup.DefaultIfEmpty()
                               select new ActiveCustomerViewModel
                               {
                                   CustomerId = c.Id,
                                   CustomerCode = c.CustomerCode ?? ("CUS-" + c.Id),
                                   Name = c.Name ?? "N/A",
                                   Email = c.Email ?? "N/A",
                                   Phone = b != null ? b.CustomerPhone : "N/A",
                                   Address = b != null ? b.Address : "Not Provided",
                                   JoinedDate = "Recently",
                                   Status = c.Status ?? "Blocked"
                               })
                               .GroupBy(x => x.CustomerCode)
                               .Select(g => g.First())
                               .ToList();

            return View(blockedList);
        }

        [HttpGet]
        public IActionResult Complaint()
        {
            var complaintsList = _context.Complaints.ToList();
            return View(complaintsList);
        }

        [HttpGet]
        public async Task<IActionResult> WalletRequests()
        {
            // Database se pending wallet requests fetch karna
            var requests = await _context.WalletRequests
                .Where(w => w.Status == "Pending")
                .Select(w => new WalletRequestViewModel
                {
                    Id = w.Id,
                    ProviderFormattedId = "PRV-" + w.ProviderId.ToString("D4"), // Aapke format ke mutabiq
                    ProviderName = w.ProviderName,
                    Amount = w.Amount,
                    Status = w.Status,
                    ReceiptImagePath = w.ReceiptImagePath
                })
                .ToListAsync();

            return View(requests);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateWalletStatus(int id, string actionType)
        {
            var walletRequest = await _context.WalletRequests.FindAsync(id);
            if (walletRequest == null)
            {
                return NotFound();
            }

            var provider = await _context.Register.FindAsync(walletRequest.ProviderId);

            if (actionType == "Approve")
            {
                walletRequest.Status = "Approved";

                if (provider != null)
                {
                    // Option 1: Agar aap chahti hain ke jo amount provider ne request ki hai wohi add ho (Jaise 500)
                    provider.WalletBalance += walletRequest.Amount;

                    // Option 2: Agar aap chahti hain ke har baar approve karne par FIX 500 hi add ho:
                    // provider.WalletBalance += 500;
                }
            }
            else if (actionType == "Reject")
            {
                walletRequest.Status = "Rejected";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("WalletRequests");
        }
        public IActionResult Setting()
        {
            return View();
        }
    }
}