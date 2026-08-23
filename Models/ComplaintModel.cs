using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServiceGo.Models
{
    [Table("Complaints")]
    public class ComplaintModel
    {
        [Key]
        public int Id { get; set; }
        public string ComplaintId { get; set; }
        public string CustomerEmail { get; set; }
        public string ProviderId { get; set; }
        public string ProviderName { get; set; }
        public string CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ComplaintType { get; set; }
        public string IssueCategory { get; set; }
        public string OtherIssue { get; set; }
        public string ComplaintDetails { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}