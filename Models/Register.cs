using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServiceGo.Models
{
    public class Register : IValidatableObject
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Name is required")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Father Name is required")]
        public string FatherName { get; set; } = string.Empty;

        public string? ProviderId { get; set; }

        [Required(ErrorMessage = "CNIC is required")]
        public string CNIC { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone Number is required")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Local Address is required")]
        public string LocalAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "Permanent Address is required")]
        public string PermanentAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select at least one service")]
        public string SelectedServices { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select at least one service type")]
        public string SelectedServiceTypes { get; set; } = string.Empty;

        [Required(ErrorMessage = "Experience list is required")]
        public string ExperienceList { get; set; } = string.Empty;

        [Required(ErrorMessage = "Available days are required")]
        public string AvailableDays { get; set; } = string.Empty;

        [Required(ErrorMessage = "Start time is required")]
        public string StartTime { get; set; } = string.Empty;

        [Required(ErrorMessage = "End time is required")]
        public string EndTime { get; set; } = string.Empty;

        // Shop Details (Optional by default, validated conditionally)
        public string? ShopAddressInput { get; set; }
        public double? ShopLat { get; set; }
        public double? ShopLng { get; set; }

        // Home Details (Optional by default, validated conditionally)
        public string? HomeAddressInput { get; set; }
        public double? HomeLat { get; set; }
        public double? HomeLng { get; set; }

        public string? SignupId { get; set; }
        public string? Email { get; set; }

        // --- File Upload Properties (NotMapped) ---
        [NotMapped] public IFormFile? ProfileInput { get; set; }
        [NotMapped] public IFormFile? CNICFrontInput { get; set; }
        [NotMapped] public IFormFile? CNICBackInput { get; set; }
        [NotMapped] public IFormFile? Certificate { get; set; }
        [NotMapped] public IFormFile? Affidavit { get; set; }
        [NotMapped] public IFormFile? ProviderVideo { get; set; }

        // --- Database Path Fields ---
        public string? CNICFrontPath { get; set; }
        public string? CNICBackPath { get; set; }
        public string? ProfilePicPath { get; set; }
        public string? CertificatePath { get; set; }
        public string? AffidavitPath { get; set; }
        public string? VideoPath { get; set; }

        // Status Fields
        public bool IsApproved { get; set; } = false;
        public bool IsRejected { get; set; } = false;
        public string? RejectionReason { get; set; }
        public string Role { get; set; } = "Provider";
        public double Rating { get; set; } = 0;
        public int ReviewsCount { get; set; } = 0;
        // Wallet / Visit Charges Balance
        public decimal WalletBalance { get; set; } = 500.00m; // Default initial balance

        [NotMapped]
        public string Status => IsApproved ? "Approved" : (IsRejected ? "Rejected" : "Pending");

        // Logic Validation (Server Side Safety)
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // 1. Mandatory Identity Files Validation
            if (ProfileInput == null && string.IsNullOrEmpty(ProfilePicPath))
                yield return new ValidationResult("Profile picture is required.", new[] { nameof(ProfileInput) });

            if (CNICFrontInput == null && string.IsNullOrEmpty(CNICFrontPath))
                yield return new ValidationResult("CNIC Front is required.", new[] { nameof(CNICFrontInput) });

            if (CNICBackInput == null && string.IsNullOrEmpty(CNICBackPath))
                yield return new ValidationResult("CNIC Back is required.", new[] { nameof(CNICBackInput) });

            if (ProviderVideo == null && string.IsNullOrEmpty(VideoPath))
                yield return new ValidationResult("Work video is required.", new[] { nameof(ProviderVideo) });

            // --- Dynamic Service Type Validation ---
            string serviceTypes = SelectedServiceTypes?.ToLower() ?? "";

            // 2. Shop Service Validation (Safe Check)
            if (serviceTypes.Contains("shop service"))
            {
                if (string.IsNullOrWhiteSpace(ShopAddressInput) || !ShopLat.HasValue)
                {
                    yield return new ValidationResult("Shop Address and GPS Location are mandatory for Shop Services.",
                        new[] { nameof(ShopAddressInput) });
                }
            }

            // 3. Home Service Validation (Safe Check)
            if (serviceTypes.Contains("home service"))
            {
                if (string.IsNullOrWhiteSpace(HomeAddressInput) || !HomeLat.HasValue)
                {
                    yield return new ValidationResult("Home Address and GPS Location are mandatory for Home Services.",
                        new[] { nameof(HomeAddressInput) });
                }
            }

            // 4. Certificate OR Affidavit Validation
            if (Certificate == null && Affidavit == null && string.IsNullOrEmpty(CertificatePath) && string.IsNullOrEmpty(AffidavitPath))
            {
                yield return new ValidationResult("Please upload either a Certificate or an Affidavit for verification.",
                    new[] { nameof(Certificate), nameof(Affidavit) });
            }
        }
    }
}