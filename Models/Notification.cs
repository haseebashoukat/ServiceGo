using System;
using System.ComponentModel.DataAnnotations;

namespace ServiceGo.Models
{
    public class Notification
    {
        [Key]
        public int NotificationId { get; set; }

        [Required]
        public string? UserId { get; set; } // Customer ka ID/Code ya Provider ka ID/Code jise notification dikhana hai

        [Required]
        public string? Title { get; set; }

        [Required]
        public string? Message { get; set; }

        public string? IconClass { get; set; } // jaise "bi-check-circle-fill", "bi-star-fill", etc.

        public bool IsRead { get; set; } = false;

        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}