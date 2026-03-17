export interface CustomerResponse {
  id: string;
  name: string;
  containerId: string;
  contactEmail: string;
  createdAt: string;
  truckCount: number;
}

export interface TruckResponse {
  id: string;
  customerId: string;
  registrationNumber: string;
  make: string;
  model: string;
  year: number;
  vinNumber: string;
  isActive: boolean;
  createdAt: string;
  documentCount: number;
}

export interface DocumentResponse {
  id: string;
  truckId: string;
  customerId: string;
  documentType: number;
  fileName: string;
  expiryDate: string;
  uploadedBy: string;
  approvalStatus: number;
  version: number;
  uploadedAt: string;
}

export interface ExpiringDocumentResponse {
  documentId: string;
  truckId: string;
  truckRegistration: string;
  customerName: string;
  documentType: number;
  expiryDate: string;
  daysUntilExpiry: number;
}

export interface DashboardResponse {
  totalCustomers: number;
  totalTrucks: number;
  totalDocuments: number;
  overallCompliancePercentage: number;
  truckComplianceItems: TruckComplianceDto[];
  expiringDocumentCount: number;
  missingDocumentCount: number;
}

export interface TruckComplianceDto {
  truckId: string;
  registrationNumber: string;
  customerName: string;
  totalRequired: number;
  uploadedCount: number;
  compliancePercentage: number;
  missingDocuments: string[];
}

export interface AiRiskAnalysisResponse {
  generatedAt: string;
  overallRiskLevel: string;
  riskScore: number;
  insights: InsightItem[];
  topRiskyTrucks: TruckRiskDto[];
  missingDocumentSummary: Record<string, number>;
  expiryTrendIndicators: TrendIndicator[];
}

export interface InsightItem {
  category: string;
  severity: string;
  message: string;
  recommendation: string;
}

export interface TruckRiskDto {
  truckId: string;
  registrationNumber: string;
  customerName: string;
  riskScore: number;
  missingCount: number;
  expiringCount: number;
}

export interface TrendIndicator {
  period: string;
  expiringCount: number;
  trend: string;
}

export const DOCUMENT_TYPE_LABELS: Record<number, string> = {
  0: "Vehicle Registration",
  1: "Insurance",
  2: "Permit / Fitness Certificate",
  3: "Pollution Certificate",
  4: "Maintenance Report",
  5: "Driver License",
};

export const APPROVAL_STATUS_LABELS: Record<number, string> = {
  0: "Pending",
  1: "Approved",
  2: "Rejected",
  3: "Expired",
};

export interface ExtractedMetadataResponse {
  documentType: number | null;
  expiryDate: string | null;
  issueDate: string | null;
  documentNumber: string | null;
  vehicleNumber: string | null;
  holderName: string | null;
  insurer: string | null;
  properties: Record<string, string>;
}

export const DOCUMENT_TYPE_MAP: Record<string, number> = {
  VehicleRegistration: 0,
  Insurance: 1,
  PermitFitnessCertificate: 2,
  PollutionCertificate: 3,
  MaintenanceReport: 4,
  DriverLicense: 5,
};

export const APPROVAL_STATUS_MAP: Record<string, number> = {
  Pending: 0,
  Approved: 1,
  Rejected: 2,
  Expired: 3,
};
