using FleetDocs.Api.Models;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Writer;

namespace FleetDocs.Api.Services;

/// <summary>
/// Generates simple mock PDF documents for seed/demo data so preview and download work
/// without a real SharePoint Embedded container.
/// </summary>
public static class MockDocumentService
{
    private static readonly Dictionary<string, string> DocumentTitles = new()
    {
        ["VehicleRegistration"] = "CERTIFICATE OF REGISTRATION",
        ["Insurance"] = "MOTOR VEHICLE INSURANCE POLICY",
        ["PermitFitnessCertificate"] = "PERMIT / FITNESS CERTIFICATE",
        ["PollutionCertificate"] = "POLLUTION UNDER CONTROL CERTIFICATE",
        ["MaintenanceReport"] = "VEHICLE MAINTENANCE REPORT",
        ["DriverLicense"] = "DRIVING LICENCE",
    };

    public static Stream GenerateMockPdf(ComplianceDocument doc)
    {
        var builder = new PdfDocumentBuilder();
        var page = builder.AddPage(595, 842); // A4 size in points
        var font = builder.AddStandard14Font(UglyToad.PdfPig.Fonts.Standard14Fonts.Standard14Font.Helvetica);
        var fontBold = builder.AddStandard14Font(UglyToad.PdfPig.Fonts.Standard14Fonts.Standard14Font.HelveticaBold);

        var typeName = doc.DocumentType.ToString();
        var title = DocumentTitles.GetValueOrDefault(typeName, typeName);

        var y = 750.0;

        // Header
        page.AddText("GOVERNMENT OF INDIA", 10, new PdfPoint(220, y), font);
        y -= 20;
        page.AddText("MINISTRY OF ROAD TRANSPORT & HIGHWAYS", 9, new PdfPoint(180, y), font);
        y -= 40;

        // Title
        page.AddText(title, 16, new PdfPoint(120, y), fontBold);
        y -= 40;

        // Divider line text
        page.AddText("-----------------------------------------------------", 10, new PdfPoint(50, y), font);
        y -= 30;

        // Document details
        void AddField(string label, string value)
        {
            page.AddText(label, 10, new PdfPoint(60, y), fontBold);
            page.AddText(value, 10, new PdfPoint(250, y), font);
            y -= 22;
        }

        AddField("Document Type:", title);
        AddField("File Name:", doc.FileName);
        AddField("Registration No:", ExtractRegNumber(doc));
        AddField("Document Number:", $"DOC-{doc.Id.ToString()[..8].ToUpper()}");

        y -= 10;
        AddField("Date of Issue:", doc.UploadedAt.ToString("dd/MM/yyyy"));
        AddField("Valid Until:", doc.ExpiryDate.ToString("dd/MM/yyyy"));
        AddField("Uploaded By:", doc.UploadedBy);

        y -= 10;
        var status = doc.ApprovalStatus.ToString();
        AddField("Status:", status);
        AddField("Version:", doc.Version.ToString());

        y -= 30;
        page.AddText("-----------------------------------------------------", 10, new PdfPoint(50, y), font);
        y -= 30;

        // Add type-specific content
        switch (doc.DocumentType)
        {
            case DocumentType.Insurance:
                AddField("Policy No:", $"POL/{DateTime.Now.Year}/{doc.Id.ToString()[..6].ToUpper()}");
                AddField("Premium Amount:", "Rs. 24,500.00");
                AddField("Name of Insured:", doc.UploadedBy.Split('@')[0]);
                AddField("Insurance Company:", "National Insurance Co. Ltd.");
                AddField("Coverage:", "Comprehensive - Third Party + Own Damage");
                break;
            case DocumentType.VehicleRegistration:
                AddField("Registration No:", ExtractRegNumber(doc));
                AddField("Registering Authority:", "RTO " + ExtractRegNumber(doc).Split('-')[0]);
                AddField("Owner Name:", doc.UploadedBy.Split('@')[0]);
                AddField("Vehicle Class:", "Heavy Goods Vehicle (HGV)");
                AddField("Chassis No:", $"CH{doc.Id.ToString()[..10].ToUpper()}");
                break;
            case DocumentType.PollutionCertificate:
                AddField("PUC Certificate No:", $"PUC/{DateTime.Now.Year}/{doc.Id.ToString()[..6].ToUpper()}");
                AddField("Emission Standard:", "BS-VI Compliant");
                AddField("Test Result:", "PASS");
                AddField("Testing Agency:", "Authorised Emission Testing Centre");
                break;
            case DocumentType.PermitFitnessCertificate:
                AddField("Permit No:", $"NP/{DateTime.Now.Year}/{doc.Id.ToString()[..6].ToUpper()}");
                AddField("Permit Type:", "National Permit");
                AddField("Transport Authority:", "State Transport Authority");
                AddField("Fitness Valid:", doc.ExpiryDate.ToString("dd/MM/yyyy"));
                break;
            case DocumentType.DriverLicense:
                AddField("DL No:", $"DL-{doc.Id.ToString()[..8].ToUpper()}");
                AddField("Licence Holder:", doc.UploadedBy.Split('@')[0]);
                AddField("Vehicle Categories:", "HMV, LMV, MCWG");
                AddField("Issuing Authority:", "Regional Transport Office");
                break;
            case DocumentType.MaintenanceReport:
                AddField("Service ID:", $"SVC/{DateTime.Now.Year}/{doc.Id.ToString()[..6].ToUpper()}");
                AddField("Inspection Type:", "Periodic Maintenance");
                AddField("Condition:", "Satisfactory");
                AddField("Next Service Due:", doc.ExpiryDate.ToString("dd/MM/yyyy"));
                break;
        }

        y -= 40;
        page.AddText("This is a system-generated demo document for FleetDocs.", 8, new PdfPoint(140, y), font);
        y -= 15;
        page.AddText("Powered by SharePoint Embedded | FleetDocs Hackathon 2026", 8, new PdfPoint(140, y), font);

        var bytes = builder.Build();
        return new MemoryStream(bytes);
    }

    private static string ExtractRegNumber(ComplianceDocument doc)
    {
        // Try to extract from filename like MH12AB1234_RC.pdf -> MH-12-AB-1234
        var name = Path.GetFileNameWithoutExtension(doc.FileName).Split('_')[0];
        if (name.Length >= 8)
        {
            // Try pattern: XX00XX0000
            var upper = name.ToUpperInvariant();
            if (char.IsLetter(upper[0]) && char.IsLetter(upper[1]) && char.IsDigit(upper[2]))
            {
                var i = 2;
                while (i < upper.Length && char.IsDigit(upper[i])) i++;
                var j = i;
                while (j < upper.Length && char.IsLetter(upper[j])) j++;
                if (i > 2 && j > i)
                    return $"{upper[..2]}-{upper[2..i]}-{upper[i..j]}-{upper[j..]}";
            }
        }
        return name;
    }
}
