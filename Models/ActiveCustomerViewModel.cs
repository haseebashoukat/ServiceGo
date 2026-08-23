namespace ServiceGo.Models
{
    public class ActiveCustomerViewModel
    {
        public int CustomerId { get; set; }
        public string CustomerCode { get; set; } // Misal ke tor par "CUS-1"
        public string Name { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string JoinedDate { get; set; }
        public string Status { get; set; }
    }
}