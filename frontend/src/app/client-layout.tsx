"use client";

import React from "react";
import { TenantProvider } from "@/contexts/tenant-context";
import { Sidebar } from "@/components/layout/sidebar";
import { Header } from "@/components/layout/header";
import { TooltipProvider } from "@/components/ui/tooltip";

export function ClientLayout({ children }: { children: React.ReactNode }) {
  return (
    <TenantProvider>
      <TooltipProvider>
        <div className="flex min-h-screen">
          <Sidebar />
          <div className="flex-1 ml-[260px]">
            <Header />
            <main className="p-6">{children}</main>
          </div>
        </div>
      </TooltipProvider>
    </TenantProvider>
  );
}
