namespace ServiceGo.Models
{
    public class WalletRequestViewModel
    {
        public int Id { get; set; }
        public string ProviderFormattedId { get; set; }
        public string ProviderName { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; }
        public string ReceiptImagePath { get; set; }
    }
}
