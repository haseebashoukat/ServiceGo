namespace ServiceGo.Models
{
    public class CustomerSignup
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        public string? ConfirmPassword { get; set; }
        public string? CustomerCode { get; set; }
        public string Status { get; set; } = "Active";

    }
}