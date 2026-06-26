using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TransportApp.Core.Entities
{
    public class InvoiceSeries
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public Company? Company { get; set; }

        public string Prefix { get; set; } = string.Empty; // ex: "FVL"
        public int StartNumber { get; set; } // ex: 1
        public int EndNumber { get; set; } // ex: 1000
        public int CurrentNumber { get; set; } // ex: 45 (ultimul folosit)

        public bool IsActive { get; set; } = true;
        public bool IsDefault { get; set; } = false;
    }
}
