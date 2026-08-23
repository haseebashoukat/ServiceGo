public class WalletRequest
{
    public int Id { get; set; }
    public int ProviderId { get; set; }
    public string ProviderName { get; set; }
    public decimal Amount { get; set; }
    public string ReceiptImagePath { get; set; }
    public string Status { get; set; } // "Pending", "Approved", "Rejected"
    public DateTime RequestDate { get; set; }
}