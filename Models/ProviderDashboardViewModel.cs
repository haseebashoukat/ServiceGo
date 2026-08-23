using System;
using System.Collections.Generic;

namespace ServiceGo.Models
{
    public class ProviderDashboardViewModel
    {
        // Job / Booking Unique ID
        public int Id { get; set; }
        public string BookingId { get; set; } // Jaise: BK-101

        // Customer Details
        public string CustomerFormattedId { get; set; } // Jaise: CUST-101
        public string CustomerName { get; set; }
        public string Phone { get; set; }

        // Service Details
        public string ServiceName { get; set; }
        public string ServiceType { get; set; }
        public string IssueDescription { get; set; }
        public string ImageUrl { get; set; }

        // Location & Distance
        public string Location { get; set; }
        public string LiveLocationUrl { get; set; }
        public string Distance { get; set; }

        // Financial Details
        public string VisitCharge { get; set; }
        public string Commission { get; set; }

        // Date & Time
        public string Date { get; set; }
        public string Time { get; set; }

        // Status
        public string Status { get; set; }

        // Reschedule Properties
        public bool HasRescheduleRequest { get; set; }
        public string ReqDate { get; set; }
        public string ReqTime { get; set; }
    }

    // Combined ViewModel taake Dashboard par Profile aur Bookings dono aik sath pass ho sakein
    public class ProviderDashboardMainViewModel
    {
        public ProviderProfile Profile { get; set; }
        public List<ProviderDashboardViewModel> CurrentJobs { get; set; }
        public List<ProviderDashboardViewModel> AcceptedBookings { get; set; }
    }
}