using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TransportApp.Core.Entities
{
    public class RouteTariff
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public Company? Company { get; set; }

        public string Currency { get; set; } = "RON"; // ex: RON, EUR, USD
        public decimal PricePerKm { get; set; } // ex: 1.20
    }
}
