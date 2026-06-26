using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;

namespace TransportApp.Web.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public IndexModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public bool IsAuthenticated { get; set; }
        public bool HasWorkspaceSelected { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Month { get; set; }
        public DateTime CurrentViewDate { get; set; }

        // Navigare Luni
        public string PrevMonthUrl { get; set; } = "";
        public string NextMonthUrl { get; set; } = "";
        public bool CanGoNextMonth { get; set; }
        public string CurrentMonthDisplay { get; set; } = "";

        // Statistici Financiare (LUNĂ)
        public decimal NetTurnoverMonthRON { get; set; }
        public decimal TotalVatMonthRON { get; set; }
        public decimal GrossTotalMonthRON { get; set; }
        public int InvoicesCountMonth { get; set; }

        // Statistici Financiare (AN)
        public decimal NetTurnoverYearRON { get; set; }
        public decimal TotalVatYearRON { get; set; }
        public decimal GrossTotalYearRON { get; set; }

        public string TopClientName { get; set; } = "Niciun client activ";
        public decimal TopClientNetRON { get; set; }

        public Dictionary<string, decimal> OriginalCurrencyBreakdown { get; set; } = new();

        public List<DashboardInvoiceDto> RecentInvoices { get; set; } = new();
        public List<string> ChartLabels { get; set; } = new();
        public List<decimal> ChartData { get; set; } = new();

        public async Task<IActionResult> OnGetAsync()
        {
            IsAuthenticated = User.Identity?.IsAuthenticated ?? false;
            if (!IsAuthenticated) return Page();

            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int companyId) || companyId == 0)
            {
                HasWorkspaceSelected = false;
                return Page();
            }

            HasWorkspaceSelected = true;

            if (!string.IsNullOrEmpty(Month) && DateTime.TryParseExact($"{Month}-01", "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
            {
                CurrentViewDate = parsedDate;
            }
            else
            {
                CurrentViewDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            }

            string[] months = { "Ianuarie", "Februarie", "Martie", "Aprilie", "Mai", "Iunie", "Iulie", "August", "Septembrie", "Octombrie", "Noiembrie", "Decembrie" };
            CurrentMonthDisplay = $"{months[CurrentViewDate.Month - 1]} {CurrentViewDate.Year}";

            PrevMonthUrl = CurrentViewDate.AddMonths(-1).ToString("yyyy-MM");
            NextMonthUrl = CurrentViewDate.AddMonths(1).ToString("yyyy-MM");
            CanGoNextMonth = CurrentViewDate.AddMonths(1) <= new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync($"api/Invoices?companyId={companyId}");

            if (response.IsSuccessStatusCode)
            {
                var allInvoices = await response.Content.ReadFromJsonAsync<List<DashboardInvoiceDto>>() ?? new();
                var validInvoices = allInvoices.Where(i => i.Status != "Anulată" && i.Status != "Ciornă").ToList();

                foreach (var inv in validInvoices)
                {
                    if (inv.ExchangeRate <= 0) inv.ExchangeRate = 1;
                    inv.NetTotalInRON = inv.TotalNetAmount * inv.ExchangeRate;
                    inv.VatTotalInRON = inv.TotalVAT * inv.ExchangeRate;
                }

                // CALCULE LUNĂ
                var monthInvoices = validInvoices.Where(i => i.IssueDate.Year == CurrentViewDate.Year && i.IssueDate.Month == CurrentViewDate.Month).ToList();
                NetTurnoverMonthRON = monthInvoices.Sum(i => i.NetTotalInRON);
                TotalVatMonthRON = monthInvoices.Sum(i => i.VatTotalInRON);
                GrossTotalMonthRON = NetTurnoverMonthRON + TotalVatMonthRON;
                InvoicesCountMonth = monthInvoices.Count;

                OriginalCurrencyBreakdown = monthInvoices
                    .GroupBy(i => i.Currency)
                    .ToDictionary(g => g.Key, g => g.Sum(i => i.TotalNetAmount));

                // CALCULE AN
                var yearInvoices = validInvoices.Where(i => i.IssueDate.Year == CurrentViewDate.Year).ToList();
                NetTurnoverYearRON = yearInvoices.Sum(i => i.NetTotalInRON);
                TotalVatYearRON = yearInvoices.Sum(i => i.VatTotalInRON);
                GrossTotalYearRON = NetTurnoverYearRON + TotalVatYearRON;

                // TOP CLIENT (Anul curent)
                var topClientGroup = yearInvoices
                    .Where(i => i.Client != null)
                    .GroupBy(i => i.Client!.Name)
                    .Select(g => new { ClientName = g.Key, TotalNetRON = g.Sum(i => i.NetTotalInRON) })
                    .OrderByDescending(x => x.TotalNetRON)
                    .FirstOrDefault();

                if (topClientGroup != null)
                {
                    TopClientName = topClientGroup.ClientName;
                    TopClientNetRON = topClientGroup.TotalNetRON;
                }

                RecentInvoices = allInvoices.OrderByDescending(i => i.IssueDate).ThenByDescending(i => i.Id).Take(5).ToList();

                for (int i = 5; i >= 0; i--)
                {
                    var mDate = CurrentViewDate.AddMonths(-i);
                    ChartLabels.Add(mDate.ToString("MMM yyyy"));
                    var mNet = validInvoices
                        .Where(inv => inv.IssueDate.Year == mDate.Year && inv.IssueDate.Month == mDate.Month)
                        .Sum(inv => inv.NetTotalInRON);
                    ChartData.Add(mNet);
                }
            }

            return Page();
        }

        public class DashboardInvoiceDto
        {
            public int Id { get; set; }
            public string Series { get; set; } = "";
            public int Number { get; set; }
            public DateTime IssueDate { get; set; }

            public decimal TotalAmount { get; set; }
            public decimal TotalNetAmount { get; set; }
            public decimal TotalVAT { get; set; }
            public decimal ExchangeRate { get; set; }
            public string Currency { get; set; } = "RON";

            public string Status { get; set; } = "";
            public ClientDto? Client { get; set; }

            public decimal NetTotalInRON { get; set; }
            public decimal VatTotalInRON { get; set; }
        }
        public class ClientDto { public string Name { get; set; } = ""; }
    }
}
