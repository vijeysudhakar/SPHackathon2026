"use client";

import React, { createContext, useContext, useEffect, useState, useCallback } from "react";
import type { CustomerResponse } from "@/types";
import { fetchCustomers } from "@/lib/api";

interface TenantContextType {
  customers: CustomerResponse[];
  selectedCustomer: CustomerResponse | null;
  setSelectedCustomer: (customer: CustomerResponse | null) => void;
  loading: boolean;
  refreshCustomers: () => Promise<void>;
}

const TenantContext = createContext<TenantContextType>({
  customers: [],
  selectedCustomer: null,
  setSelectedCustomer: () => {},
  loading: true,
  refreshCustomers: async () => {},
});

export function TenantProvider({ children }: { children: React.ReactNode }) {
  const [customers, setCustomers] = useState<CustomerResponse[]>([]);
  const [selectedCustomer, setSelectedCustomer] =
    useState<CustomerResponse | null>(null);
  const [loading, setLoading] = useState(true);

  const refreshCustomers = useCallback(async () => {
    try {
      setLoading(true);
      const data = await fetchCustomers();
      setCustomers(data);
      if (data.length > 0 && !selectedCustomer) {
        setSelectedCustomer(data[0]);
      }
    } catch (err) {
      console.error("Failed to fetch customers:", err);
    } finally {
      setLoading(false);
    }
  }, [selectedCustomer]);

  useEffect(() => {
    refreshCustomers();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  return (
    <TenantContext.Provider
      value={{
        customers,
        selectedCustomer,
        setSelectedCustomer,
        loading,
        refreshCustomers,
      }}
    >
      {children}
    </TenantContext.Provider>
  );
}

export function useTenant() {
  const context = useContext(TenantContext);
  if (!context) {
    throw new Error("useTenant must be used within a TenantProvider");
  }
  return context;
}
