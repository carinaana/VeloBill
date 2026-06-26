using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TransportApp.Core.Entities
{
    public class CompanySetting
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public Company? Company { get; set; }

        public decimal DefaultPricePerKm { get; set; } = 0.00m;
    }
}
