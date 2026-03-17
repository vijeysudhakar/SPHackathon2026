"use client";

import React from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { LayoutDashboard, Truck, Brain, Shield } from "lucide-react";
import { cn } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { useTenant } from "@/contexts/tenant-context";

const navItems = [
  { href: "/dashboard", label: "Dashboard", icon: LayoutDashboard },
  { href: "/trucks", label: "Trucks", icon: Truck },
  { href: "/ai", label: "AI Insights", icon: Brain },
];

export function Sidebar() {
  const pathname = usePathname();
  const { customers } = useTenant();

  return (
    <aside className="fixed left-0 top-0 z-40 h-screen w-[260px] border-r border-border bg-card flex flex-col">
      <div className="flex items-center gap-3 px-6 py-5 border-b border-border">
        <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-primary">
          <Shield className="h-5 w-5 text-primary-foreground" />
        </div>
        <div>
          <h1 className="text-lg font-bold tracking-tight text-foreground">
            FleetDocs
          </h1>
          <p className="text-xs text-muted-foreground">Compliance Manager</p>
        </div>
      </div>

      <nav className="flex-1 px-3 py-4 space-y-1">
        {navItems.map((item) => {
          const isActive =
            pathname === item.href || pathname.startsWith(item.href + "/");
          return (
            <Link
              key={item.href}
              href={item.href}
              className={cn(
                "flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-all",
                isActive
                  ? "bg-primary/10 text-primary border border-primary/20"
                  : "text-muted-foreground hover:bg-accent hover:text-foreground"
              )}
            >
              <item.icon className={cn("h-5 w-5", isActive && "text-primary")} />
              <span>{item.label}</span>
              {item.label === "AI Insights" && (
                <Badge variant="default" className="ml-auto text-[10px] px-1.5 py-0">
                  AI
                </Badge>
              )}
            </Link>
          );
        })}
      </nav>

      <div className="border-t border-border px-4 py-4">
        <div className="rounded-lg bg-secondary/50 px-3 py-3">
          <p className="text-xs font-medium text-muted-foreground mb-1">
            Tenants
          </p>
          <p className="text-sm font-semibold text-foreground">
            {customers.length} Customer{customers.length !== 1 ? "s" : ""}
          </p>
        </div>
      </div>
    </aside>
  );
}
