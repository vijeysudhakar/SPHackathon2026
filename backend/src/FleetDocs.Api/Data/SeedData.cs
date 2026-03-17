using FleetDocs.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetDocs.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(FleetDocsDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (await context.Customers.AnyAsync())
            return;

        var now = DateTime.UtcNow;

        // --- Customer 1: Roadway Express Logistics ---
        var customer1Id = Guid.Parse("c1a1b2c3-d4e5-6f78-9a0b-c1d2e3f4a5b6");
        var customer1 = new Customer
        {
            Id = customer1Id,
            Name = "Roadway Express Logistics",
            ContainerId = "b8f3e2a1-4c5d-6e7f-8901-abcdef123456",
            ContactEmail = "operations@roadwayexpress.in",
            CreatedAt = now.AddMonths(-6)
        };

        // Truck 1 – fully compliant except missing DriverLicense
        var truck1Id = Guid.Parse("a1000001-aaaa-bbbb-cccc-ddddeeee0001");
        var truck1 = new Truck
        {
            Id = truck1Id,
            CustomerId = customer1Id,
            RegistrationNumber = "MH-12-AB-1234",
            Make = "Tata",
            Model = "Prima 4928.S",
            Year = 2022,
            VinNumber = "MAT449284NRG0101",
            IsActive = true,
            CreatedAt = now.AddMonths(-6)
        };

        // Truck 2 – some documents expiring within 30 days
        var truck2Id = Guid.Parse("a1000002-aaaa-bbbb-cccc-ddddeeee0002");
        var truck2 = new Truck
        {
            Id = truck2Id,
            CustomerId = customer1Id,
            RegistrationNumber = "MH-14-CD-5678",
            Make = "Ashok Leyland",
            Model = "AVTR 4120",
            Year = 2021,
            VinNumber = "MAL412021KPL7823",
            IsActive = true,
            CreatedAt = now.AddMonths(-5)
        };

        // Truck 3 – some documents already expired
        var truck3Id = Guid.Parse("a1000003-aaaa-bbbb-cccc-ddddeeee0003");
        var truck3 = new Truck
        {
            Id = truck3Id,
            CustomerId = customer1Id,
            RegistrationNumber = "MH-04-EF-9012",
            Make = "BharatBenz",
            Model = "1617R",
            Year = 2020,
            VinNumber = "KA1617R20BBZ5590",
            IsActive = true,
            CreatedAt = now.AddMonths(-8)
        };

        // --- Customer 2: BlueFreight Carriers ---
        var customer2Id = Guid.Parse("c2a2b3c4-d5e6-7f89-0a1b-c2d3e4f5a6b7");
        var customer2 = new Customer
        {
            Id = customer2Id,
            Name = "BlueFreight Carriers",
            ContainerId = "d4e5f6a7-8b9c-0d1e-2f34-567890abcdef",
            ContactEmail = "fleet@bluefreight.in",
            CreatedAt = now.AddMonths(-3)
        };

        // Truck 4 – mostly compliant, one doc expiring soon
        var truck4Id = Guid.Parse("a2000001-bbbb-cccc-dddd-eeeeffff0001");
        var truck4 = new Truck
        {
            Id = truck4Id,
            CustomerId = customer2Id,
            RegistrationNumber = "KA-01-GH-3456",
            Make = "Eicher",
            Model = "Pro 6049",
            Year = 2023,
            VinNumber = "VLE604923MUM4421",
            IsActive = true,
            CreatedAt = now.AddMonths(-3)
        };

        // Truck 5 – significant compliance gaps
        var truck5Id = Guid.Parse("a2000002-bbbb-cccc-dddd-eeeeffff0002");
        var truck5 = new Truck
        {
            Id = truck5Id,
            CustomerId = customer2Id,
            RegistrationNumber = "TN-07-JK-7890",
            Make = "Mahindra",
            Model = "Blazo X 46",
            Year = 2022,
            VinNumber = "MAH46X22TNJ89012",
            IsActive = true,
            CreatedAt = now.AddMonths(-2)
        };

        // --- Documents for Truck 1 (MH-12-AB-1234): 4 of 5 mandatory ---
        var docsT1 = new List<ComplianceDocument>
        {
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck1Id, CustomerId = customer1Id,
                DocumentType = DocumentType.VehicleRegistration,
                FileName = "MH12AB1234_RC.pdf",
                SharePointItemId = "sp-item-001",
                ExpiryDate = now.AddYears(2),
                UploadedBy = "admin@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-6)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck1Id, CustomerId = customer1Id,
                DocumentType = DocumentType.Insurance,
                FileName = "MH12AB1234_Insurance_2025.pdf",
                SharePointItemId = "sp-item-002",
                ExpiryDate = now.AddMonths(8),
                UploadedBy = "admin@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 2, UploadedAt = now.AddMonths(-4)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck1Id, CustomerId = customer1Id,
                DocumentType = DocumentType.PermitFitnessCertificate,
                FileName = "MH12AB1234_Fitness.pdf",
                SharePointItemId = "sp-item-003",
                ExpiryDate = now.AddMonths(10),
                UploadedBy = "admin@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-5)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck1Id, CustomerId = customer1Id,
                DocumentType = DocumentType.PollutionCertificate,
                FileName = "MH12AB1234_PUC.pdf",
                SharePointItemId = "sp-item-004",
                ExpiryDate = now.AddMonths(3),
                UploadedBy = "admin@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-3)
            }
            // Missing: DriverLicense
        };

        // --- Documents for Truck 2 (MH-14-CD-5678): 5 of 5, but 2 expiring soon ---
        var docsT2 = new List<ComplianceDocument>
        {
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck2Id, CustomerId = customer1Id,
                DocumentType = DocumentType.VehicleRegistration,
                FileName = "MH14CD5678_RC.pdf",
                SharePointItemId = "sp-item-010",
                ExpiryDate = now.AddDays(15),
                UploadedBy = "fleet@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-5)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck2Id, CustomerId = customer1Id,
                DocumentType = DocumentType.Insurance,
                FileName = "MH14CD5678_Insurance.pdf",
                SharePointItemId = "sp-item-011",
                ExpiryDate = now.AddDays(22),
                UploadedBy = "fleet@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-4)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck2Id, CustomerId = customer1Id,
                DocumentType = DocumentType.PermitFitnessCertificate,
                FileName = "MH14CD5678_Fitness.pdf",
                SharePointItemId = "sp-item-012",
                ExpiryDate = now.AddMonths(6),
                UploadedBy = "fleet@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-3)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck2Id, CustomerId = customer1Id,
                DocumentType = DocumentType.PollutionCertificate,
                FileName = "MH14CD5678_PUC.pdf",
                SharePointItemId = "sp-item-013",
                ExpiryDate = now.AddMonths(4),
                UploadedBy = "fleet@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-2)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck2Id, CustomerId = customer1Id,
                DocumentType = DocumentType.DriverLicense,
                FileName = "MH14CD5678_DL_Driver.pdf",
                SharePointItemId = "sp-item-014",
                ExpiryDate = now.AddYears(1),
                UploadedBy = "fleet@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-5)
            }
        };

        // --- Documents for Truck 3 (MH-04-EF-9012): 3 of 5, 1 expired ---
        var docsT3 = new List<ComplianceDocument>
        {
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck3Id, CustomerId = customer1Id,
                DocumentType = DocumentType.VehicleRegistration,
                FileName = "MH04EF9012_RC.pdf",
                SharePointItemId = "sp-item-020",
                ExpiryDate = now.AddMonths(14),
                UploadedBy = "ops@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-8)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck3Id, CustomerId = customer1Id,
                DocumentType = DocumentType.Insurance,
                FileName = "MH04EF9012_Insurance.pdf",
                SharePointItemId = "sp-item-021",
                ExpiryDate = now.AddDays(-10),
                UploadedBy = "ops@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Expired,
                Version = 1, UploadedAt = now.AddMonths(-12)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck3Id, CustomerId = customer1Id,
                DocumentType = DocumentType.PollutionCertificate,
                FileName = "MH04EF9012_PUC.pdf",
                SharePointItemId = "sp-item-022",
                ExpiryDate = now.AddDays(-45),
                UploadedBy = "ops@roadwayexpress.in",
                ApprovalStatus = ApprovalStatus.Expired,
                Version = 1, UploadedAt = now.AddMonths(-9)
            }
            // Missing: PermitFitnessCertificate, DriverLicense
        };

        // --- Documents for Truck 4 (KA-01-GH-3456): 4 of 5, 1 expiring soon ---
        var docsT4 = new List<ComplianceDocument>
        {
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck4Id, CustomerId = customer2Id,
                DocumentType = DocumentType.VehicleRegistration,
                FileName = "KA01GH3456_RC.pdf",
                SharePointItemId = "sp-item-030",
                ExpiryDate = now.AddYears(3),
                UploadedBy = "admin@bluefreight.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-3)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck4Id, CustomerId = customer2Id,
                DocumentType = DocumentType.Insurance,
                FileName = "KA01GH3456_Insurance.pdf",
                SharePointItemId = "sp-item-031",
                ExpiryDate = now.AddDays(28),
                UploadedBy = "admin@bluefreight.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-2)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck4Id, CustomerId = customer2Id,
                DocumentType = DocumentType.PermitFitnessCertificate,
                FileName = "KA01GH3456_Fitness.pdf",
                SharePointItemId = "sp-item-032",
                ExpiryDate = now.AddMonths(9),
                UploadedBy = "admin@bluefreight.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-3)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck4Id, CustomerId = customer2Id,
                DocumentType = DocumentType.DriverLicense,
                FileName = "KA01GH3456_DL_Driver.pdf",
                SharePointItemId = "sp-item-033",
                ExpiryDate = now.AddYears(2),
                UploadedBy = "admin@bluefreight.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-3)
            }
            // Missing: PollutionCertificate
        };

        // --- Documents for Truck 5 (TN-07-JK-7890): 2 of 5, significant gaps ---
        var docsT5 = new List<ComplianceDocument>
        {
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck5Id, CustomerId = customer2Id,
                DocumentType = DocumentType.VehicleRegistration,
                FileName = "TN07JK7890_RC.pdf",
                SharePointItemId = "sp-item-040",
                ExpiryDate = now.AddMonths(18),
                UploadedBy = "fleet@bluefreight.in",
                ApprovalStatus = ApprovalStatus.Approved,
                Version = 1, UploadedAt = now.AddMonths(-2)
            },
            new()
            {
                Id = Guid.NewGuid(), TruckId = truck5Id, CustomerId = customer2Id,
                DocumentType = DocumentType.Insurance,
                FileName = "TN07JK7890_Insurance.pdf",
                SharePointItemId = "sp-item-041",
                ExpiryDate = now.AddDays(5),
                UploadedBy = "fleet@bluefreight.in",
                ApprovalStatus = ApprovalStatus.Pending,
                Version = 1, UploadedAt = now.AddDays(-3)
            }
            // Missing: PermitFitnessCertificate, PollutionCertificate, DriverLicense
        };

        context.Customers.AddRange(customer1, customer2);
        context.Trucks.AddRange(truck1, truck2, truck3, truck4, truck5);
        context.ComplianceDocuments.AddRange(
            docsT1.Concat(docsT2).Concat(docsT3).Concat(docsT4).Concat(docsT5)
        );

        await context.SaveChangesAsync();
    }
}
