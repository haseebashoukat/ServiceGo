namespace ServiceGo.Models
{
    public class CustomerProfileViewModel
    {
        public string CustomerId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string ProfileImage { get; set; } // Agar profile picture ka path save hai
        public string JoinedDate { get; set; }

        // Naye fields map aur location coordinates ke liye
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
    }
}