using System;
using System.ComponentModel.DataAnnotations;

namespace ServiceGo.Models
{
    public class Forget
    {
        [Required(ErrorMessage = "Email address likhna lazmi hai.")]
        [EmailAddress(ErrorMessage = "Sahi email address likhein (e.g. name@gmail.com).")]
        [Display(Name = "Email Address")]
        public string ?Email { get; set; }

        // OTP Code save karne k liye (Viva mein examiner ko batanay k liye best ha)
        public string? OtpCode { get; set; }

        // OTP kab generate hua (taake 5-10 mins baad expire ho sakay)
        public DateTime? OtpGeneratedAt { get; set; }
    }
}