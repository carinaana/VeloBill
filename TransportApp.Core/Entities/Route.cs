using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TransportApp.Core.Entities
{
    public class Route
    {
        public int Id { get; set; }
        public int InvoiceItemId { get; set; }
        public string StartPoint { get; set; } = string.Empty;
        public string EndPoint { get; set; } = string.Empty;
        public decimal DistanceKm { get; set; }

        public InvoiceItem? InvoiceItem { get; set; }
    }
}
