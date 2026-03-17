"use client";

import React, { useState } from "react";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Button } from "@/components/ui/button";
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
import { createCustomer } from "@/lib/api";
import { Building2, Plus, Loader2 } from "lucide-react";

export function CustomerSwitcher() {
  const { customers, selectedCustomer, setSelectedCustomer, loading, refreshCustomers } =
    useTenant();
  const [addOpen, setAddOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [addForm, setAddForm] = useState({ name: "", contactEmail: "" });

  async function handleCreateCustomer(e: React.FormEvent) {
    e.preventDefault();
    try {
      setSubmitting(true);
      const newCustomer = await createCustomer({
        name: addForm.name,
        contactEmail: addForm.contactEmail,
      });
      await refreshCustomers();
      setSelectedCustomer(newCustomer);
      setAddOpen(false);
      setAddForm({ name: "", contactEmail: "" });
    } catch (err) {
      console.error("Failed to create customer:", err);
    } finally {
      setSubmitting(false);
    }
  }

  if (loading) {
    return (
      <div className="flex items-center gap-2">
        <div className="skeleton h-10 w-[220px]" />
      </div>
    );
  }

  const addCustomerButton = (
    <Dialog open={addOpen} onOpenChange={setAddOpen}>
      <DialogTrigger asChild>
        <Button variant="outline" size="icon" title="Create customer (SharePoint Embedded container)">
          <Plus className="h-4 w-4" />
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Create customer</DialogTitle>
          <DialogDescription>
            Creates a new customer and a SharePoint Embedded container. Use this customer to upload documents to SharePoint Embedded.
          </DialogDescription>
        </DialogHeader>
        <form onSubmit={handleCreateCustomer} className="space-y-4">
          <div className="space-y-2">
            <Label htmlFor="customer-name">Name</Label>
            <Input
              id="customer-name"
              placeholder="e.g. Acme Logistics"
              value={addForm.name}
              onChange={(e) => setAddForm({ ...addForm, name: e.target.value })}
              required
            />
          </div>
          <div className="space-y-2">
            <Label htmlFor="customer-email">Contact email</Label>
            <Input
              id="customer-email"
              type="email"
              placeholder="ops@acme.com"
              value={addForm.contactEmail}
              onChange={(e) => setAddForm({ ...addForm, contactEmail: e.target.value })}
              required
            />
          </div>
          <DialogFooter>
            <Button type="button" variant="outline" onClick={() => setAddOpen(false)}>
              Cancel
            </Button>
            <Button type="submit" disabled={submitting}>
              {submitting && <Loader2 className="h-4 w-4 mr-2 animate-spin" />}
              Create customer
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );

  if (customers.length === 0) {
    return (
      <div className="flex items-center gap-2">
        <span className="text-sm text-muted-foreground">No customers</span>
        {addCustomerButton}
      </div>
    );
  }

  return (
    <div className="flex items-center gap-2">
      <Select
        value={selectedCustomer?.id || ""}
        onValueChange={(value) => {
          const customer = customers.find((c) => c.id === value);
          if (customer) setSelectedCustomer(customer);
        }}
      >
        <SelectTrigger className="w-[260px] bg-secondary/50 border-border">
          <div className="flex items-center gap-2">
            <Building2 className="h-4 w-4 text-muted-foreground" />
            <SelectValue placeholder="Select customer" />
          </div>
        </SelectTrigger>
        <SelectContent>
          {customers.map((customer) => (
            <SelectItem key={customer.id} value={customer.id}>
              <div className="flex items-center justify-between w-full gap-3">
                <span>{customer.name}</span>
                <span className="text-xs text-muted-foreground">
                  {customer.truckCount} truck{customer.truckCount !== 1 ? "s" : ""}
                </span>
              </div>
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
      {addCustomerButton}
    </div>
  );
}
