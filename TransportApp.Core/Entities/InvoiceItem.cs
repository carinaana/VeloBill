using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TransportApp.Core.Entities
{
    public class InvoiceItem
    {
        public int Id { get; set; }
        public int InvoiceId { get; set; }
        public int? ServiceId { get; set; }

        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string Description { get; set; } = string.Empty; // e.g., Route details
        public decimal VatPercentage { get; set; } = 21m; // Ex: 21 for standard VAT
        public decimal TotalPrice { get; set; }
        public string ItemType { get; set; } = "Route"; // Poate fi "Route" sau "Service"

        public string UnitOfMeasure { get; set; } = "km"; // "km" sau "valoric"

        public Invoice? Invoice { get; set; }
        public Service? Service { get; set; }

        public Route? Route { get; set; }
    }
}
