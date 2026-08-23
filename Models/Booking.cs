using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;
using System.Text.Json.Serialization;

namespace ServiceGo.Models
{
    public class Booking
    {
        [Key] // Primary Key
        public int Id { get; set; }

        [Required]
        public string CustomerName { get; set; }

        [Required]
        public string CustomerID { get; set; }

        [Required]
        public string CustomerPhone { get; set; } // Yeh nayi property add ki gayi hai

        public string CustomerEmail { get; set; }

        // String rakha hai taake "BK-..." format store ho sake
        public string BookingId { get; set; }

        [Required]
        public string ServiceName { get; set; }

        [Required]
        public string ServiceType { get; set; }

        [Required]
        public string Address { get; set; }

        [Required]
        public string Coordinates { get; set; }

        [Required]
        public DateTime BookingDate { get; set; }

        [Required]
        public string BookingTime { get; set; }

        [Required]
        public string ProblemDetails { get; set; }

        public string? Distance { get; set; }
        public string? VisitCharges { get; set; }
        public string? PlatformCommission { get; set; }

        [Required]
        public int ProviderId { get; set; }

        // Added for UI mapping & status tracking
        public string? ProviderName { get; set; }

        public string Status { get; set; } = "Pending";

        [JsonIgnore]
        public string? ImagePath { get; set; }

        // Ye line bahut zaroori hai taake Entity Framework isay DB column na banaye
        [NotMapped]
        public IFormFile? ProblemImage { get; set; }
    }
}