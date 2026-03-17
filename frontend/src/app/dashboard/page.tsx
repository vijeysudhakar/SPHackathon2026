"use client";

import React, { useEffect, useState } from "react";
import {
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip as RechartsTooltip,
  ResponsiveContainer,
  Cell,
} from "recharts";
import {
  Building2,
  Truck,
  FileText,
  ShieldCheck,
  AlertTriangle,
  FileWarning,
  Loader2,
} from "lucide-react";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Progress } from "@/components/ui/progress";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { fetchDashboard, fetchExpiringDocuments } from "@/lib/api";
import type { DashboardResponse, ExpiringDocumentResponse } from "@/types";
import { DOCUMENT_TYPE_LABELS } from "@/types";

function getComplianceColor(pct: number): string {
  if (pct >= 80) return "#22c55e";
  if (pct >= 50) return "#eab308";
  return "#ef4444";
}

function getComplianceBadge(pct: number) {
  if (pct >= 80) return <Badge variant="success">Good</Badge>;
  if (pct >= 50) return <Badge variant="warning">Medium</Badge>;
  return <Badge variant="destructive">Critical</Badge>;
}

function SummaryCard({
  title,
  value,
  icon: Icon,
  color,
  subtitle,
}: {
  title: string;
  value: string | number;
  icon: React.ElementType;
  color: string;
  subtitle?: string;
}) {
  return (
    <Card className="relative overflow-hidden">
      <CardContent className="p-6">
        <div className="flex items-center justify-between">
          <div>
            <p className="text-sm font-medium text-muted-foreground">{title}</p>
            <p className="text-3xl font-bold mt-1">{value}</p>
            {subtitle && (
              <p className="text-xs text-muted-foreground mt-1">{subtitle}</p>
            )}
          </div>
          <div
            className="flex h-12 w-12 items-center justify-center rounded-xl"
            style={{ backgroundColor: `${color}20` }}
          >
            <Icon className="h-6 w-6" style={{ color }} />
          </div>
        </div>
      </CardContent>
    </Card>
  );
}

function SkeletonCard() {
  return (
    <Card>
      <CardContent className="p-6">
        <div className="skeleton h-4 w-24 mb-3" />
        <div className="skeleton h-8 w-16 mb-2" />
        <div className="skeleton h-3 w-32" />
      </CardContent>
    </Card>
  );
}

export default function DashboardPage() {
  const [dashboard, setDashboard] = useState<DashboardResponse | null>(null);
  const [expiring, setExpiring] = useState<ExpiringDocumentResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    async function load() {
      try {
        setLoading(true);
        const [dashData, expData] = await Promise.all([
          fetchDashboard(),
          fetchExpiringDocuments(30),
        ]);
        setDashboard(dashData);
        setExpiring(expData);
      } catch (err) {
        setError(err instanceof Error ? err.message : "Failed to load dashboard");
      } finally {
        setLoading(false);
      }
    }
    load();
  }, []);

  if (loading) {
    return (
      <div className="space-y-6">
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6 gap-4">
          {Array.from({ length: 6 }).map((_, i) => (
            <SkeletonCard key={i} />
          ))}
        </div>
        <div className="flex items-center justify-center py-20">
          <Loader2 className="h-8 w-8 animate-spin text-primary" />
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="flex flex-col items-center justify-center py-20 text-center">
        <AlertTriangle className="h-12 w-12 text-destructive mb-4" />
        <h3 className="text-lg font-semibold mb-2">Failed to Load Dashboard</h3>
        <p className="text-sm text-muted-foreground max-w-md">{error}</p>
      </div>
    );
  }

  if (!dashboard) return null;

  const chartData = (dashboard.truckComplianceItems || []).map((item) => ({
    name:
      item.registrationNumber.length > 10
        ? item.registrationNumber.slice(0, 10) + "…"
        : item.registrationNumber,
    compliance: item.compliancePercentage,
    fullName: item.registrationNumber,
    customer: item.customerName,
  }));

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6 gap-4">
        <SummaryCard
          title="Customers"
          value={dashboard.totalCustomers}
          icon={Building2}
          color="#3b82f6"
          subtitle="Active tenants"
        />
        <SummaryCard
          title="Trucks"
          value={dashboard.totalTrucks}
          icon={Truck}
          color="#8b5cf6"
          subtitle="Registered vehicles"
        />
        <SummaryCard
          title="Documents"
          value={dashboard.totalDocuments}
          icon={FileText}
          color="#06b6d4"
          subtitle="Total uploaded"
        />
        <SummaryCard
          title="Compliance"
          value={`${Math.round(dashboard.overallCompliancePercentage)}%`}
          icon={ShieldCheck}
          color={getComplianceColor(dashboard.overallCompliancePercentage)}
          subtitle="Overall score"
        />
        <SummaryCard
          title="Expiring Soon"
          value={dashboard.expiringDocumentCount}
          icon={AlertTriangle}
          color="#eab308"
          subtitle="Within 30 days"
        />
        <SummaryCard
          title="Missing Docs"
          value={dashboard.missingDocumentCount}
          icon={FileWarning}
          color="#ef4444"
          subtitle="Action required"
        />
      </div>

      <div className="grid grid-cols-1 xl:grid-cols-2 gap-6">
        <Card>
          <CardHeader>
            <CardTitle className="text-base">Compliance by Truck</CardTitle>
          </CardHeader>
          <CardContent>
            {chartData.length > 0 ? (
              <ResponsiveContainer width="100%" height={350}>
                <BarChart data={chartData} margin={{ top: 5, right: 20, left: 0, bottom: 60 }}>
                  <CartesianGrid strokeDasharray="3 3" stroke="hsl(217 33% 22%)" />
                  <XAxis
                    dataKey="name"
                    tick={{ fill: "hsl(215 20% 65%)", fontSize: 11 }}
                    angle={-45}
                    textAnchor="end"
                    height={70}
                  />
                  <YAxis
                    tick={{ fill: "hsl(215 20% 65%)", fontSize: 11 }}
                    domain={[0, 100]}
                    tickFormatter={(v) => `${v}%`}
                  />
                  <RechartsTooltip
                    contentStyle={{
                      backgroundColor: "hsl(222 47% 14%)",
                      border: "1px solid hsl(217 33% 22%)",
                      borderRadius: "8px",
                      color: "hsl(210 40% 98%)",
                    }}
                    formatter={(value: number) => [`${value}%`, "Compliance"]}
                    labelFormatter={(label: string, payload) => {
                      if (payload?.[0]?.payload) {
                        return `${payload[0].payload.fullName} (${payload[0].payload.customer})`;
                      }
                      return label;
                    }}
                  />
                  <Bar dataKey="compliance" radius={[4, 4, 0, 0]}>
                    {chartData.map((entry, index) => (
                      <Cell
                        key={`cell-${index}`}
                        fill={getComplianceColor(entry.compliance)}
                      />
                    ))}
                  </Bar>
                </BarChart>
              </ResponsiveContainer>
            ) : (
              <div className="flex items-center justify-center h-[350px] text-muted-foreground">
                No compliance data available
              </div>
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <div className="flex items-center justify-between">
              <CardTitle className="text-base">Expiring Documents</CardTitle>
              <Badge variant="warning">{expiring.length} alerts</Badge>
            </div>
          </CardHeader>
          <CardContent>
            {expiring.length > 0 ? (
              <div className="max-h-[350px] overflow-auto scrollbar-thin">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>Truck</TableHead>
                      <TableHead>Document</TableHead>
                      <TableHead>Expires</TableHead>
                      <TableHead className="text-right">Days Left</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {expiring.slice(0, 20).map((doc) => (
                      <TableRow key={doc.documentId}>
                        <TableCell className="font-medium">
                          <div>
                            <p className="text-sm">{doc.truckRegistration}</p>
                            <p className="text-xs text-muted-foreground">
                              {doc.customerName}
                            </p>
                          </div>
                        </TableCell>
                        <TableCell className="text-sm">
                          {DOCUMENT_TYPE_LABELS[doc.documentType] || `Type ${doc.documentType}`}
                        </TableCell>
                        <TableCell className="text-sm">
                          {new Date(doc.expiryDate).toLocaleDateString()}
                        </TableCell>
                        <TableCell className="text-right">
                          <Badge
                            variant={
                              doc.daysUntilExpiry <= 7
                                ? "destructive"
                                : doc.daysUntilExpiry <= 14
                                ? "warning"
                                : "secondary"
                            }
                          >
                            {doc.daysUntilExpiry}d
                          </Badge>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </div>
            ) : (
              <div className="flex flex-col items-center justify-center h-[350px] text-muted-foreground">
                <ShieldCheck className="h-10 w-10 mb-3 text-green-400" />
                <p className="text-sm">No documents expiring soon</p>
              </div>
            )}
          </CardContent>
        </Card>
      </div>

      <Card>
        <CardHeader>
          <CardTitle className="text-base">Truck Compliance Overview</CardTitle>
        </CardHeader>
        <CardContent>
          {(dashboard.truckComplianceItems || []).length > 0 ? (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Registration</TableHead>
                  <TableHead>Customer</TableHead>
                  <TableHead>Documents</TableHead>
                  <TableHead>Compliance</TableHead>
                  <TableHead>Status</TableHead>
                  <TableHead>Missing</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {dashboard.truckComplianceItems.map((item) => (
                  <TableRow key={item.truckId}>
                    <TableCell className="font-medium">
                      {item.registrationNumber}
                    </TableCell>
                    <TableCell className="text-muted-foreground">
                      {item.customerName}
                    </TableCell>
                    <TableCell>
                      <span className="text-sm">
                        {item.uploadedCount} / {item.totalRequired}
                      </span>
                    </TableCell>
                    <TableCell>
                      <div className="flex items-center gap-3 min-w-[160px]">
                        <Progress
                          value={item.compliancePercentage}
                          className="flex-1"
                          indicatorClassName={
                            item.compliancePercentage >= 80
                              ? "bg-green-500"
                              : item.compliancePercentage >= 50
                              ? "bg-yellow-500"
                              : "bg-red-500"
                          }
                        />
                        <span className="text-sm font-medium w-12 text-right">
                          {Math.round(item.compliancePercentage)}%
                        </span>
                      </div>
                    </TableCell>
                    <TableCell>
                      {getComplianceBadge(item.compliancePercentage)}
                    </TableCell>
                    <TableCell>
                      {item.missingDocuments.length > 0 ? (
                        <div className="flex flex-wrap gap-1">
                          {item.missingDocuments.map((doc) => (
                            <Badge
                              key={doc}
                              variant="outline"
                              className="text-xs text-red-400 border-red-400/30"
                            >
                              {doc}
                            </Badge>
                          ))}
                        </div>
                      ) : (
                        <span className="text-xs text-green-400">Complete</span>
                      )}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          ) : (
            <div className="flex items-center justify-center py-12 text-muted-foreground">
              No truck data available yet
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
