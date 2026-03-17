using FleetDocs.Api.DTOs;
using FleetDocs.Api.Models;
using FleetDocs.Api.Repositories;
using FleetDocs.Api.Services;

namespace FleetDocs.Api.Endpoints;

public static class DocumentEndpoints
{
    private static string GetContentType(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            _ => "application/octet-stream",
        };
    }
    public static void MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/documents").WithTags("Documents");

        group.MapPost("/upload", async (HttpRequest httpRequest, IDocumentService service) =>
        {
            var form = await httpRequest.ReadFormAsync();
            var file = form.Files.GetFile("file");
            if (file is null)
                return Results.BadRequest(new { error = "File is required" });

            if (!Guid.TryParse(form["truckId"], out var truckId))
                return Results.BadRequest(new { error = "Valid truckId is required" });

            if (!Guid.TryParse(form["customerId"], out var customerId))
                return Results.BadRequest(new { error = "Valid customerId is required" });

            if (!Enum.TryParse<DocumentType>(form["documentType"], out var documentType))
                return Results.BadRequest(new { error = "Valid documentType is required" });

            if (!DateTime.TryParse(form["expiryDate"], out var expiryDate))
                return Results.BadRequest(new { error = "Valid expiryDate is required" });

            var uploadedBy = form["uploadedBy"].ToString();
            if (string.IsNullOrWhiteSpace(uploadedBy))
                return Results.BadRequest(new { error = "uploadedBy is required" });

            var request = new DocumentUploadRequest(truckId, customerId, documentType, expiryDate, uploadedBy);
            var result = await service.UploadAsync(request, file);
            return Results.Created($"/api/documents/{result.Id}", result);
        })
        .WithName("UploadDocument")
        .WithDescription("Upload a compliance document for a truck via multipart form data")
        .Accepts<IFormFile>("multipart/form-data")
        .Produces<DocumentResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .DisableAntiforgery()
        .WithOpenApi();

        group.MapPost("/extract-metadata", async (HttpRequest httpRequest, IMetadataExtractionService extractor) =>
        {
            var form = await httpRequest.ReadFormAsync();
            var file = form.Files.GetFile("file");
            if (file is null)
                return Results.BadRequest(new { error = "File is required" });

            using var stream = file.OpenReadStream();
            var metadata = await extractor.ExtractAsync(stream, file.FileName);

            var response = new ExtractedMetadataResponse(
                DocumentType: metadata.DocumentType.HasValue ? (int)metadata.DocumentType.Value : null,
                ExpiryDate: metadata.ExpiryDate?.ToString("yyyy-MM-dd"),
                IssueDate: metadata.IssueDate,
                DocumentNumber: metadata.DocumentNumber,
                VehicleNumber: metadata.VehicleNumber,
                HolderName: metadata.HolderName,
                Insurer: metadata.Insurer,
                Properties: metadata.Properties
            );
            return Results.Ok(response);
        })
        .WithName("ExtractDocumentMetadata")
        .WithDescription("Extract metadata from a document file (PDF) to auto-fill upload form")
        .Accepts<IFormFile>("multipart/form-data")
        .Produces<ExtractedMetadataResponse>()
        .DisableAntiforgery()
        .WithOpenApi();

        group.MapGet("/download/{documentId:guid}", async (
            Guid documentId,
            IDocumentRepository docRepo,
            ICustomerRepository customerRepo,
            IGraphService graphService) =>
        {
            var doc = await docRepo.GetByIdAsync(documentId);
            if (doc is null)
                return Results.NotFound(new { error = "Document not found" });

            var customer = await customerRepo.GetByIdAsync(doc.CustomerId);
            if (customer is null)
                return Results.NotFound(new { error = "Customer not found" });

            var containerId = customer.ContainerId;
            if (string.IsNullOrEmpty(containerId) || !containerId.StartsWith("b!", StringComparison.OrdinalIgnoreCase))
            {
                // Serve a generated mock PDF for demo documents
                var mockStream = MockDocumentService.GenerateMockPdf(doc);
                return Results.File(mockStream, "application/pdf", doc.FileName);
            }

            var stream = await graphService.DownloadDocumentAsync(containerId, doc.SharePointItemId);

            var contentType = GetContentType(doc.FileName);
            return Results.File(stream, contentType, doc.FileName);
        })
        .WithName("DownloadDocument")
        .WithDescription("Download a compliance document from SharePoint Embedded")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithOpenApi();

        // Inline preview — returns the file with Content-Disposition: inline so browsers display it
        group.MapGet("/preview/{documentId:guid}", async (
            Guid documentId,
            IDocumentRepository docRepo,
            ICustomerRepository customerRepo,
            IGraphService graphService) =>
        {
            var doc = await docRepo.GetByIdAsync(documentId);
            if (doc is null)
                return Results.NotFound(new { error = "Document not found" });

            var customer = await customerRepo.GetByIdAsync(doc.CustomerId);
            if (customer is null)
                return Results.NotFound(new { error = "Customer not found" });

            // Check if this is a real SharePoint Embedded container
            var containerId = customer.ContainerId;
            if (string.IsNullOrEmpty(containerId) || !containerId.StartsWith("b!", StringComparison.OrdinalIgnoreCase))
            {
                // Serve a generated mock PDF for demo documents
                var mockStream = MockDocumentService.GenerateMockPdf(doc);
                return Results.Stream(mockStream, "application/pdf", enableRangeProcessing: true);
            }

            var stream = await graphService.DownloadDocumentAsync(containerId, doc.SharePointItemId);
            var contentType = GetContentType(doc.FileName);

            return Results.Stream(stream, contentType, enableRangeProcessing: true);
        })
        .WithName("PreviewDocument")
        .WithDescription("Preview a compliance document inline in the browser")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithOpenApi();

        // Delete a document
        group.MapDelete("/{documentId:guid}", async (
            Guid documentId,
            IDocumentRepository docRepo,
            ICustomerRepository customerRepo,
            IGraphService graphService) =>
        {
            var doc = await docRepo.GetByIdAsync(documentId);
            if (doc is null)
                return Results.NotFound(new { error = "Document not found" });

            var customer = await customerRepo.GetByIdAsync(doc.CustomerId);
            if (customer is not null)
            {
                try { await graphService.DeleteDocumentAsync(customer.ContainerId, doc.SharePointItemId); }
                catch { /* best-effort delete from SharePoint */ }
            }

            await docRepo.DeleteAsync(documentId);
            return Results.NoContent();
        })
        .WithName("DeleteDocument")
        .WithDescription("Delete a compliance document from the database and SharePoint Embedded")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithOpenApi();

        // Update a document (re-upload file and/or update metadata)
        group.MapPut("/{documentId:guid}", async (
            Guid documentId,
            HttpRequest httpRequest,
            IDocumentRepository docRepo,
            ICustomerRepository customerRepo,
            IGraphService graphService) =>
        {
            var doc = await docRepo.GetByIdAsync(documentId);
            if (doc is null)
                return Results.NotFound(new { error = "Document not found" });

            var form = await httpRequest.ReadFormAsync();

            // Update metadata fields if provided
            if (Enum.TryParse<DocumentType>(form["documentType"], out var documentType))
                doc.DocumentType = documentType;
            if (DateTime.TryParse(form["expiryDate"], out var expiryDate))
                doc.ExpiryDate = expiryDate;
            var uploadedBy = form["uploadedBy"].ToString();
            if (!string.IsNullOrWhiteSpace(uploadedBy))
                doc.UploadedBy = uploadedBy;

            // If a new file is provided, re-upload to SharePoint
            var file = form.Files.GetFile("file");
            if (file is not null)
            {
                var customer = await customerRepo.GetByIdAsync(doc.CustomerId);
                if (customer is null)
                    return Results.NotFound(new { error = "Customer not found" });

                // Delete old file from SharePoint (best-effort)
                try { await graphService.DeleteDocumentAsync(customer.ContainerId, doc.SharePointItemId); }
                catch { /* ignore */ }

                // Upload new file
                await using var stream = file.OpenReadStream();
                var newItemId = await graphService.UploadDocumentAsync(customer.ContainerId, file.FileName, stream);
                doc.SharePointItemId = newItemId;
                doc.FileName = file.FileName;
                doc.Version += 1;
            }

            doc.ApprovalStatus = ApprovalStatus.Approved;
            await docRepo.UpdateAsync(doc);

            return Results.Ok(new DocumentResponse(
                doc.Id, doc.TruckId, doc.CustomerId, doc.DocumentType,
                doc.FileName, doc.ExpiryDate, doc.UploadedBy,
                doc.ApprovalStatus, doc.Version, doc.UploadedAt));
        })
        .WithName("UpdateDocument")
        .WithDescription("Update a compliance document's metadata and optionally replace the file")
        .Accepts<IFormFile>("multipart/form-data")
        .Produces<DocumentResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .DisableAntiforgery()
        .WithOpenApi();

        group.MapGet("/{truckId:guid}", async (Guid truckId, IDocumentService service) =>
        {
            var results = await service.GetByTruckIdAsync(truckId);
            return Results.Ok(results);
        })
        .WithName("GetDocumentsByTruck")
        .WithDescription("Retrieve all compliance documents for a specific truck")
        .Produces<IEnumerable<DocumentResponse>>()
        .WithOpenApi();
    }
}
