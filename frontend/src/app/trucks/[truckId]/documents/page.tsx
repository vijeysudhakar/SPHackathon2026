"use client";

import React, { useEffect, useState, useCallback } from "react";
import { useParams, useRouter } from "next/navigation";
import {
  ArrowLeft,
  Upload,
  FileText,
  CheckCircle2,
  XCircle,
  Clock,
  AlertTriangle,
  Loader2,
  Calendar,
  User,
  FileUp,
  ShieldAlert,
  Download,
  ExternalLink,
  Trash2,
  Pencil,
  Eye,
} from "lucide-react";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@/components/ui/dialog";
import { fetchDocuments, uploadDocument, fetchTrucks, extractMetadata, getDocumentDownloadUrl, getDocumentPreviewUrl, deleteDocument, updateDocument } from "@/lib/api";
import { useTenant } from "@/contexts/tenant-context";
import type { DocumentResponse, TruckResponse, ExtractedMetadataResponse } from "@/types";
import { DOCUMENT_TYPE_LABELS, APPROVAL_STATUS_LABELS } from "@/types";

const ALL_DOC_TYPES = [0, 1, 2, 3, 4, 5];

function getApprovalBadge(status: number) {
  switch (status) {
    case 0:
      return (
        <Badge variant="warning" className="gap-1">
          <Clock className="h-3 w-3" /> Pending
        </Badge>
      );
    case 1:
      return (
        <Badge variant="success" className="gap-1">
          <CheckCircle2 className="h-3 w-3" /> Approved
        </Badge>
      );
    case 2:
      return (
        <Badge variant="destructive" className="gap-1">
          <XCircle className="h-3 w-3" /> Rejected
        </Badge>
      );
    case 3:
      return (
        <Badge variant="destructive" className="gap-1">
          <AlertTriangle className="h-3 w-3" /> Expired
        </Badge>
      );
    default:
      return <Badge variant="secondary">Unknown</Badge>;
  }
}

function getExpiryStatus(expiryDate: string) {
  const now = new Date();
  const expiry = new Date(expiryDate);
  const daysLeft = Math.ceil(
    (expiry.getTime() - now.getTime()) / (1000 * 60 * 60 * 24)
  );

  if (daysLeft < 0) {
    return { color: "text-red-400", bg: "bg-red-500/10", label: "Expired", daysLeft };
  }
  if (daysLeft <= 30) {
    return {
      color: "text-yellow-400",
      bg: "bg-yellow-500/10",
      label: `${daysLeft}d left`,
      daysLeft,
    };
  }
  return { color: "text-green-400", bg: "bg-green-500/10", label: "Valid", daysLeft };
}

export default function DocumentsPage() {
  const params = useParams();
  const router = useRouter();
  const truckId = params.truckId as string;
  const { selectedCustomer } = useTenant();

  const [truck, setTruck] = useState<TruckResponse | null>(null);
  const [documents, setDocuments] = useState<DocumentResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [extracting, setExtracting] = useState(false);
  const [uploadErrorDemoContainer, setUploadErrorDemoContainer] = useState(false);
  const [extractedMeta, setExtractedMeta] = useState<ExtractedMetadataResponse | null>(null);
  const [uploadForm, setUploadForm] = useState({
    documentType: "",
    expiryDate: "",
    uploadedBy: "",
    file: null as File | null,
  });
  const [previewDoc, setPreviewDoc] = useState<DocumentResponse | null>(null);
  const [previewError, setPreviewError] = useState<string | null>(null);
  const [editDoc, setEditDoc] = useState<DocumentResponse | null>(null);
  const [editForm, setEditForm] = useState({ documentType: "", expiryDate: "", uploadedBy: "", file: null as File | null });
  const [editSubmitting, setEditSubmitting] = useState(false);
  const [deleteConfirm, setDeleteConfirm] = useState<DocumentResponse | null>(null);
  const [deleting, setDeleting] = useState(false);

  const loadData = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const docs = await fetchDocuments(truckId);
      setDocuments(docs);

      if (selectedCustomer) {
        const trucks = await fetchTrucks(selectedCustomer.id);
        const found = trucks.find((t) => t.id === truckId);
        if (found) setTruck(found);
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load documents");
    } finally {
      setLoading(false);
    }
  }, [truckId, selectedCustomer]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  async function handleFileChange(file: File | null) {
    setUploadForm((prev) => ({ ...prev, file }));
    setExtractedMeta(null);
    if (!file) return;

    try {
      setExtracting(true);
      const meta = await extractMetadata(file);
      setExtractedMeta(meta);

      // Auto-fill form fields from extracted metadata
      setUploadForm((prev) => ({
        ...prev,
        file,
        documentType:
          meta.documentType !== null && meta.documentType !== undefined
            ? String(meta.documentType)
            : prev.documentType,
        expiryDate: meta.expiryDate || prev.expiryDate,
        uploadedBy: meta.holderName || prev.uploadedBy,
      }));
    } catch {
      // Extraction failed — user can fill manually
    } finally {
      setExtracting(false);
    }
  }

  async function handleUpload(e: React.FormEvent) {
    e.preventDefault();
    if (!uploadForm.file || !selectedCustomer) return;

    try {
      setSubmitting(true);
      const formData = new FormData();
      formData.append("file", uploadForm.file);
      formData.append("truckId", truckId);
      formData.append("customerId", selectedCustomer.id);
      formData.append("documentType", uploadForm.documentType);
      formData.append("expiryDate", uploadForm.expiryDate);
      formData.append("uploadedBy", uploadForm.uploadedBy);

      await uploadDocument(formData);
      await loadData();
      setDialogOpen(false);
      setUploadForm({
        documentType: "",
        expiryDate: "",
        uploadedBy: "",
        file: null,
      });
      setExtractedMeta(null);
      setUploadErrorDemoContainer(false);
    } catch (err) {
      const msg = err instanceof Error ? err.message : "Failed to upload document";
      setError(msg);
      setUploadErrorDemoContainer(
        msg.includes("demo data") || msg.includes("Create a new customer")
      );
    } finally {
      setSubmitting(false);
    }
  }

  async function handleDelete() {
    if (!deleteConfirm) return;
    try {
      setDeleting(true);
      await deleteDocument(deleteConfirm.id);
      await loadData();
      setDeleteConfirm(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to delete document");
    } finally {
      setDeleting(false);
    }
  }

  function openEdit(doc: DocumentResponse) {
    setEditDoc(doc);
    setEditForm({
      documentType: String(doc.documentType),
      expiryDate: doc.expiryDate.split("T")[0],
      uploadedBy: doc.uploadedBy,
      file: null,
    });
  }

  async function handleEdit(e: React.FormEvent) {
    e.preventDefault();
    if (!editDoc) return;
    try {
      setEditSubmitting(true);
      const formData = new FormData();
      formData.append("documentType", editForm.documentType);
      formData.append("expiryDate", editForm.expiryDate);
      formData.append("uploadedBy", editForm.uploadedBy);
      if (editForm.file) formData.append("file", editForm.file);
      await updateDocument(editDoc.id, formData);
      await loadData();
      setEditDoc(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to update document");
    } finally {
      setEditSubmitting(false);
    }
  }

  const uploadedTypes = new Set(documents.map((d) => d.documentType));

  if (loading) {
    return (
      <div className="space-y-6">
        <div className="skeleton h-8 w-48 mb-4" />
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          {Array.from({ length: 6 }).map((_, i) => (
            <Card key={i}>
              <CardContent className="p-6">
                <div className="skeleton h-5 w-32 mb-3" />
                <div className="skeleton h-4 w-24 mb-2" />
                <div className="skeleton h-4 w-20" />
              </CardContent>
            </Card>
          ))}
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="rounded-lg border border-primary/20 bg-primary/5 px-4 py-2 text-sm text-muted-foreground">
        Upload compliance documents for this truck. Files are stored in the customer&apos;s <strong className="text-foreground">SharePoint Embedded</strong> container.
      </div>
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-4">
          <Button variant="ghost" size="icon" onClick={() => router.push("/trucks")}>
            <ArrowLeft className="h-5 w-5" />
          </Button>
          <div>
            {truck && (
              <>
                <h2 className="text-xl font-semibold">
                  {truck.registrationNumber}
                </h2>
                <p className="text-sm text-muted-foreground">
                  {truck.make} {truck.model} · {truck.year} · VIN:{" "}
                  {truck.vinNumber}
                </p>
              </>
            )}
          </div>
        </div>
        <Dialog
          open={dialogOpen}
          onOpenChange={(open) => {
            setDialogOpen(open);
            if (!open) {
              setUploadErrorDemoContainer(false);
              setExtractedMeta(null);
            }
          }}
        >
          <DialogTrigger asChild>
            <Button size="lg" className="shadow-md">
              <Upload className="h-4 w-4 mr-2" />
              Upload to SharePoint Embedded
            </Button>
          </DialogTrigger>
          <DialogContent className="sm:max-w-md">
            <DialogHeader>
              <DialogTitle>Upload Document to SharePoint Embedded</DialogTitle>
              <DialogDescription>
                Upload a compliance document for {truck?.registrationNumber || "this truck"}. Files are stored in your customer&apos;s SharePoint Embedded container.
              </DialogDescription>
            </DialogHeader>
            <form onSubmit={handleUpload} className="space-y-4">
              <div className="space-y-2">
                <Label>Document Type</Label>
                <Select
                  value={uploadForm.documentType}
                  onValueChange={(v) =>
                    setUploadForm({ ...uploadForm, documentType: v })
                  }
                >
                  <SelectTrigger>
                    <SelectValue placeholder="Select document type" />
                  </SelectTrigger>
                  <SelectContent>
                    {ALL_DOC_TYPES.map((type) => (
                      <SelectItem key={type} value={String(type)}>
                        {DOCUMENT_TYPE_LABELS[type]}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
              <div className="space-y-2">
                <Label htmlFor="file">File</Label>
                <Input
                  id="file"
                  type="file"
                  accept=".pdf,.jpg,.jpeg,.png,.doc,.docx"
                  onChange={(e) => handleFileChange(e.target.files?.[0] || null)}
                  required
                />
                {extracting && (
                  <div className="flex items-center gap-2 text-sm text-muted-foreground">
                    <Loader2 className="h-3 w-3 animate-spin" />
                    Extracting metadata from file...
                  </div>
                )}
                {extractedMeta && !extracting && (
                  <div className="rounded-md border border-green-500/30 bg-green-500/5 p-3 space-y-1">
                    <p className="text-xs font-medium text-green-600 dark:text-green-400 flex items-center gap-1">
                      <CheckCircle2 className="h-3 w-3" /> Metadata extracted — fields auto-filled
                    </p>
                    {extractedMeta.documentNumber && (
                      <p className="text-xs text-muted-foreground">Doc #: {extractedMeta.documentNumber}</p>
                    )}
                    {extractedMeta.vehicleNumber && (
                      <p className="text-xs text-muted-foreground">Vehicle: {extractedMeta.vehicleNumber}</p>
                    )}
                    {extractedMeta.insurer && (
                      <p className="text-xs text-muted-foreground">Insurer: {extractedMeta.insurer}</p>
                    )}
                    {extractedMeta.issueDate && (
                      <p className="text-xs text-muted-foreground">Issued: {extractedMeta.issueDate}</p>
                    )}
                  </div>
                )}
              </div>
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <Label htmlFor="expiry">Expiry Date</Label>
                  <Input
                    id="expiry"
                    type="date"
                    value={uploadForm.expiryDate}
                    onChange={(e) =>
                      setUploadForm({
                        ...uploadForm,
                        expiryDate: e.target.value,
                      })
                    }
                    required
                  />
                </div>
                <div className="space-y-2">
                  <Label htmlFor="uploadedBy">Uploaded By</Label>
                  <Input
                    id="uploadedBy"
                    placeholder="Your name"
                    value={uploadForm.uploadedBy}
                    onChange={(e) =>
                      setUploadForm({
                        ...uploadForm,
                        uploadedBy: e.target.value,
                      })
                    }
                    required
                  />
                </div>
              </div>
              <DialogFooter>
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => setDialogOpen(false)}
                >
                  Cancel
                </Button>
                <Button type="submit" disabled={submitting || extracting}>
                  {submitting && (
                    <Loader2 className="h-4 w-4 mr-2 animate-spin" />
                  )}
                  Upload
                </Button>
              </DialogFooter>
            </form>
          </DialogContent>
        </Dialog>
      </div>

      {error && (
        <div
          className={`rounded-lg border p-4 ${
            uploadErrorDemoContainer
              ? "border-amber-500/50 bg-amber-500/10"
              : "border-destructive/50 bg-destructive/10"
          }`}
        >
          <div className="flex items-start gap-3">
            <AlertTriangle
              className={`h-5 w-5 shrink-0 ${
                uploadErrorDemoContainer ? "text-amber-500" : "text-destructive"
              }`}
            />
            <div className="min-w-0">
              {uploadErrorDemoContainer ? (
                <>
                  <p className="text-sm font-medium text-amber-600 dark:text-amber-400">
                    Upload only works for customers created in this app
                  </p>
                  <p className="text-sm text-muted-foreground mt-1">
                    The selected customer uses demo data and has no SharePoint Embedded container. Create a new customer from the header (or Swagger), add trucks, then upload documents to store files in SharePoint Embedded.
                  </p>
                </>
              ) : (
                <p className="text-sm text-destructive">{error}</p>
              )}
            </div>
          </div>
        </div>
      )}

      <Card>
        <CardHeader>
          <CardTitle className="text-base">Document Checklist</CardTitle>
        </CardHeader>
        <CardContent>
          <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-6 gap-3">
            {ALL_DOC_TYPES.map((type) => {
              const hasDoc = uploadedTypes.has(type);
              return (
                <div
                  key={type}
                  className={`flex flex-col items-center gap-2 rounded-lg border p-4 text-center transition-colors ${
                    hasDoc
                      ? "border-green-500/30 bg-green-500/5"
                      : "border-red-500/30 bg-red-500/5"
                  }`}
                >
                  {hasDoc ? (
                    <CheckCircle2 className="h-6 w-6 text-green-400" />
                  ) : (
                    <ShieldAlert className="h-6 w-6 text-red-400" />
                  )}
                  <span className="text-xs font-medium leading-tight">
                    {DOCUMENT_TYPE_LABELS[type]}
                  </span>
                  <Badge
                    variant={hasDoc ? "success" : "destructive"}
                    className="text-[10px]"
                  >
                    {hasDoc ? "Uploaded" : "Missing"}
                  </Badge>
                </div>
              );
            })}
          </div>
        </CardContent>
      </Card>

      <div>
        <h3 className="text-base font-semibold mb-4">
          Uploaded Documents ({documents.length})
        </h3>
        {documents.length > 0 ? (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
            {documents.map((doc) => {
              const expiry = getExpiryStatus(doc.expiryDate);
              return (
                <Card key={doc.id} className="overflow-hidden">
                  <CardContent className="p-0">
                    <div className={`px-4 py-3 ${expiry.bg} border-b border-border`}>
                      <div className="flex items-center justify-between">
                        <div className="flex items-center gap-2">
                          <FileText className={`h-4 w-4 ${expiry.color}`} />
                          <span className="text-sm font-medium">
                            {DOCUMENT_TYPE_LABELS[doc.documentType] ||
                              `Type ${doc.documentType}`}
                          </span>
                        </div>
                        {getApprovalBadge(doc.approvalStatus)}
                      </div>
                    </div>
                    <div className="p-4 space-y-3">
                      <div className="flex items-center gap-2 text-sm">
                        <FileUp className="h-3.5 w-3.5 text-muted-foreground" />
                        <span className="text-muted-foreground truncate">
                          {doc.fileName}
                        </span>
                      </div>
                      <div className="flex items-center gap-2 text-sm">
                        <Calendar className="h-3.5 w-3.5 text-muted-foreground" />
                        <span className="text-muted-foreground">
                          Expires:{" "}
                          {new Date(doc.expiryDate).toLocaleDateString()}
                        </span>
                        <Badge
                          variant={
                            expiry.daysLeft < 0
                              ? "destructive"
                              : expiry.daysLeft <= 30
                              ? "warning"
                              : "success"
                          }
                          className="ml-auto text-[10px]"
                        >
                          {expiry.label}
                        </Badge>
                      </div>
                      <div className="flex items-center justify-between text-sm">
                        <div className="flex items-center gap-2">
                          <User className="h-3.5 w-3.5 text-muted-foreground" />
                          <span className="text-muted-foreground">
                            {doc.uploadedBy}
                          </span>
                        </div>
                        <span className="text-xs text-muted-foreground">
                          v{doc.version}
                        </span>
                      </div>
                      <div className="flex gap-2 pt-1">
                        <Button
                          variant="outline"
                          size="sm"
                          className="flex-1"
                          onClick={() => setPreviewDoc(doc)}
                        >
                          <Eye className="h-3.5 w-3.5 mr-1" />
                          View
                        </Button>
                        <Button
                          variant="outline"
                          size="sm"
                          onClick={() => openEdit(doc)}
                        >
                          <Pencil className="h-3.5 w-3.5" />
                        </Button>
                        <Button
                          variant="ghost"
                          size="sm"
                          asChild
                        >
                          <a href={getDocumentDownloadUrl(doc.id)} download={doc.fileName}>
                            <Download className="h-3.5 w-3.5" />
                          </a>
                        </Button>
                        <Button
                          variant="ghost"
                          size="sm"
                          className="text-destructive hover:text-destructive"
                          onClick={() => setDeleteConfirm(doc)}
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </Button>
                      </div>
                    </div>
                  </CardContent>
                </Card>
              );
            })}
          </div>
        ) : (
          <Card>
            <CardContent className="flex flex-col items-center justify-center py-16">
              <FileText className="h-12 w-12 text-muted-foreground mb-4" />
              <h3 className="text-lg font-semibold mb-2">No Documents Yet</h3>
              <p className="text-sm text-muted-foreground mb-4">
                Upload compliance documents for this truck.
              </p>
              <Button onClick={() => setDialogOpen(true)}>
                <Upload className="h-4 w-4 mr-2" />
                Upload First Document
              </Button>
            </CardContent>
          </Card>
        )}
      </div>

      {/* Preview Document Dialog */}
      <Dialog open={!!previewDoc} onOpenChange={(open) => { if (!open) { setPreviewDoc(null); setPreviewError(null); } }}>
        <DialogContent className="sm:max-w-4xl h-[80vh] flex flex-col">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2">
              <FileText className="h-4 w-4" />
              {previewDoc?.fileName}
            </DialogTitle>
            <DialogDescription>
              {previewDoc && (DOCUMENT_TYPE_LABELS[previewDoc.documentType] || `Type ${previewDoc.documentType}`)}
              {previewDoc && ` · Expires: ${new Date(previewDoc.expiryDate).toLocaleDateString()}`}
            </DialogDescription>
          </DialogHeader>
          <div className="flex-1 min-h-0">
            {previewDoc && (
              <iframe
                src={getDocumentPreviewUrl(previewDoc.id)}
                className="w-full h-full rounded-md border"
                title={previewDoc.fileName}
              />
            )}
          </div>
          <DialogFooter>
            <Button variant="outline" asChild>
              <a href={previewDoc ? getDocumentDownloadUrl(previewDoc.id) : "#"} download={previewDoc?.fileName}>
                <Download className="h-4 w-4 mr-2" />
                Download
              </a>
            </Button>
            <Button variant="outline" onClick={() => { setPreviewDoc(null); setPreviewError(null); }}>Close</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Edit Document Dialog */}
      <Dialog open={!!editDoc} onOpenChange={(open) => !open && setEditDoc(null)}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Edit Document</DialogTitle>
            <DialogDescription>Update document metadata or replace the file.</DialogDescription>
          </DialogHeader>
          <form onSubmit={handleEdit} className="space-y-4">
            <div className="space-y-2">
              <Label>Document Type</Label>
              <Select value={editForm.documentType} onValueChange={(v) => setEditForm({ ...editForm, documentType: v })}>
                <SelectTrigger><SelectValue /></SelectTrigger>
                <SelectContent>
                  {ALL_DOC_TYPES.map((type) => (
                    <SelectItem key={type} value={String(type)}>{DOCUMENT_TYPE_LABELS[type]}</SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
            <div className="grid grid-cols-2 gap-4">
              <div className="space-y-2">
                <Label>Expiry Date</Label>
                <Input type="date" value={editForm.expiryDate} onChange={(e) => setEditForm({ ...editForm, expiryDate: e.target.value })} required />
              </div>
              <div className="space-y-2">
                <Label>Uploaded By</Label>
                <Input value={editForm.uploadedBy} onChange={(e) => setEditForm({ ...editForm, uploadedBy: e.target.value })} required />
              </div>
            </div>
            <div className="space-y-2">
              <Label>Replace File (optional)</Label>
              <Input type="file" accept=".pdf,.jpg,.jpeg,.png,.doc,.docx" onChange={(e) => setEditForm({ ...editForm, file: e.target.files?.[0] || null })} />
            </div>
            <DialogFooter>
              <Button type="button" variant="outline" onClick={() => setEditDoc(null)}>Cancel</Button>
              <Button type="submit" disabled={editSubmitting}>
                {editSubmitting && <Loader2 className="h-4 w-4 mr-2 animate-spin" />}
                Save Changes
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      {/* Delete Confirmation Dialog */}
      <Dialog open={!!deleteConfirm} onOpenChange={(open) => !open && setDeleteConfirm(null)}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Delete Document</DialogTitle>
            <DialogDescription className="break-all">
              Are you sure you want to delete <strong className="break-all">{deleteConfirm?.fileName}</strong>? This will also remove it from SharePoint Embedded. This action cannot be undone.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => setDeleteConfirm(null)}>Cancel</Button>
            <Button variant="destructive" onClick={handleDelete} disabled={deleting}>
              {deleting && <Loader2 className="h-4 w-4 mr-2 animate-spin" />}
              Delete
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
