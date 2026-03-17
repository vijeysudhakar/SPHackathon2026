namespace FleetDocs.Api.Models;

public enum DocumentType
{
    VehicleRegistration = 0,
    Insurance = 1,
    PermitFitnessCertificate = 2,
    PollutionCertificate = 3,
    MaintenanceReport = 4,
    DriverLicense = 5
}

public enum ApprovalStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Expired = 3
}
