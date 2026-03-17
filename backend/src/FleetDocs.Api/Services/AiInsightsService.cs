using FleetDocs.Api.DTOs;
using FleetDocs.Api.Models;
using FleetDocs.Api.Repositories;

namespace FleetDocs.Api.Services;

public interface IAiInsightsService
{
    Task<AiRiskAnalysisResponse> GetRiskAnalysisAsync();
}

public class AiInsightsService : IAiInsightsService
{
    private static readonly DocumentType[] MandatoryDocTypes =
    {
        DocumentType.VehicleRegistration,
        DocumentType.Insurance,
        DocumentType.PermitFitnessCertificate,
        DocumentType.PollutionCertificate,
        DocumentType.MaintenanceReport
    };

    private readonly ITruckRepository _truckRepo;
    private readonly IDocumentRepository _documentRepo;

    public AiInsightsService(ITruckRepository truckRepo, IDocumentRepository documentRepo)
    {
        _truckRepo = truckRepo;
        _documentRepo = documentRepo;
    }

    public async Task<AiRiskAnalysisResponse> GetRiskAnalysisAsync()
    {
        var trucks = (await _truckRepo.GetAllAsync()).ToList();
        var allDocs = (await _documentRepo.GetAllWithRelationsAsync()).ToList();
        var now = DateTime.UtcNow;

        var truckRisks = new List<TruckRiskDto>();
        var insights = new List<InsightItem>();
        var missingDocSummary = new Dictionary<string, int>();

        foreach (var docType in MandatoryDocTypes)
            missingDocSummary[docType.ToString()] = 0;

        var fleetExpiredInsurance = 0;
        var fleetExpiredRegistration = 0;
        var fleetMissingMaintenance = 0;

        foreach (var truck in trucks)
        {
            var truckDocs = allDocs.Where(d => d.TruckId == truck.Id).ToList();
            var uploadedTypes = truckDocs.Select(d => d.DocumentType).Distinct().ToHashSet();

            var missingCount = 0;
            var expiringCount = 0;
            var riskScore = 0;

            foreach (var docType in MandatoryDocTypes)
            {
                if (!uploadedTypes.Contains(docType))
                {
                    missingCount++;
                    riskScore += 20;
                    missingDocSummary[docType.ToString()]++;
                }
            }

            foreach (var doc in truckDocs)
            {
                if (doc.ExpiryDate < now)
                {
                    riskScore += 25;

                    if (doc.DocumentType == DocumentType.Insurance)
                        fleetExpiredInsurance++;
                    if (doc.DocumentType == DocumentType.VehicleRegistration)
                        fleetExpiredRegistration++;
                }
                else if (doc.ExpiryDate <= now.AddDays(30))
                {
                    expiringCount++;
                    riskScore += 15;
                }
            }

            if (!uploadedTypes.Contains(DocumentType.MaintenanceReport))
                fleetMissingMaintenance++;

            riskScore = Math.Min(riskScore, 100);

            var customerName = truck.Customer?.Name ?? "Unknown";

            truckRisks.Add(new TruckRiskDto(
                truck.Id,
                truck.RegistrationNumber,
                customerName,
                riskScore,
                missingCount,
                expiringCount
            ));
        }

        if (fleetExpiredInsurance > 0)
        {
            insights.Add(new InsightItem(
                "Insurance",
                fleetExpiredInsurance >= 3 ? "Critical" : "High",
                $"{fleetExpiredInsurance} truck(s) have expired insurance documents",
                "Immediately renew insurance policies and upload updated certificates"
            ));
        }

        if (fleetExpiredRegistration > 0)
        {
            insights.Add(new InsightItem(
                "Registration",
                fleetExpiredRegistration >= 3 ? "Critical" : "High",
                $"{fleetExpiredRegistration} truck(s) have expired vehicle registration",
                "Renew vehicle registrations to avoid penalties and operational downtime"
            ));
        }

        if (fleetMissingMaintenance > 0)
        {
            insights.Add(new InsightItem(
                "Maintenance",
                fleetMissingMaintenance >= trucks.Count / 2 ? "High" : "Medium",
                $"Fleet-wide maintenance gap detected — {fleetMissingMaintenance} truck(s) missing maintenance reports",
                "Schedule maintenance inspections and upload reports for all affected vehicles"
            ));
        }

        var totalMissing = missingDocSummary.Values.Sum();
        if (totalMissing > 0)
        {
            insights.Add(new InsightItem(
                "Compliance",
                totalMissing > trucks.Count ? "High" : "Medium",
                $"{totalMissing} mandatory document(s) missing across the fleet",
                "Prioritize uploading missing documents to improve overall compliance score"
            ));
        }

        var expiringNext30 = allDocs.Count(d => d.ExpiryDate > now && d.ExpiryDate <= now.AddDays(30));
        if (expiringNext30 > 0)
        {
            insights.Add(new InsightItem(
                "Expiry",
                expiringNext30 >= 5 ? "High" : "Medium",
                $"{expiringNext30} document(s) expiring within the next 30 days",
                "Set up renewal reminders and begin the renewal process for expiring documents"
            ));
        }

        if (insights.Count == 0)
        {
            insights.Add(new InsightItem(
                "Compliance",
                "Low",
                "Fleet compliance is in good standing — no critical issues detected",
                "Continue regular monitoring and timely document renewals"
            ));
        }

        var overallRiskScore = truckRisks.Count > 0
            ? Math.Min((int)Math.Round(truckRisks.Average(t => t.RiskScore)), 100)
            : 0;

        var overallRiskLevel = overallRiskScore switch
        {
            <= 25 => "Low",
            <= 50 => "Medium",
            <= 75 => "High",
            _ => "Critical"
        };

        var topRiskyTrucks = truckRisks
            .OrderByDescending(t => t.RiskScore)
            .Take(10)
            .ToList();

        var trendIndicators = GenerateTrendIndicators(allDocs, now);

        return new AiRiskAnalysisResponse(
            DateTime.UtcNow,
            overallRiskLevel,
            overallRiskScore,
            insights,
            topRiskyTrucks,
            missingDocSummary,
            trendIndicators
        );
    }

    private static List<TrendIndicator> GenerateTrendIndicators(
        List<ComplianceDocument> allDocs, DateTime now)
    {
        var indicators = new List<TrendIndicator>();

        for (var i = 0; i < 3; i++)
        {
            var monthStart = new DateTime(now.Year, now.Month, 1).AddMonths(i);
            var monthEnd = monthStart.AddMonths(1);
            var period = monthStart.ToString("MMMM yyyy");

            var expiringInMonth = allDocs.Count(d =>
                d.ExpiryDate >= monthStart && d.ExpiryDate < monthEnd);

            var previousMonthStart = monthStart.AddMonths(-1);
            var previousMonthEnd = monthStart;
            var previousCount = allDocs.Count(d =>
                d.ExpiryDate >= previousMonthStart && d.ExpiryDate < previousMonthEnd);

            var trend = expiringInMonth > previousCount ? "Increasing"
                      : expiringInMonth < previousCount ? "Decreasing"
                      : "Stable";

            indicators.Add(new TrendIndicator(period, expiringInMonth, trend));
        }

        return indicators;
    }
}
