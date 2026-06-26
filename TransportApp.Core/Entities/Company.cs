using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace TransportApp.Core.Entities
{
    public class Company
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Codul fiscal (CUI) este obligatoriu.")]
        [RegularExpression(@"^[a-zA-Z]{0,2}\d+$", ErrorMessage = "Cod fiscal invalid. Poate conține maxim 2 litere la început, urmate doar de cifre (ex: RO123456, 123456).")]
        [StringLength(20, ErrorMessage = "Codul fiscal este prea lung.")]
        public string CUI { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;
        public string? TradeRegisterNumber { get; set; }

        [RegularExpression(@"^[a-zA-Z]{2}\d{2}[a-zA-Z0-9]{11,30}$", ErrorMessage = "IBAN invalid. Trebuie să înceapă cu 2 litere, urmate de 2 cifre și să conțină caractere alfanumerice fără spații.")]
        public string? BankAccount { get; set; }

        public string? BankName { get; set; }

        [Phone(ErrorMessage = "Formatul numărului de telefon este invalid.")]
        [RegularExpression(@"^\+?[0-9\s\-]{8,15}$", ErrorMessage = "Număr de telefon invalid. Folosiți doar cifre, spații, cratime și un '+' opțional la început.")]
        public string? PhoneNumber { get; set; }

        [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Adresă de email invalidă (ex: nume@domeniu.com).")]
        public string? Email { get; set; }

        [NotMapped]
        public string? Role { get; set; }

        public ICollection<Client> Clients { get; set; } = new List<Client>();
        public ICollection<Service> Services { get; set; } = new List<Service>();
        public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
        [JsonIgnore]
        public ICollection<UserCompany> UserCompanies { get; set; } = new List<UserCompany>();
    }
}
