"use client";

import React from "react";
import { usePathname } from "next/navigation";
import { CustomerSwitcher } from "./customer-switcher";

const pageTitles: Record<string, string> = {
  "/dashboard": "Compliance Dashboard",
  "/trucks": "Truck Management",
  "/ai": "AI Risk Insights",
};

function getPageTitle(pathname: string): string {
  if (pageTitles[pathname]) return pageTitles[pathname];
  if (pathname.includes("/documents")) return "Document Management";
  if (pathname.startsWith("/trucks/")) return "Truck Details";
  return "FleetDocs";
}

export function Header() {
  const pathname = usePathname();
  const title = getPageTitle(pathname);

  return (
    <header className="sticky top-0 z-30 flex h-16 items-center justify-between border-b border-border bg-card/80 backdrop-blur-sm px-6">
      <div>
        <h2 className="text-lg font-semibold text-foreground">{title}</h2>
      </div>
      <div className="flex items-center gap-4">
        <CustomerSwitcher />
      </div>
    </header>
  );
}
