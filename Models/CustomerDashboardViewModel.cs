using System;
using System.Collections.Generic;

namespace ServiceGo.Models
{
    public class BookingDetailViewModel
    {
        public string Id { get; set; }
        public string BookingId { get; set; }
        public DateTime BookingDate { get; set; }
        public string BookingTime { get; set; }
        public string ServiceName { get; set; }
        public string ServiceType { get; set; }
        public string Status { get; set; }

        public string ProblemDescription { get; set; }
        public string ProblemImage { get; set; }

        // Customer details
        public string CustomerName { get; set; }
        public string CustomerId { get; set; }
        public string CustomerPhone { get; set; }
        public string Address { get; set; }
        public string MapLink { get; set; }

        public string ShopLat { get; set; }
        public string ShopLng { get; set; }
        public string ShopAddressInput { get; set; }

        public string HomeLat { get; set; }
        public string HomeLng { get; set; }
        public string HomeAddressInput { get; set; }

        // Provider details
        public string ProviderId { get; set; }
        public string ProviderName { get; set; }
        public string ProviderPhone { get; set; }
        public string ProviderLocation { get; set; }
        public string ProviderServiceType { get; set; }

        // Yeh wali property nayi add ki hai jo map ke sath text address show karwayegi
        public string ProviderAddress { get; set; }

        public double Rating { get; set; }
        public string AvailableDays { get; set; }
        public string AvailableTime { get; set; }

        public decimal VisitCharges { get; set; }
    }

    public class CustomerDashboardViewModel
    {
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public string CustomerPhone { get; set; }
        public string CustomerId { get; set; }
        public List<BookingDetailViewModel> Bookings { get; set; } = new List<BookingDetailViewModel>();
    }
}
