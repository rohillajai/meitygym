using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using GoIGymMS.Models.Entities;
using GoIGymMS.Services.Interfaces;

namespace GoIGymMS.Services.Implementations
{
    public class PdfGeneratorService : IPdfGenerator
    {
        private readonly IQrCodeGenerator _qrCodeGenerator;

        public PdfGeneratorService(IQrCodeGenerator qrCodeGenerator)
        {
            _qrCodeGenerator = qrCodeGenerator;
        }

        public byte[] GenerateGymPassPdf(Member member, Membership membership, QrPass qrPass)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var qrBase64 = _qrCodeGenerator.GenerateQrCodeBase64(qrPass.QrContent);
            var qrBytes = Convert.FromBase64String(qrBase64);

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A5.Landscape());
                    page.Margin(20);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("Government of India").FontSize(8).FontColor(Colors.Grey.Medium);
                            col.Item().Text("NATIONAL GYM MANAGEMENT SYSTEM").Bold().FontSize(14).FontColor("#0b3c5d");
                            col.Item().Text("Digital Gym Pass / डिजिटल जिम पास").FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                    });

                    page.Content().PaddingVertical(10).Row(row =>
                    {
                        row.RelativeItem(3).Column(col =>
                        {
                            col.Item().PaddingBottom(8).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Text("MEMBER DETAILS").Bold().FontSize(11).FontColor("#0b3c5d");

                            col.Item().PaddingTop(8).Row(r =>
                            {
                                r.RelativeItem().Text(t =>
                                {
                                    t.Span("Gym Number: ").SemiBold();
                                    t.Span(member.GymNumber).FontColor("#FF9933");
                                });
                            });

                            col.Item().PaddingTop(4).Row(r =>
                            {
                                r.RelativeItem().Text(t =>
                                {
                                    t.Span("Employee Name: ").SemiBold();
                                    t.Span(member.EmployeeName);
                                });
                            });

                            col.Item().PaddingTop(4).Row(r =>
                            {
                                r.RelativeItem().Text(t =>
                                {
                                    t.Span("Designation: ").SemiBold();
                                    t.Span(member.Designation);
                                });
                            });

                            col.Item().PaddingTop(4).Row(r =>
                            {
                                r.RelativeItem().Text(t =>
                                {
                                    t.Span("Ministry: ").SemiBold();
                                    t.Span(member.MinistryDepartment);
                                });
                            });

                            col.Item().PaddingTop(4).Row(r =>
                            {
                                r.RelativeItem().Text(t =>
                                {
                                    t.Span("Plan: ").SemiBold();
                                    t.Span(membership.MembershipType);
                                });
                            });

                            col.Item().PaddingTop(4).Row(r =>
                            {
                                r.RelativeItem().Text(t =>
                                {
                                    t.Span("Valid From: ").SemiBold();
                                    t.Span(membership.StartDate?.ToString("dd MMM yyyy") ?? "N/A");
                                });
                                r.RelativeItem().Text(t =>
                                {
                                    t.Span("Valid Till: ").SemiBold();
                                    t.Span(membership.EndDate?.ToString("dd MMM yyyy") ?? "N/A").FontColor(Colors.Red.Medium);
                                });
                            });

                            col.Item().PaddingTop(12).Background("#f5f7fa").Padding(8).Text("This pass must be presented at the gym entrance. Security will scan the QR code for verification.").FontSize(8).FontColor(Colors.Grey.Darken1);
                        });

                        row.ConstantItem(20);

                        row.RelativeItem(2).Column(col =>
                        {
                            col.Item().AlignCenter().PaddingBottom(5).Text("SCAN TO VERIFY").Bold().FontSize(9).FontColor("#0b3c5d");
                            col.Item().AlignCenter().Width(150).Height(150).Image(qrBytes);
                            col.Item().PaddingTop(5).AlignCenter().Text(member.GymNumber).FontSize(8).FontColor(Colors.Grey.Medium);
                        });
                    });

                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Height(4).Background("#FF9933");
                            col.Item().PaddingTop(4).Text($"Generated on {DateTime.UtcNow:dd MMM yyyy} | Government Gym Management System | Government of India").FontSize(7).FontColor(Colors.Grey.Medium).AlignCenter();
                        });
                    });
                });
            });

            using var stream = new MemoryStream();
            document.GeneratePdf(stream);
            return stream.ToArray();
        }

        public byte[] GenerateAttendanceReportPdf(IEnumerable<Attendance> attendances, string reportTitle)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var attendanceList = attendances.ToList();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("Government of India - National Gym Management System").FontSize(8).FontColor(Colors.Grey.Medium);
                        col.Item().Text(reportTitle).Bold().FontSize(14).FontColor("#0b3c5d");
                        col.Item().Text($"Generated on {DateTime.UtcNow:dd MMM yyyy HH:mm} UTC").FontSize(8).FontColor(Colors.Grey.Darken1);
                        col.Item().PaddingTop(5).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                    });

                    page.Content().PaddingVertical(10).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(40);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.5f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background("#0b3c5d").Padding(5).Text("#").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0b3c5d").Padding(5).Text("Gym Number").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0b3c5d").Padding(5).Text("Employee Name").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0b3c5d").Padding(5).Text("Date").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0b3c5d").Padding(5).Text("Entry Time").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0b3c5d").Padding(5).Text("Exit Time").FontColor(Colors.White).Bold();
                        });

                        int index = 0;
                        foreach (var entry in attendanceList)
                        {
                            index++;
                            var bg = index % 2 == 0 ? Colors.Grey.Lighten4 : Colors.White;

                            table.Cell().Background(bg).Padding(4).Text(index.ToString());
                            table.Cell().Background(bg).Padding(4).Text(entry.Member?.GymNumber ?? "N/A");
                            table.Cell().Background(bg).Padding(4).Text(entry.Member?.EmployeeName ?? "N/A");
                            table.Cell().Background(bg).Padding(4).Text(entry.AttendanceDate.ToString("dd MMM yyyy"));
                            table.Cell().Background(bg).Padding(4).Text(entry.EntryTime.ToString("hh:mm tt"));
                            table.Cell().Background(bg).Padding(4).Text(entry.ExitTime?.ToString("hh:mm tt") ?? "--");
                        }
                    });

                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.Span("Page ");
                        t.CurrentPageNumber();
                        t.Span(" of ");
                        t.TotalPages();
                    });
                });
            });

            using var stream = new MemoryStream();
            document.GeneratePdf(stream);
            return stream.ToArray();
        }
    }
}
