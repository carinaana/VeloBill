using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json.Serialization;

namespace TransportApp.Core.Entities
{
    public class UserCompany
    {
        public string UserId { get; set; } = string.Empty;
        [JsonIgnore]
        public ApplicationUser User { get; set; }

        public int CompanyId { get; set; }
        public Company Company { get; set; }
        public string Role { get; set; } = "Owner"; // Valorile pot fi: "Owner", "Admin", "Operator"
    }
}
