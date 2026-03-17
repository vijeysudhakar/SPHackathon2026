using System.Globalization;
using System.Text.RegularExpressions;
using FleetDocs.Api.Models;
using UglyToad.PdfPig;

namespace FleetDocs.Api.Services;

public interface IMetadataExtractionService
{
    Task<ExtractedMetadata> ExtractAsync(Stream fileStream, string fileName);
}

public class ExtractedMetadata
{
    public DocumentType? DocumentType { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? IssueDate { get; set; }
    public string? DocumentNumber { get; set; }
    public string? VehicleNumber { get; set; }
    public string? HolderName { get; set; }
    public string? Insurer { get; set; }
    public string? RawText { get; set; }
    public Dictionary<string, string> Properties { get; set; } = new();
}

public partial class MetadataExtractionService : IMetadataExtractionService
{
    private readonly ILogger<MetadataExtractionService> _logger;

    public MetadataExtractionService(ILogger<MetadataExtractionService> logger)
    {
        _logger = logger;
    }

    public Task<ExtractedMetadata> ExtractAsync(Stream fileStream, string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var metadata = new ExtractedMetadata();

        if (ext == ".pdf")
        {
            ExtractFromPdf(fileStream, metadata);
        }
        else
        {
            // For non-PDF files, try to infer document type from filename
            InferFromFileName(fileName, metadata);
        }

        return Task.FromResult(metadata);
    }

    private void ExtractFromPdf(Stream stream, ExtractedMetadata metadata)
    {
        try
        {
            // Copy to MemoryStream since PdfPig needs a seekable stream
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            ms.Position = 0;

            using var document = PdfDocument.Open(ms);

            // Extract PDF metadata properties
            var info = document.Information;
            if (!string.IsNullOrEmpty(info.Title))
                metadata.Properties["Title"] = info.Title;
            if (!string.IsNullOrEmpty(info.Author))
                metadata.Properties["Author"] = info.Author;
            if (!string.IsNullOrEmpty(info.Creator))
                metadata.Properties["Creator"] = info.Creator;
            if (!string.IsNullOrEmpty(info.Producer))
                metadata.Properties["Producer"] = info.Producer;
            if (!string.IsNullOrEmpty(info.Subject))
                metadata.Properties["Subject"] = info.Subject;
            if (!string.IsNullOrEmpty(info.CreationDate))
                metadata.Properties["CreatedDate"] = info.CreationDate;
            if (!string.IsNullOrEmpty(info.ModifiedDate))
                metadata.Properties["ModifiedDate"] = info.ModifiedDate;

            metadata.Properties["PageCount"] = document.NumberOfPages.ToString();

            // Extract all text
            var allText = string.Join("\n",
                document.GetPages().Select(p => p.Text));
            metadata.RawText = allText.Length > 2000 ? allText[..2000] : allText;

            // Parse structured data from text
            ParseDocumentType(allText, metadata);
            ParseDates(allText, metadata);
            ParseVehicleNumber(allText, metadata);
            ParseDocumentNumber(allText, metadata);
            ParseHolderName(allText, metadata);
            ParseInsurer(allText, metadata);
            ParseVehicleDetails(allText, metadata);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to extract PDF metadata");
        }
    }

    private static void ParseDocumentType(string text, ExtractedMetadata metadata)
    {
        var lower = text.ToLowerInvariant();

        // Check Vehicle Registration BEFORE Insurance — registration docs often contain
        // words like "insured" or "insurance" which would cause a false match.
        if (ContainsAny(lower, "registration certificate", "form 23", "registering authority", "registration no", "certificate of registration"))
            metadata.DocumentType = DocumentType.VehicleRegistration;
        else if (ContainsAny(lower, "driving licence", "driving license", "driver license", "licence no", "license no", "dl no", "driver identification", "driver id", "heavy vehicle qualified"))
            metadata.DocumentType = DocumentType.DriverLicense;
        else if (ContainsAny(lower, "fitness certificate", "permit", "fitness", "transport authority", "national permit"))
            metadata.DocumentType = DocumentType.PermitFitnessCertificate;
        else if (ContainsAny(lower, "pollution", "emission", "puc", "pollution under control"))
            metadata.DocumentType = DocumentType.PollutionCertificate;
        else if (ContainsAny(lower, "maintenance", "service report", "inspection report", "repair"))
            metadata.DocumentType = DocumentType.MaintenanceReport;
        else if (ContainsAny(lower, "insurance", "policy no", "premium", "indemnity", "coverage"))
            metadata.DocumentType = DocumentType.Insurance;
    }

    private static void ParseDates(string text, ExtractedMetadata metadata)
    {
        // Look for expiry/validity date patterns
        var expiryPatterns = new[]
        {
            // "Validity Upto (Sample) 17 Jan 2040" — skip parenthesized text
            @"(?:validity?\s*(?:up\s*to|till|until|upto)|expir(?:y|es|ation)\s*(?:date)?|date\s*of\s*expiry|valid\s*to)\s*(?:\([^)]*\))?\s*[:\-]?\s*(\d{1,2}\s+[A-Za-z]{3,9}\s+\d{4})",
            @"(?:validity?\s*(?:up\s*to|till|until|upto)|expir(?:y|es|ation)\s*(?:date)?|date\s*of\s*expiry|valid\s*to)\s*(?:\([^)]*\))?\s*[:\-]?\s*(\d{1,2}[\-/\.]\d{1,2}[\-/\.]\d{2,4})",
            @"(?:validity?\s*(?:up\s*to|till|until|upto)|expir(?:y|es|ation)\s*(?:date)?|date\s*of\s*expiry|valid\s*to)\s*(?:\([^)]*\))?\s*[:\-]?\s*(\d{2,4}[\-/\.]\d{1,2}[\-/\.]\d{1,2})",
            @"(?:to|end)\s*[:\-]?\s*(\d{1,2}[\-/\.]\d{1,2}[\-/\.]\d{2,4})",
            @"(?:to|end)\s*[:\-]?\s*(\d{1,2}\s+[A-Za-z]{3,9}\s+\d{4})",
            // Pattern: "16 Mar 2026 — 15 Mar 2028" (take the second date as expiry)
            @"\d{1,2}\s+[A-Za-z]{3,9}\s+\d{4}\s*[\-—]+\s*(\d{1,2}\s+[A-Za-z]{3,9}\s+\d{4})",
        };

        foreach (var pattern in expiryPatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success && TryParseDate(match.Groups[1].Value, out var date))
            {
                metadata.ExpiryDate = date;
                break;
            }
        }

        // Look for issue date
        var issuePatterns = new[]
        {
            @"(?:date\s*of\s*issue|issue\s*date|issued\s*on|valid\s*from|from|start)\s*[:\-]?\s*(\d{1,2}[\-/\.]\d{1,2}[\-/\.]\d{2,4})",
            @"(?:date\s*of\s*issue|issue\s*date|issued\s*on|valid\s*from|from|start)\s*[:\-]?\s*(\d{1,2}\s+[A-Za-z]{3,9}\s+\d{4})",
        };

        foreach (var pattern in issuePatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success && TryParseDate(match.Groups[1].Value, out var date))
            {
                metadata.IssueDate = date.ToString("yyyy-MM-dd");
                break;
            }
        }
    }

    private static void ParseVehicleNumber(string text, ExtractedMetadata metadata)
    {
        // Indian vehicle registration pattern: XX00XX0000 or XX-00-XX-0000
        // Handles "Registration No. TN20ST1909", "Vehicle No: MH-12-AB-1234"
        var regPatterns = new[]
        {
            @"(?:vehicle\s*(?:no|number|reg)|registration\s*(?:no|number))\s*\.?\s*(?:\([^)]*\))?\s*[:\-]?\s*([A-Z]{2}[\s\-]?\d{1,2}[\s\-]?[A-Z]{1,3}[\s\-]?\d{1,4})",
            @"(?:reg(?:istration)?\s*(?:no|number|#))\s*\.?\s*[:\-]?\s*([A-Z]{2}\d{2}[A-Z]{1,3}\d{1,4})",
        };

        foreach (var pattern in regPatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                metadata.VehicleNumber = match.Groups[1].Value.Trim().ToUpperInvariant();
                metadata.Properties["VehicleNumber"] = metadata.VehicleNumber;
                return;
            }
        }

        {
            // Try standalone pattern
            var standaloneMatch = Regex.Match(text,
                @"\b([A-Z]{2}\d{2}[A-Z]{1,3}\d{1,4})\b");
            if (standaloneMatch.Success)
            {
                metadata.VehicleNumber = standaloneMatch.Groups[1].Value.Trim();
                metadata.Properties["VehicleNumber"] = metadata.VehicleNumber;
            }
        }
    }

    private static void ParseDocumentNumber(string text, ExtractedMetadata metadata)
    {
        var patterns = new[]
        {
            @"(?:policy\s*(?:no|number))\s*[:\-]?\s*([A-Z0-9\-/]+)",
            @"(?:certificate\s*(?:no|number))\s*[:\-]?\s*([A-Z0-9\-/]+)",
            @"(?:permit\s*(?:no|number))\s*[:\-]?\s*([A-Z0-9\-/]+)",
            @"(?:dl\s*(?:no|number)|licence\s*(?:no|number)|license\s*(?:no|number))\s*[:\-]?\s*([A-Z0-9\-/]+)",
            @"(?:driver\s*id)\s*[:\-]?\s*([A-Z0-9\-/]+)",
        };

        foreach (var pattern in patterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                metadata.DocumentNumber = match.Groups[1].Value.Trim();
                metadata.Properties["DocumentNumber"] = metadata.DocumentNumber;
                break;
            }
        }
    }

    private static void ParseHolderName(string text, ExtractedMetadata metadata)
    {
        var patterns = new[]
        {
            @"(?:name\s*of\s*(?:insured|holder|owner|applicant)|insured\s*name|driver\s*name)\s*[:\-]?\s*([A-Za-z\s\.]+?)(?:\n|$|,|\d|\()",
            @"(?:name)\s*[:\-]\s*([A-Za-z\s\.]+?)(?:\n|$|,|\d|\()",
        };

        foreach (var pattern in patterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var name = match.Groups[1].Value.Trim();
                if (name.Length >= 3 && name.Length <= 60)
                {
                    metadata.HolderName = name;
                    metadata.Properties["HolderName"] = name;
                    break;
                }
            }
        }
    }

    private static void ParseInsurer(string text, ExtractedMetadata metadata)
    {
        var patterns = new[]
        {
            @"(?:insurer|insurance\s*company|underwritten\s*by|issued\s*by)\s*[:\-]?\s*([A-Za-z\s\.&]+?)(?:\n|$|,|\d)",
        };

        foreach (var pattern in patterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var insurer = match.Groups[1].Value.Trim();
                if (insurer.Length >= 3)
                {
                    metadata.Insurer = insurer;
                    metadata.Properties["Insurer"] = insurer;
                    break;
                }
            }
        }
    }

    private static bool TryParseDate(string value, out DateTime result)
    {
        var formats = new[]
        {
            "dd/MM/yyyy", "dd-MM-yyyy", "dd.MM.yyyy",
            "MM/dd/yyyy", "MM-dd-yyyy",
            "yyyy-MM-dd", "yyyy/MM/dd",
            "dd/MM/yy", "dd-MM-yy",
            "d MMM yyyy", "dd MMM yyyy",
            "d MMMM yyyy", "dd MMMM yyyy",
        };

        return DateTime.TryParseExact(value.Trim(), formats,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
    }

    private static bool ContainsAny(string text, params string[] keywords)
        => keywords.Any(text.Contains);

    private static void ParseVehicleDetails(string text, ExtractedMetadata metadata)
    {
        // Extract Make — handles "Make / Model Mercedes-Benz Truck" and "Make: Tata"
        var makePatterns = new[]
        {
            @"(?:make\s*/\s*model|make\s*&\s*model)\s*[:\-]?\s*([A-Za-z\s\.\-&]+?)(?:\(|$|\n|Vehicle|Model\s*Year)",
            @"(?:maker|make|manufacturer|mfg)\s*[:\-]?\s*([A-Za-z\s\.&\-]+?)(?:\n|$|,|\d|\()",
            @"(?:maker's\s*name)\s*[:\-]?\s*([A-Za-z\s\.&\-]+?)(?:\n|$|,|\d|\()",
        };
        foreach (var pattern in makePatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var make = match.Groups[1].Value.Trim();
                // Remove trailing "Truck", "Bus" etc from make
                make = Regex.Replace(make, @"\s+(Truck|Bus|Van|Car|Vehicle)\s*$", "", RegexOptions.IgnoreCase).Trim();
                if (make.Length >= 2 && make.Length <= 50)
                {
                    metadata.Properties["Make"] = make;
                    break;
                }
            }
        }

        // Extract Model — handles "Model Year 2024" pattern and standalone "Model: Prima"
        var modelPatterns = new[]
        {
            @"(?:vehicle\s*model|model\s*name)\s*[:\-]?\s*([A-Za-z0-9\s\.\-]+?)(?:\n|$|,|\()",
            // Don't match "Model Year" — that's the year field
        };
        foreach (var pattern in modelPatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var model = match.Groups[1].Value.Trim();
                if (model.Length >= 2 && model.Length <= 50)
                {
                    metadata.Properties["Model"] = model;
                    break;
                }
            }
        }
        // If Make was "Make / Model" combined, try to split into Make + Model
        if (!metadata.Properties.ContainsKey("Model") && metadata.Properties.ContainsKey("Make"))
        {
            var make = metadata.Properties["Make"];
            // e.g. "Mercedes-Benz" — the model might be "Truck" which we stripped, check original text
            var modelFromMakePattern = Regex.Match(text,
                @"(?:make\s*/\s*model|make\s*&\s*model)\s*[:\-]?\s*[A-Za-z\s\.\-&]+?\s+(Truck|Bus|Van|Car|[A-Z][a-z]+\s+\d+[A-Za-z]*)\s*\(",
                RegexOptions.IgnoreCase);
            if (modelFromMakePattern.Success)
            {
                metadata.Properties["Model"] = modelFromMakePattern.Groups[1].Value.Trim();
            }
            else
            {
                metadata.Properties["Model"] = "Truck";
            }
        }

        // Extract Year — handles "Model Year 2024", "Year of Manufacture", "Year: 2024"
        var yearPatterns = new[]
        {
            @"(?:model\s*year|year\s*of\s*(?:manufacture|mfg|registration)|mfg\s*year|manufacturing\s*year)\s*[:\-]?\s*(\d{4})",
            @"(?:year)\s*[:\-]\s*(\d{4})",
        };
        foreach (var pattern in yearPatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                metadata.Properties["Year"] = match.Groups[1].Value.Trim();
                break;
            }
        }

        // Extract Chassis/VIN — handles "VIN / Chassis (Sample) SAMPLEVIN..." and "Chassis No: ..."
        var chassisPatterns = new[]
        {
            @"(?:vin\s*/\s*chassis|chassis\s*/\s*vin)\s*(?:\([^)]*\))?\s*[:\-]?\s*([A-Z0-9]{6,25})",
            @"(?:chassis\s*(?:no|number)|vin|vehicle\s*identification\s*(?:no|number))\s*(?:\([^)]*\))?\s*[:\-]?\s*([A-Z0-9\-]{6,25})",
        };
        foreach (var pattern in chassisPatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var chassis = match.Groups[1].Value.Trim().ToUpperInvariant();
                metadata.Properties["ChassisNo"] = chassis;
                metadata.Properties["VIN"] = chassis;
                break;
            }
        }

        // Extract Engine Number — handles "Engine No. (Sample) ENG15262525"
        var enginePatterns = new[]
        {
            @"(?:engine\s*(?:no|number))\s*\.?\s*(?:\([^)]*\))?\s*[:\-]?\s*([A-Z0-9\-]{4,25})",
        };
        foreach (var pattern in enginePatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                metadata.Properties["EngineNo"] = match.Groups[1].Value.Trim().ToUpperInvariant();
                break;
            }
        }

        // Extract Vehicle Class / Type — handles "Vehicle Type Truck"
        var classPatterns = new[]
        {
            @"(?:class\s*of\s*vehicle|vehicle\s*(?:class|type|category))\s*[:\-]?\s*([A-Za-z\s\(\)\/]+?)(?:\n|$|,|\d|QR)",
        };
        foreach (var pattern in classPatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var vclass = match.Groups[1].Value.Trim();
                if (vclass.Length >= 2)
                {
                    metadata.Properties["VehicleClass"] = vclass;
                    break;
                }
            }
        }

        // Extract Fuel Type
        var fuelPatterns = new[]
        {
            @"(?:fuel|fuel\s*type)\s*[:\-]?\s*(diesel|petrol|cng|lpg|electric|hybrid|ev)",
        };
        foreach (var pattern in fuelPatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                metadata.Properties["FuelType"] = match.Groups[1].Value.Trim();
                break;
            }
        }
    }

    private static void InferFromFileName(string fileName, ExtractedMetadata metadata)
    {
        var lower = fileName.ToLowerInvariant();

        if (ContainsAny(lower, "insurance", "policy"))
            metadata.DocumentType = DocumentType.Insurance;
        else if (ContainsAny(lower, "registration", "rc", "reg"))
            metadata.DocumentType = DocumentType.VehicleRegistration;
        else if (ContainsAny(lower, "permit", "fitness"))
            metadata.DocumentType = DocumentType.PermitFitnessCertificate;
        else if (ContainsAny(lower, "pollution", "puc", "emission"))
            metadata.DocumentType = DocumentType.PollutionCertificate;
        else if (ContainsAny(lower, "maintenance", "service", "repair"))
            metadata.DocumentType = DocumentType.MaintenanceReport;
        else if (ContainsAny(lower, "license", "licence", "dl", "driving"))
            metadata.DocumentType = DocumentType.DriverLicense;
    }
}
