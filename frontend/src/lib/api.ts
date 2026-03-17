import type {
  CustomerResponse,
  TruckResponse,
  DocumentResponse,
  ExpiringDocumentResponse,
  DashboardResponse,
  AiRiskAnalysisResponse,
  ExtractedMetadataResponse,
} from "@/types";

const API_URL = process.env.NEXT_PUBLIC_API_URL || "http://localhost:5062";

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  let res: Response;
  try {
    res = await fetch(`${API_URL}${path}`, {
      ...options,
      headers: {
        ...(!options?.body || options.body instanceof FormData
          ? {}
          : { "Content-Type": "application/json" }),
        ...options?.headers,
      },
    });
  } catch (err) {
    const msg =
      err instanceof TypeError && (err as Error).message === "Failed to fetch"
        ? `Cannot reach API at ${API_URL}. Check that the backend is running and CORS allows this origin.`
        : err instanceof Error
          ? err.message
          : "Network error";
    throw new Error(msg);
  }

  if (!res.ok) {
    const raw = await res.text().catch(() => "Unknown error");
    let message = raw;
    try {
      const json = JSON.parse(raw) as { detail?: string; message?: string; title?: string };
      message = json.detail ?? json.message ?? json.title ?? raw;
    } catch {
      if (raw.length > 200) message = raw.slice(0, 200) + "…";
    }
    throw new Error(message || `API Error ${res.status}`);
  }

  return res.json();
}

export async function fetchCustomers(): Promise<CustomerResponse[]> {
  return request<CustomerResponse[]>("/api/customers");
}

export async function createCustomer(data: {
  name: string;
  contactEmail: string;
}): Promise<CustomerResponse> {
  return request<CustomerResponse>("/api/customers", {
    method: "POST",
    body: JSON.stringify(data),
  });
}

export async function fetchTrucks(
  customerId: string
): Promise<TruckResponse[]> {
  return request<TruckResponse[]>(`/api/trucks/${customerId}`);
}

export async function createTruck(data: {
  customerId: string;
  registrationNumber: string;
  make: string;
  model: string;
  year: number;
  vinNumber: string;
}): Promise<TruckResponse> {
  return request<TruckResponse>("/api/trucks", {
    method: "POST",
    body: JSON.stringify(data),
  });
}

export async function uploadDocument(
  formData: FormData
): Promise<DocumentResponse> {
  return request<DocumentResponse>("/api/documents/upload", {
    method: "POST",
    body: formData,
  });
}

export async function fetchDocuments(
  truckId: string
): Promise<DocumentResponse[]> {
  return request<DocumentResponse[]>(`/api/documents/${truckId}`);
}

export async function fetchExpiringDocuments(
  days: number = 30
): Promise<ExpiringDocumentResponse[]> {
  return request<ExpiringDocumentResponse[]>(
    `/api/compliance/expiring?days=${days}`
  );
}

export async function fetchDashboard(): Promise<DashboardResponse> {
  return request<DashboardResponse>("/api/dashboard/progress");
}

export async function fetchAiRiskAnalysis(): Promise<AiRiskAnalysisResponse> {
  return request<AiRiskAnalysisResponse>("/api/ai/risk-analysis");
}

export function getDocumentDownloadUrl(documentId: string): string {
  return `${API_URL}/api/documents/download/${documentId}`;
}

export function getDocumentPreviewUrl(documentId: string): string {
  return `${API_URL}/api/documents/preview/${documentId}`;
}

export async function deleteDocument(documentId: string): Promise<void> {
  await fetch(`${API_URL}/api/documents/${documentId}`, { method: "DELETE" });
}

export async function updateDocument(
  documentId: string,
  formData: FormData
): Promise<DocumentResponse> {
  return request<DocumentResponse>(`/api/documents/${documentId}`, {
    method: "PUT",
    body: formData,
  });
}

export async function extractMetadata(
  file: File
): Promise<ExtractedMetadataResponse> {
  const formData = new FormData();
  formData.append("file", file);
  return request<ExtractedMetadataResponse>("/api/documents/extract-metadata", {
    method: "POST",
    body: formData,
  });
}
