using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TransportApp.Core.Entities;

namespace TransportApp.Core.Interfaces
{
    public interface IInvoiceExportService
    {
        byte[] GeneratePdf(Invoice invoice);
        string GenerateEFacturaXml(Invoice invoice);
    }
}
