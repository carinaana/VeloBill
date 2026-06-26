using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text;
using System.Security;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TransportApp.Core.Entities;
using TransportApp.Core.Interfaces;

namespace TransportApp.Infrastructure.Services
{
    public class InvoiceExportService : IInvoiceExportService
    {
        public byte[] GeneratePdf(Invoice invoice)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            // LOGICA DE TRADUCERE (Dacă e diferit de RON, e în Engleză)
            bool isEn = invoice.Currency.ToUpper() != "RON";

            string lblTitle = isEn ? "INVOICE" : "FACTURĂ FISCALĂ";
            string lblSeries = isEn ? "Series" : "Seria";
            string lblNo = isEn ? "No." : "Nr.";
            string lblIssueDate = isEn ? "Issue Date:" : "Data emiterii:";
            string lblDueDate = isEn ? "Due Date:" : "Data scadenței:";

            string lblSupplier = isEn ? "SUPPLIER" : "FURNIZOR";
            string lblClient = isEn ? "CLIENT" : "BENEFICIAR";
            string lblVatId = isEn ? "VAT ID:" : "CUI:";
            string lblRegCom = isEn ? "Reg. No:" : "Reg. Com:";
            string lblAddress = isEn ? "Address:" : "Adresa:";
            string lblBank = isEn ? "Bank:" : "Banca:";

            string thNo = isEn ? "No." : "Nr.";
            string thDesc = isEn ? "Description" : "Denumire servicii";
            string thUnit = isEn ? "Unit" : "U.M.";
            string thQty = isEn ? "Qty." : "Cant.";
            string thPrice = isEn ? "Unit Price" : "Preț Unitar";
            string thNet = isEn ? "Net Value" : "Valoare";
            string thVat = isEn ? "VAT" : "TVA";

            string lblPreparedBy = isEn ? "Prepared by:" : "Întocmit de:";
            string lblNotes = isEn ? "Notes / Remarks:" : "Observații / Mențiuni:";

            // Traduceri pentru textele legale (pot fi ajustate după preferințe)
            string txtCashVat = isEn ? "Cash accounting for VAT" : "TVA la încasare";
            string txtReverseVat = isEn ? "Reverse charge (art. 278 & art. 307 Romanian Fiscal Code)"
                                        : "Taxare inversă conform art. 278 alin. (2) și art. 307 alin. (2) Cod fiscal";
            string txtExemptVat = isEn ? "VAT Exempt (art. 294 Romanian Fiscal Code)"
                                       : "Scutit de TVA conform art. 294 alin. (1) lit. c) Cod fiscal";

            string lblTotNet = isEn ? "Net Total:" : "Total Net:";
            string lblTotVat = isEn ? "Total VAT:" : "Total TVA:";
            string lblTotal = "TOTAL:";

            string lblGen = isEn ? "Generated with " : "Generat cu ";
            string lblPage = isEn ? "Page " : "Pagina ";
            string lblOf = isEn ? " of " : " din ";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(40);
                    page.Size(PageSizes.A4);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                    // HEADER
                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text(lblTitle).FontSize(24).ExtraBold().FontColor("#6f1880");
                            col.Item().Text($"{lblSeries} {invoice.Series} {lblNo} {invoice.Number:D4}").FontSize(14).SemiBold().FontColor("#ce31ed");
                            col.Item().PaddingTop(5).Text($"{lblIssueDate} {invoice.IssueDate:dd.MM.yyyy}").FontSize(10);
                            col.Item().Text($"{lblDueDate} {invoice.DueDate:dd.MM.yyyy}").FontSize(10);
                        });

                        row.RelativeItem().AlignRight().Column(col =>
                        {
                            col.Item().Text(invoice.Company?.Name).FontSize(16).Bold().FontColor("#1f2937");
                            col.Item().Text($"{lblVatId} {invoice.Company?.CUI}");
                            col.Item().Text($"{lblRegCom} {invoice.Company?.TradeRegisterNumber}");
                            col.Item().Text(invoice.Company?.Address).FontSize(9).FontColor(Colors.Grey.Darken2);
                        });
                    });

                    // CONTENT
                    page.Content().PaddingVertical(20).Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Border(1).BorderColor("#e8bef0").Background("#fdf0ff").Padding(12).Column(c =>
                            {
                                c.Item().PaddingBottom(4).Text(lblSupplier).FontSize(11).ExtraBold().FontColor("#6f1880");
                                c.Item().Text(invoice.Company?.Name).Bold();
                                c.Item().Text($"{lblVatId} {invoice.Company?.CUI}");
                                c.Item().Text($"{lblRegCom} {invoice.Company?.TradeRegisterNumber}");
                                c.Item().Text($"{lblAddress} {invoice.Company?.Address}");
                                c.Item().PaddingTop(5).Text($"{lblBank} {invoice.Company?.BankName}");
                                c.Item().Text($"IBAN: {invoice.Company?.BankAccount}").Bold();
                            });

                            row.ConstantItem(20);

                            row.RelativeItem().Border(1).BorderColor("#e8bef0").Background(Colors.White).Padding(12).Column(c =>
                            {
                                c.Item().PaddingBottom(4).Text(lblClient).FontSize(11).ExtraBold().FontColor("#6f1880");
                                c.Item().Text(invoice.Client?.Name).Bold();
                                c.Item().Text($"{lblVatId} {invoice.Client?.CUI}");
                                c.Item().Text($"{lblRegCom} {invoice.Client?.TradeRegisterNumber}");
                                c.Item().Text($"{lblAddress} {invoice.Client?.Address}");
                                c.Item().PaddingTop(5).Text($"{lblBank} {invoice.Client?.BankName}");
                                c.Item().Text($"IBAN: {invoice.Client?.BankAccount}");
                            });
                        });

                        col.Item().PaddingTop(25).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(25);
                                columns.RelativeColumn(4);
                                columns.ConstantColumn(55);
                                columns.RelativeColumn(1.2f);
                                columns.RelativeColumn(1.8f);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(1.8f);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderStyle).Text(thNo);
                                header.Cell().Element(HeaderStyle).Text(thDesc);
                                header.Cell().Element(HeaderStyle).AlignCenter().Text(thUnit);
                                header.Cell().Element(HeaderStyle).AlignRight().Text(thQty);
                                header.Cell().Element(HeaderStyle).AlignRight().Text(thPrice);
                                header.Cell().Element(HeaderStyle).AlignRight().Text(thNet);
                                header.Cell().Element(HeaderStyle).AlignRight().Text(thVat);

                                static IContainer HeaderStyle(IContainer container) =>
                                    container.DefaultTextStyle(x => x.FontColor(Colors.White).Bold().FontSize(9))
                                    .PaddingVertical(8).PaddingHorizontal(4).Background("#6f1880");
                            });

                            int i = 1;
                            foreach (var item in invoice.InvoiceItems)
                            {
                                var valTva = item.TotalPrice * (item.VatPercentage / 100m);

                                table.Cell().Element(CellStyle).Text($"{i++}");
                                table.Cell().Element(CellStyle).Text(item.Description);
                                table.Cell().Element(CellStyle).AlignCenter().Text(item.UnitOfMeasure.ToUpper()).FontSize(8);
                                table.Cell().Element(CellStyle).AlignRight().Text($"{item.Quantity:N2}");
                                table.Cell().Element(CellStyle).AlignRight().Text($"{item.UnitPrice:N2}");
                                table.Cell().Element(CellStyle).AlignRight().Text($"{item.TotalPrice:N2}");
                                table.Cell().Element(CellStyle).AlignRight().Text($"{valTva:N2}\n({item.VatPercentage}%)").FontSize(9);

                                static IContainer CellStyle(IContainer container) =>
                                    container.BorderBottom(1).BorderColor("#f9fafb").PaddingVertical(8).PaddingHorizontal(4);
                            }
                        });

                        col.Item().PaddingTop(20).Row(row =>
                        {
                            row.RelativeItem(2).Column(c =>
                            {
                                c.Item().Text(lblPreparedBy).FontSize(9).FontColor(Colors.Grey.Darken2);
                                c.Item().PaddingBottom(10).Text(string.IsNullOrWhiteSpace(invoice.PreparedBy) ? "-" : invoice.PreparedBy).Bold();

                                c.Item().Text(lblNotes).FontSize(9).FontColor(Colors.Grey.Darken2);
                                c.Item().Text(string.IsNullOrWhiteSpace(invoice.Notes) ? "-" : invoice.Notes).Italic();

                                if (invoice.IsCashAccountingVat)
                                {
                                    c.Item().PaddingTop(5).Text(txtCashVat).Bold().FontColor("#ce31ed");
                                }
                                if (invoice.IsReverseVat)
                                {
                                    c.Item().PaddingTop(5).Text(txtReverseVat).Bold().FontColor("#ce31ed");
                                }
                                if (invoice.IsIntraCommunityVat)
                                {
                                    c.Item().PaddingTop(5).Text(txtExemptVat).Bold().FontColor("#ce31ed");
                                }

                                c.Item().PaddingTop(12).BorderTop(1).BorderColor("#e8bef0").PaddingTop(8).Column(pay =>
                                {
                                    pay.Item().PaddingBottom(3).Text(isEn ? "Payment Details:" : "Detalii Plată:").FontSize(9).ExtraBold().FontColor("#6f1880");
                                    pay.Item().Text($"{lblBank} {invoice.Company?.BankName ?? "-"}");
                                    pay.Item().Text($"IBAN: {invoice.Company?.BankAccount ?? "-"}").Bold();
                                });
                            });

                            row.RelativeItem(1).AlignRight().Column(c =>
                            {
                                c.Item().BorderBottom(1).BorderColor("#e8bef0").PaddingBottom(5).Row(r => {
                                    r.RelativeItem().Text(lblTotNet).Bold().FontColor(Colors.Grey.Darken2);
                                    r.RelativeItem().AlignRight().Text($"{invoice.TotalNetAmount:N2} {invoice.Currency}").Bold();
                                });
                                c.Item().BorderBottom(1).BorderColor("#e8bef0").PaddingVertical(5).Row(r => {
                                    r.RelativeItem().Text(lblTotVat).Bold().FontColor(Colors.Grey.Darken2);
                                    r.RelativeItem().AlignRight().Text($"{invoice.TotalVAT:N2} {invoice.Currency}").Bold();
                                });
                                c.Item().PaddingTop(5).Background("#fdf0ff").Padding(8).Row(r => {
                                    r.RelativeItem().Text(lblTotal).ExtraBold().FontSize(14).FontColor("#6f1880");
                                    r.RelativeItem().AlignRight().Text($"{invoice.TotalAmount:N2} {invoice.Currency}").ExtraBold().FontSize(14).FontColor("#ce31ed");
                                });
                            });
                        });
                    });

                    // FOOTER CU LOGO INTELIGENT
                    page.Footer().Column(c =>
                    {
                        c.Item().LineHorizontal(1).LineColor("#e8bef0");
                        c.Item().PaddingTop(5).Row(row =>
                        {
                            row.RelativeItem().AlignLeft().AlignMiddle().Row(r =>
                            {
                                var baseDir = Directory.GetCurrentDirectory();
                                var possiblePaths = new[]
                                {
                                    Path.Combine(baseDir, "wwwroot", "images", "velobill-logo.jpeg"),
                                    Path.Combine(baseDir, "..", "TransportApp.Web", "wwwroot", "images", "velobill-logo.jpeg")
                                };

                                var actualLogoPath = possiblePaths.FirstOrDefault(File.Exists);

                                if (actualLogoPath != null)
                                {
                                    r.AutoItem().Height(16).Image(actualLogoPath);
                                    r.ConstantItem(6);
                                }

                                r.AutoItem().AlignMiddle().Text(text =>
                                {
                                    text.Span(lblGen).FontSize(8).FontColor(Colors.Grey.Medium);
                                    text.Span("VeloBill").FontSize(9).ExtraBold().FontColor("#6f1880");
                                });
                            });

                            row.RelativeItem().AlignRight().AlignMiddle().Text(x =>
                            {
                                x.Span(lblPage).FontSize(8).FontColor(Colors.Grey.Medium);
                                x.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Medium);
                                x.Span(lblOf).FontSize(8).FontColor(Colors.Grey.Medium);
                                x.TotalPages().FontSize(8).FontColor(Colors.Grey.Medium);
                            });
                        });
                    });
                });
            });

            return document.GeneratePdf();
        }

        public string GenerateEFacturaXml(Invoice invoice)
        {
            var supplierAddress = ParseRomanianAddress(invoice.Company?.Address);
            var customerAddress = ParseRomanianAddress(invoice.Client?.Address);

            string GetItemTaxCategory(decimal vatPercent)
            {
                if (invoice.IsReverseVat) return "AE";
                if (invoice.IsIntraCommunityVat) return "E";
                return vatPercent > 0 ? "S" : "E";
            }

            string GetExemptionReasonCode(string cat)
            {
                if (cat == "AE") return "VATEX-EU-AE";
                if (cat == "E" && invoice.IsIntraCommunityVat) return "VATEX-EU-IC";
                return "";
            }

            string GetExemptionReason(string cat)
            {
                if (cat == "AE") return "Taxare inversa";
                if (cat == "E") return "Scutit cu drept de deducere";
                return "";
            }

            var taxGroups = invoice.InvoiceItems
                .GroupBy(i => (Category: GetItemTaxCategory(i.VatPercentage), Rate: i.VatPercentage))
                .Select(g => new
                {
                    g.Key.Category,
                    g.Key.Rate,
                    TaxableAmount = Math.Round(g.Sum(i => i.TotalPrice), 2),
                    TaxAmount = Math.Round(g.Sum(i => i.TotalPrice) * g.Key.Rate / 100m, 2)
                })
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<Invoice xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Invoice-2\" xmlns:cac=\"urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2\" xmlns:cbc=\"urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2\">");

            sb.AppendLine("  <cbc:UBLVersionID>2.1</cbc:UBLVersionID>");
            sb.AppendLine("  <cbc:CustomizationID>urn:cen.eu:en16931:2017#compliant#urn:efactura.mfinante.ro:CIUS-RO:1.0.1</cbc:CustomizationID>");
            sb.AppendLine($"  <cbc:ID>{SecurityElement.Escape(invoice.Series)}{invoice.Number:D4}</cbc:ID>");
            sb.AppendLine($"  <cbc:IssueDate>{invoice.IssueDate:yyyy-MM-dd}</cbc:IssueDate>");
            if (invoice.DueDate != default)
            {
                sb.AppendLine($"  <cbc:DueDate>{invoice.DueDate:yyyy-MM-dd}</cbc:DueDate>");
            }
            sb.AppendLine("  <cbc:InvoiceTypeCode>380</cbc:InvoiceTypeCode>");

            string finalNotes = invoice.Notes ?? "";

            if (invoice.IsCashAccountingVat)
            {
                finalNotes += string.IsNullOrEmpty(finalNotes) ? "TVA la incasare" : " # TVA la incasare";
            }
            if (invoice.IsReverseVat)
            {
                string text = "Taxare inversă conform art. 278 alin. (2) și art. 307 alin. (2) Cod fiscal";
                finalNotes += string.IsNullOrEmpty(finalNotes) ? text : $" # {text}";
            }
            if (invoice.IsIntraCommunityVat)
            {
                string text = "Scutit de TVA conform art. 294 alin. (1) lit. c) Cod fiscal";
                finalNotes += string.IsNullOrEmpty(finalNotes) ? text : $" # {text}";
            }

            if (!string.IsNullOrWhiteSpace(finalNotes))
            {
                sb.AppendLine($"  <cbc:Note>{SecurityElement.Escape(finalNotes)}</cbc:Note>");
            }

            sb.AppendLine($"  <cbc:DocumentCurrencyCode>{invoice.Currency}</cbc:DocumentCurrencyCode>");
            if (invoice.Currency != "RON")
            {
                sb.AppendLine("  <cbc:TaxCurrencyCode>RON</cbc:TaxCurrencyCode>");
            }

            // FURNIZOR
            sb.AppendLine("  <cac:AccountingSupplierParty>");
            sb.AppendLine("    <cac:Party>");
            sb.AppendLine("      <cac:PartyName>");
            sb.AppendLine($"        <cbc:Name>{SecurityElement.Escape(invoice.Company?.Name)}</cbc:Name>");
            sb.AppendLine("      </cac:PartyName>");
            sb.AppendLine("      <cac:PostalAddress>");
            sb.AppendLine($"        <cbc:StreetName>{SecurityElement.Escape(supplierAddress.Street)}</cbc:StreetName>");
            sb.AppendLine($"        <cbc:CityName>{SecurityElement.Escape(supplierAddress.City)}</cbc:CityName>");
            sb.AppendLine($"        <cbc:CountrySubentity>{SecurityElement.Escape(supplierAddress.CountyCode)}</cbc:CountrySubentity>");
            sb.AppendLine("        <cac:Country>");
            sb.AppendLine("          <cbc:IdentificationCode>RO</cbc:IdentificationCode>");
            sb.AppendLine("        </cac:Country>");
            sb.AppendLine("      </cac:PostalAddress>");
            sb.AppendLine("      <cac:PartyTaxScheme>");
            sb.AppendLine($"        <cbc:CompanyID>{SecurityElement.Escape(invoice.Company?.CUI)}</cbc:CompanyID>");
            sb.AppendLine("        <cac:TaxScheme>");
            sb.AppendLine("          <cbc:ID>VAT</cbc:ID>");
            sb.AppendLine("        </cac:TaxScheme>");
            sb.AppendLine("      </cac:PartyTaxScheme>");
            sb.AppendLine("      <cac:PartyLegalEntity>");
            sb.AppendLine($"        <cbc:RegistrationName>{SecurityElement.Escape(invoice.Company?.Name)}</cbc:RegistrationName>");
            sb.AppendLine($"        <cbc:CompanyID>{SecurityElement.Escape(invoice.Company?.TradeRegisterNumber)}</cbc:CompanyID>");
            sb.AppendLine("      </cac:PartyLegalEntity>");
            sb.AppendLine("    </cac:Party>");
            sb.AppendLine("  </cac:AccountingSupplierParty>");

            // CLIENT
            sb.AppendLine("  <cac:AccountingCustomerParty>");
            sb.AppendLine("    <cac:Party>");
            sb.AppendLine("      <cac:PartyName>");
            sb.AppendLine($"        <cbc:Name>{SecurityElement.Escape(invoice.Client?.Name)}</cbc:Name>");
            sb.AppendLine("      </cac:PartyName>");
            sb.AppendLine("      <cac:PostalAddress>");
            sb.AppendLine($"        <cbc:StreetName>{SecurityElement.Escape(customerAddress.Street)}</cbc:StreetName>");
            sb.AppendLine($"        <cbc:CityName>{SecurityElement.Escape(customerAddress.City)}</cbc:CityName>");
            sb.AppendLine($"        <cbc:CountrySubentity>{SecurityElement.Escape(customerAddress.CountyCode)}</cbc:CountrySubentity>");
            sb.AppendLine("        <cac:Country>");
            sb.AppendLine("          <cbc:IdentificationCode>RO</cbc:IdentificationCode>");
            sb.AppendLine("        </cac:Country>");
            sb.AppendLine("      </cac:PostalAddress>");
            sb.AppendLine("      <cac:PartyTaxScheme>");
            sb.AppendLine($"        <cbc:CompanyID>{SecurityElement.Escape(invoice.Client?.CUI)}</cbc:CompanyID>");
            sb.AppendLine("        <cac:TaxScheme>");
            sb.AppendLine("          <cbc:ID>VAT</cbc:ID>");
            sb.AppendLine("        </cac:TaxScheme>");
            sb.AppendLine("      </cac:PartyTaxScheme>");
            sb.AppendLine("      <cac:PartyLegalEntity>");
            sb.AppendLine($"        <cbc:RegistrationName>{SecurityElement.Escape(invoice.Client?.Name)}</cbc:RegistrationName>");
            sb.AppendLine($"        <cbc:CompanyID>{SecurityElement.Escape(invoice.Client?.TradeRegisterNumber)}</cbc:CompanyID>");
            sb.AppendLine("      </cac:PartyLegalEntity>");
            sb.AppendLine("    </cac:Party>");
            sb.AppendLine("  </cac:AccountingCustomerParty>");

            // TOTALURI TAXE
            decimal totalTaxAmount = taxGroups.Sum(g => g.TaxAmount);
            sb.AppendLine("  <cac:TaxTotal>");
            sb.AppendLine($"    <cbc:TaxAmount currencyID=\"{invoice.Currency}\">{totalTaxAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:TaxAmount>");

            foreach (var tg in taxGroups)
            {
                var exemptionReasonCode = GetExemptionReasonCode(tg.Category);
                var exemptionReason = GetExemptionReason(tg.Category);

                sb.AppendLine("    <cac:TaxSubtotal>");
                sb.AppendLine($"      <cbc:TaxableAmount currencyID=\"{invoice.Currency}\">{tg.TaxableAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:TaxableAmount>");
                sb.AppendLine($"      <cbc:TaxAmount currencyID=\"{invoice.Currency}\">{tg.TaxAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:TaxAmount>");
                sb.AppendLine("      <cac:TaxCategory>");
                sb.AppendLine($"        <cbc:ID>{tg.Category}</cbc:ID>");
                sb.AppendLine($"        <cbc:Percent>{tg.Rate.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:Percent>");
                if (!string.IsNullOrEmpty(exemptionReasonCode))
                    sb.AppendLine($"        <cbc:TaxExemptionReasonCode>{exemptionReasonCode}</cbc:TaxExemptionReasonCode>");
                if (!string.IsNullOrEmpty(exemptionReason))
                    sb.AppendLine($"        <cbc:TaxExemptionReason>{SecurityElement.Escape(exemptionReason)}</cbc:TaxExemptionReason>");
                sb.AppendLine("        <cac:TaxScheme>");
                sb.AppendLine("          <cbc:ID>VAT</cbc:ID>");
                sb.AppendLine("        </cac:TaxScheme>");
                sb.AppendLine("      </cac:TaxCategory>");
                sb.AppendLine("    </cac:TaxSubtotal>");
            }

            sb.AppendLine("  </cac:TaxTotal>");

            if (invoice.Currency != "RON")
            {
                decimal vatRon = totalTaxAmount * invoice.ExchangeRate;
                sb.AppendLine("  <cac:TaxTotal>");
                sb.AppendLine($"    <cbc:TaxAmount currencyID=\"RON\">{vatRon.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:TaxAmount>");
                sb.AppendLine("  </cac:TaxTotal>");
            }

            // TOTALURI FACTURA
            sb.AppendLine("  <cac:LegalMonetaryTotal>");
            sb.AppendLine($"    <cbc:LineExtensionAmount currencyID=\"{invoice.Currency}\">{invoice.TotalNetAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:LineExtensionAmount>");
            sb.AppendLine($"    <cbc:TaxExclusiveAmount currencyID=\"{invoice.Currency}\">{invoice.TotalNetAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:TaxExclusiveAmount>");
            sb.AppendLine($"    <cbc:TaxInclusiveAmount currencyID=\"{invoice.Currency}\">{invoice.TotalAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:TaxInclusiveAmount>");
            sb.AppendLine($"    <cbc:PayableAmount currencyID=\"{invoice.Currency}\">{invoice.TotalAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:PayableAmount>");
            sb.AppendLine("  </cac:LegalMonetaryTotal>");

            // LINIILE FACTURII
            int lineId = 1;
            foreach (var item in invoice.InvoiceItems)
            {
                string uom = item.UnitOfMeasure.ToLower() == "km" ? "KMT" : "C62";

                sb.AppendLine("  <cac:InvoiceLine>");
                sb.AppendLine($"    <cbc:ID>{lineId++}</cbc:ID>");
                sb.AppendLine($"    <cbc:InvoicedQuantity unitCode=\"{uom}\">{item.Quantity.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:InvoicedQuantity>");
                sb.AppendLine($"    <cbc:LineExtensionAmount currencyID=\"{invoice.Currency}\">{item.TotalPrice.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:LineExtensionAmount>");

                sb.AppendLine("    <cac:Item>");
                sb.AppendLine($"      <cbc:Name>{SecurityElement.Escape(item.Description)}</cbc:Name>");
                sb.AppendLine("      <cac:ClassifiedTaxCategory>");
                sb.AppendLine($"        <cbc:ID>{GetItemTaxCategory(item.VatPercentage)}</cbc:ID>");
                sb.AppendLine($"        <cbc:Percent>{item.VatPercentage.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}</cbc:Percent>");
                sb.AppendLine("        <cac:TaxScheme>");
                sb.AppendLine("          <cbc:ID>VAT</cbc:ID>");
                sb.AppendLine("        </cac:TaxScheme>");
                sb.AppendLine("      </cac:ClassifiedTaxCategory>");
                sb.AppendLine("    </cac:Item>");

                sb.AppendLine("    <cac:Price>");
                sb.AppendLine($"      <cbc:PriceAmount currencyID=\"{invoice.Currency}\">{item.UnitPrice.ToString("F6", System.Globalization.CultureInfo.InvariantCulture)}</cbc:PriceAmount>");
                sb.AppendLine($"      <cbc:BaseQuantity unitCode=\"{uom}\">1</cbc:BaseQuantity>");
                sb.AppendLine("    </cac:Price>");
                sb.AppendLine("  </cac:InvoiceLine>");
            }

            sb.AppendLine("</Invoice>");
            return sb.ToString();
        }

        private (string Street, string City, string CountyCode) ParseRomanianAddress(string? fullAddress)
        {
            if (string.IsNullOrWhiteSpace(fullAddress)) return ("-", "-", "RO-B");

            string street = fullAddress;
            string city = "-";
            string countyCode = "RO-B";

            var parts = fullAddress.Split(',').Select(p => p.Trim()).ToList();

            var countyPart = parts.FirstOrDefault(p => p.StartsWith("Jud", StringComparison.OrdinalIgnoreCase));
            if (countyPart != null)
            {
                var countyName = countyPart.Replace("Jud.", "").Replace("Judetul", "").Replace("Jud", "").Trim();
                countyCode = GetCountyCode(countyName);
                parts.Remove(countyPart);
            }

            var sectorMatch = System.Text.RegularExpressions.Regex.Match(
                fullAddress,
                @"[Ss]ect(?:or|orul|\.)\s*(\d)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (sectorMatch.Success)
            {
                city = "SECTOR" + sectorMatch.Groups[1].Value;
                countyCode = "RO-B";
                var sectorPart = parts.FirstOrDefault(p =>
                    System.Text.RegularExpressions.Regex.IsMatch(p, @"[Ss]ect(?:or|orul|\.)?\s*\d"));
                if (sectorPart != null) parts.Remove(sectorPart);
                var bPart = parts.FirstOrDefault(p =>
                    p.Contains("Bucuresti", StringComparison.OrdinalIgnoreCase) ||
                    p.Contains("București", StringComparison.OrdinalIgnoreCase));
                if (bPart != null) parts.Remove(bPart);
            }
            else
            {
                var cityPart = parts.FirstOrDefault(p => p.StartsWith("loc.", StringComparison.OrdinalIgnoreCase) ||
                                                         p.StartsWith("mun.", StringComparison.OrdinalIgnoreCase) ||
                                                         p.StartsWith("oras", StringComparison.OrdinalIgnoreCase));
                if (cityPart != null)
                {
                    city = cityPart.Replace("loc.", "", StringComparison.OrdinalIgnoreCase)
                                   .Replace("mun.", "", StringComparison.OrdinalIgnoreCase)
                                   .Replace("oras", "", StringComparison.OrdinalIgnoreCase).Trim();
                    parts.Remove(cityPart);
                }
                else if (fullAddress.Contains("Bucuresti", StringComparison.OrdinalIgnoreCase) ||
                         fullAddress.Contains("București", StringComparison.OrdinalIgnoreCase))
                {

                    city = "SECTOR1";
                    countyCode = "RO-B";
                    var bPart = parts.FirstOrDefault(p =>
                        p.Contains("Bucuresti", StringComparison.OrdinalIgnoreCase) ||
                        p.Contains("București", StringComparison.OrdinalIgnoreCase));
                    if (bPart != null) parts.Remove(bPart);
                }
            }

            var roPart = parts.FirstOrDefault(p => p.Equals("Romania", StringComparison.OrdinalIgnoreCase) || p.Equals("România", StringComparison.OrdinalIgnoreCase));
            if (roPart != null) parts.Remove(roPart);

            if (parts.Any()) street = string.Join(", ", parts);

            return (street, city, countyCode);
        }

        private string GetCountyCode(string countyName)
        {
            countyName = countyName.ToLower().Replace("ă", "a").Replace("â", "a").Replace("î", "i").Replace("ș", "s").Replace("ț", "t").Trim();
            var map = new Dictionary<string, string>
            {
                {"alba", "RO-AB"}, {"arad", "RO-AR"}, {"arges", "RO-AG"}, {"bacau", "RO-BC"},
                {"bihor", "RO-BH"}, {"bistrita-nasaud", "RO-BN"}, {"bistrita", "RO-BN"},
                {"botosani", "RO-BT"}, {"brasov", "RO-BV"}, {"braila", "RO-BR"},
                {"buzau", "RO-BZ"}, {"caras-severin", "RO-CS"}, {"caras", "RO-CS"},
                {"calarasi", "RO-CL"}, {"cluj", "RO-CJ"}, {"constanta", "RO-CT"},
                {"covasna", "RO-CV"}, {"dambovita", "RO-DB"}, {"dolj", "RO-DJ"},
                {"galati", "RO-GL"}, {"giurgiu", "RO-GR"}, {"gorj", "RO-GJ"},
                {"harghita", "RO-HR"}, {"hunedoara", "RO-HD"}, {"ialomita", "RO-IL"},
                {"iasi", "RO-IS"}, {"ilfov", "RO-IF"}, {"maramures", "RO-MM"},
                {"mehedinti", "RO-MH"}, {"mures", "RO-MS"}, {"neamt", "RO-NT"},
                {"olt", "RO-OT"}, {"prahova", "RO-PH"}, {"satu mare", "RO-SM"},
                {"salaj", "RO-SJ"}, {"sibiu", "RO-SB"}, {"suceava", "RO-SV"},
                {"teleorman", "RO-TR"}, {"timis", "RO-TM"}, {"tulcea", "RO-TL"},
                {"vaslui", "RO-VS"}, {"valcea", "RO-VL"}, {"vrancea", "RO-VN"},
                {"bucuresti", "RO-B"}
            };

            foreach (var key in map.Keys)
            {
                if (countyName.Contains(key)) return map[key];
            }

            return "RO-XX";
        }
    }
}
