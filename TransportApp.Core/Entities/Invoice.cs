using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;

namespace TransportApp.Core.Entities
{
    public class Invoice
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public int ClientId { get; set; }

        public string Series { get; set; } = string.Empty;
        public int Number { get; set; }
        public DateTime IssueDate { get; set; } = DateTime.Now;
        public DateTime DueDate { get; set; } = DateTime.Now.AddDays(15);

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalNetAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalVAT { get; set; }
        public string Status { get; set; } = "Draft"; // Ex: Draft, Emisa, Anulata
        public string Currency { get; set; } = "RON"; // "RON", "EUR", "USD", etc.
        public decimal ExchangeRate { get; set; } = 1m; // 1 for RON, e.g., 4.97 for EUR

        public bool IsReverseVat { get; set; } = false;
        public bool IsIntraCommunityVat { get; set; } = false;
        public bool IsCashAccountingVat { get; set; } = false;

        public bool IsPrinted { get; set; } = false;
        public bool IsExported { get; set; } = false;

        public string? PreparedBy { get; set; }
        public string? Notes { get; set; }

        public Company? Company { get; set; }
        public Client? Client { get; set; }
        public ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
    }
}
