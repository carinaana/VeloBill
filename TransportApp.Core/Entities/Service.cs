using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TransportApp.Core.Entities
{
    public class Service
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }

        public string Name { get; set; } = string.Empty;
        public decimal FixedPrice { get; set; }
        public bool IsTax { get; set; }
        public string Currency { get; set; } = "RON";

        public Company? Company { get; set; }
    }
}
