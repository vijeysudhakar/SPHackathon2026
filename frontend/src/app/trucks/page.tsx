"use client";

import React, { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import {
  Truck,
  Plus,
  FileText,
  Loader2,
  AlertTriangle,
  ChevronRight,
} from "lucide-react";
import { Card, CardContent } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@/components/ui/dialog";
import { useTenant } from "@/contexts/tenant-context";
import { fetchTrucks, createTruck, extractMetadata, uploadDocument } from "@/lib/api";
import type { TruckResponse, ExtractedMetadataResponse } from "@/types";
import { CheckCircle2, Upload } from "lucide-react";

export default function TrucksPage() {
  const { selectedCustomer } = useTenant();
  const router = useRouter();
  const [trucks, setTrucks] = useState<TruckResponse[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [form, setForm] = useState({
    registrationNumber: "",
    make: "",
    model: "",
    year: new Date().getFullYear(),
    vinNumber: "",
  });
  const [rcFile, setRcFile] = useState<File | null>(null);
  const [extracting, setExtracting] = useState(false);
  const [extractedMeta, setExtractedMeta] = useState<ExtractedMetadataResponse | null>(null);

  async function handleRcFileChange(file: File | null) {
    setRcFile(file);
    setExtractedMeta(null);
    if (!file) return;

    try {
      setExtracting(true);
      const meta = await extractMetadata(file);
      setExtractedMeta(meta);

      // Auto-fill form from extracted metadata
      setForm((prev) => ({
        ...prev,
        registrationNumber: meta.vehicleNumber || prev.registrationNumber,
        make: meta.properties?.["Make"] || prev.make,
        model: meta.properties?.["Model"] || prev.model,
        year: meta.properties?.["Year"] ? parseInt(meta.properties["Year"]) || prev.year : prev.year,
        vinNumber: meta.properties?.["ChassisNo"] || meta.properties?.["VIN"] || prev.vinNumber,
      }));
    } catch {
      // Extraction failed — user fills manually
    } finally {
      setExtracting(false);
    }
  }

  useEffect(() => {
    if (!selectedCustomer) {
      setTrucks([]);
      return;
    }
    async function load() {
      try {
        setLoading(true);
        setError(null);
        const data = await fetchTrucks(selectedCustomer!.id);
        setTrucks(data);
      } catch (err) {
        setError(err instanceof Error ? err.message : "Failed to load trucks");
      } finally {
        setLoading(false);
      }
    }
    load();
  }, [selectedCustomer]);

  async function handleCreateTruck(e: React.FormEvent) {
    e.preventDefault();
    if (!selectedCustomer) return;
    try {
      setSubmitting(true);
      const newTruck = await createTruck({
        customerId: selectedCustomer.id,
        ...form,
      });

      // If RC file was attached, upload it as a Vehicle Registration document
      if (rcFile) {
        try {
          const formData = new FormData();
          formData.append("file", rcFile);
          formData.append("truckId", newTruck.id);
          formData.append("customerId", selectedCustomer.id);
          formData.append("documentType", "0"); // VehicleRegistration
          formData.append("expiryDate", extractedMeta?.expiryDate || new Date(Date.now() + 365 * 24 * 60 * 60 * 1000).toISOString().split("T")[0]);
          formData.append("uploadedBy", selectedCustomer.contactEmail || "admin");
          await uploadDocument(formData);
        } catch {
          // Truck created but RC upload failed — user can upload later
        }
      }

      const updated = await fetchTrucks(selectedCustomer.id);
      setTrucks(updated);
      setDialogOpen(false);
      setForm({
        registrationNumber: "",
        make: "",
        model: "",
        year: new Date().getFullYear(),
        vinNumber: "",
      });
      setRcFile(null);
      setExtractedMeta(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to create truck");
    } finally {
      setSubmitting(false);
    }
  }

  if (!selectedCustomer) {
    return (
      <div className="flex flex-col items-center justify-center py-24 text-center">
        <div className="flex h-16 w-16 items-center justify-center rounded-2xl bg-primary/10 mb-4">
          <Truck className="h-8 w-8 text-primary" />
        </div>
        <h3 className="text-lg font-semibold mb-2">No Customer Selected</h3>
        <p className="text-sm text-muted-foreground max-w-sm">
          Please select a customer from the dropdown in the header to view and
          manage their trucks.
        </p>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <p className="text-sm text-muted-foreground">
            Managing trucks for{" "}
            <span className="text-foreground font-medium">
              {selectedCustomer.name}
            </span>
          </p>
          <p className="text-xs text-muted-foreground mt-0.5">
            Click a truck to view documents and upload files to SharePoint Embedded
          </p>
        </div>
        <Dialog open={dialogOpen} onOpenChange={setDialogOpen}>
          <DialogTrigger asChild>
            <Button>
              <Plus className="h-4 w-4 mr-2" />
              Add Truck
            </Button>
          </DialogTrigger>
          <DialogContent>
            <DialogHeader>
              <DialogTitle>Add New Truck</DialogTitle>
              <DialogDescription>
                Register a new truck for {selectedCustomer.name}
              </DialogDescription>
            </DialogHeader>
            <form onSubmit={handleCreateTruck} className="space-y-4">
              <div className="space-y-2">
                <Label htmlFor="rcFile" className="flex items-center gap-2">
                  <Upload className="h-4 w-4" />
                  Vehicle Registration Certificate (RC)
                </Label>
                <Input
                  id="rcFile"
                  type="file"
                  accept=".pdf,.jpg,.jpeg,.png"
                  onChange={(e) => handleRcFileChange(e.target.files?.[0] || null)}
                />
                {extracting && (
                  <div className="flex items-center gap-2 text-sm text-muted-foreground">
                    <Loader2 className="h-3 w-3 animate-spin" />
                    Extracting vehicle details from RC...
                  </div>
                )}
                {extractedMeta && !extracting && (
                  <div className="rounded-md border border-green-500/30 bg-green-500/5 p-3 space-y-1">
                    <p className="text-xs font-medium text-green-600 dark:text-green-400 flex items-center gap-1">
                      <CheckCircle2 className="h-3 w-3" /> Vehicle details extracted — fields auto-filled
                    </p>
                    {extractedMeta.vehicleNumber && (
                      <p className="text-xs text-muted-foreground">Reg: {extractedMeta.vehicleNumber}</p>
                    )}
                    {extractedMeta.documentNumber && (
                      <p className="text-xs text-muted-foreground">Doc #: {extractedMeta.documentNumber}</p>
                    )}
                    {extractedMeta.holderName && (
                      <p className="text-xs text-muted-foreground">Owner: {extractedMeta.holderName}</p>
                    )}
                  </div>
                )}
                <p className="text-xs text-muted-foreground">Upload the RC to auto-fill truck details and store it in SharePoint Embedded</p>
              </div>
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <Label htmlFor="registration">Registration Number</Label>
                  <Input
                    id="registration"
                    placeholder="e.g. MH12AB1234"
                    value={form.registrationNumber}
                    onChange={(e) =>
                      setForm({ ...form, registrationNumber: e.target.value })
                    }
                    required
                  />
                </div>
                <div className="space-y-2">
                  <Label htmlFor="vin">VIN Number</Label>
                  <Input
                    id="vin"
                    placeholder="Vehicle Identification Number"
                    value={form.vinNumber}
                    onChange={(e) =>
                      setForm({ ...form, vinNumber: e.target.value })
                    }
                    required
                  />
                </div>
              </div>
              <div className="grid grid-cols-3 gap-4">
                <div className="space-y-2">
                  <Label htmlFor="make">Make</Label>
                  <Input
                    id="make"
                    placeholder="e.g. Tata"
                    value={form.make}
                    onChange={(e) =>
                      setForm({ ...form, make: e.target.value })
                    }
                    required
                  />
                </div>
                <div className="space-y-2">
                  <Label htmlFor="model">Model</Label>
                  <Input
                    id="model"
                    placeholder="e.g. Prima"
                    value={form.model}
                    onChange={(e) =>
                      setForm({ ...form, model: e.target.value })
                    }
                    required
                  />
                </div>
                <div className="space-y-2">
                  <Label htmlFor="year">Year</Label>
                  <Input
                    id="year"
                    type="number"
                    min={2000}
                    max={2030}
                    value={form.year}
                    onChange={(e) =>
                      setForm({ ...form, year: parseInt(e.target.value) || 2024 })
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
                <Button type="submit" disabled={submitting}>
                  {submitting && (
                    <Loader2 className="h-4 w-4 mr-2 animate-spin" />
                  )}
                  Add Truck
                </Button>
              </DialogFooter>
            </form>
          </DialogContent>
        </Dialog>
      </div>

      {error && (
        <div className="flex items-center gap-2 rounded-lg border border-destructive/50 bg-destructive/10 p-3">
          <AlertTriangle className="h-4 w-4 text-destructive" />
          <p className="text-sm text-destructive">{error}</p>
        </div>
      )}

      {loading ? (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          {Array.from({ length: 6 }).map((_, i) => (
            <Card key={i}>
              <CardContent className="p-6">
                <div className="skeleton h-5 w-32 mb-3" />
                <div className="skeleton h-4 w-24 mb-2" />
                <div className="skeleton h-4 w-20 mb-4" />
                <div className="skeleton h-8 w-full" />
              </CardContent>
            </Card>
          ))}
        </div>
      ) : trucks.length > 0 ? (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          {trucks.map((truck) => (
            <Card
              key={truck.id}
              className="group cursor-pointer transition-all hover:border-primary/50 hover:shadow-lg hover:shadow-primary/5"
              onClick={() =>
                router.push(`/trucks/${truck.id}/documents`)
              }
            >
              <CardContent className="p-6">
                <div className="flex items-start justify-between mb-4">
                  <div className="flex items-center gap-3">
                    <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/10">
                      <Truck className="h-5 w-5 text-primary" />
                    </div>
                    <div>
                      <h3 className="font-semibold text-foreground">
                        {truck.registrationNumber}
                      </h3>
                      <p className="text-xs text-muted-foreground">
                        {truck.make} {truck.model} · {truck.year}
                      </p>
                    </div>
                  </div>
                  <ChevronRight className="h-4 w-4 text-muted-foreground group-hover:text-primary transition-colors" />
                </div>

                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-2 text-sm text-muted-foreground">
                    <FileText className="h-4 w-4" />
                    <span>
                      {truck.documentCount} document
                      {truck.documentCount !== 1 ? "s" : ""}
                    </span>
                  </div>
                  <Badge variant={truck.isActive ? "success" : "secondary"}>
                    {truck.isActive ? "Active" : "Inactive"}
                  </Badge>
                </div>

                <div className="mt-3 pt-3 border-t border-border">
                  <p className="text-xs text-muted-foreground">
                    VIN: {truck.vinNumber}
                  </p>
                </div>
              </CardContent>
            </Card>
          ))}
        </div>
      ) : (
        <div className="flex flex-col items-center justify-center py-24 text-center">
          <div className="flex h-16 w-16 items-center justify-center rounded-2xl bg-muted mb-4">
            <Truck className="h-8 w-8 text-muted-foreground" />
          </div>
          <h3 className="text-lg font-semibold mb-2">No Trucks Yet</h3>
          <p className="text-sm text-muted-foreground max-w-sm mb-4">
            Add your first truck to start managing compliance documents.
          </p>
          <Button onClick={() => setDialogOpen(true)}>
            <Plus className="h-4 w-4 mr-2" />
            Add First Truck
          </Button>
        </div>
      )}
    </div>
  );
}
