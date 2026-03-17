using FleetDocs.Api.Data;
using FleetDocs.Api.Endpoints;
using FleetDocs.Api.Middleware;
using FleetDocs.Api.Repositories;
using FleetDocs.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<FleetDocsDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ITruckRepository, TruckRepository>();
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();

builder.Services.AddSingleton<IGraphService, GraphService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ITruckService, TruckService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IComplianceService, ComplianceService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IAiInsightsService, AiInsightsService>();
builder.Services.AddScoped<IMetadataExtractionService, MetadataExtractionService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "FleetDocs API",
        Version = "v1",
        Description = "Multi-tenant fleet compliance document management platform"
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        var frontendUrl = builder.Configuration["Frontend:BaseUrl"] ?? "http://localhost:3000";
        // Allow both configured frontend URL and common local dev ports
        policy.WithOrigins(
                  frontendUrl,
                  "http://localhost:3000",
                  "http://localhost:3001",
                  "http://localhost:3002",
                  "http://localhost:3003",
                  "http://127.0.0.1:3000",
                  "http://127.0.0.1:3001",
                  "http://127.0.0.1:3002")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "FleetDocs API v1");
    c.DocumentTitle = "FleetDocs API - Swagger";
});

app.UseCors("Frontend");
app.UseTenantMiddleware();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FleetDocsDbContext>();
    await SeedData.InitializeAsync(db);

    // Fix any existing documents stuck in Pending status
    var pendingDocs = db.ComplianceDocuments
        .Where(d => d.ApprovalStatus == FleetDocs.Api.Models.ApprovalStatus.Pending);
    foreach (var doc in pendingDocs)
        doc.ApprovalStatus = FleetDocs.Api.Models.ApprovalStatus.Approved;
    await db.SaveChangesAsync();
}

app.MapGet("/", () => Results.Redirect("/swagger"))
   .ExcludeFromDescription();

app.MapGet("/api/health", () => Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow }))
   .WithName("HealthCheck")
   .WithTags("System");

app.MapGet("/api/debug/graph-test", async (IGraphService graphService) =>
{
    try
    {
        var containerId = await graphService.CreateContainerAsync("__test-container__");
        return Results.Ok(new { Success = true, ContainerId = containerId, Message = "Container created successfully!" });
    }
    catch (Exception ex)
    {
        return Results.Ok(new { Success = false, Error = ex.Message, InnerError = ex.InnerException?.Message });
    }
})
.WithName("GraphTest")
.WithTags("System")
.WithDescription("Test Graph API connectivity and container creation permissions");

app.MapCustomerEndpoints();
app.MapTruckEndpoints();
app.MapDocumentEndpoints();
app.MapComplianceEndpoints();
app.MapDashboardEndpoints();
app.MapAiEndpoints();

app.Run();
