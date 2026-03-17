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
  Brain,
  AlertTriangle,
  ShieldCheck,
  ShieldAlert,
  TrendingUp,
  TrendingDown,
  Minus,
  Loader2,
  Sparkles,
  Lightbulb,
  Truck,
  FileWarning,
  Zap,
} from "lucide-react";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { fetchAiRiskAnalysis } from "@/lib/api";
import type { AiRiskAnalysisResponse } from "@/types";

function RiskGauge({ score, level }: { score: number; level: string }) {
  const circumference = 2 * Math.PI * 70;
  const progress = (score / 100) * circumference;
  const dashOffset = circumference - progress;

  const getColor = () => {
    if (score >= 75) return { stroke: "#ef4444", glow: "rgba(239,68,68,0.3)" };
    if (score >= 50) return { stroke: "#eab308", glow: "rgba(234,179,8,0.3)" };
    if (score >= 25) return { stroke: "#3b82f6", glow: "rgba(59,130,246,0.3)" };
    return { stroke: "#22c55e", glow: "rgba(34,197,94,0.3)" };
  };

  const colors = getColor();

  return (
    <div className="relative flex flex-col items-center">
      <svg width="200" height="200" viewBox="0 0 200 200" className="drop-shadow-2xl">
        <defs>
          <filter id="glow">
            <feGaussianBlur stdDeviation="4" result="coloredBlur" />
            <feMerge>
              <feMergeNode in="coloredBlur" />
              <feMergeNode in="SourceGraphic" />
            </feMerge>
          </filter>
        </defs>
        <circle
          cx="100"
          cy="100"
          r="70"
          fill="none"
          stroke="hsl(217 33% 17%)"
          strokeWidth="12"
        />
        <circle
          cx="100"
          cy="100"
          r="70"
          fill="none"
          stroke={colors.stroke}
          strokeWidth="12"
          strokeLinecap="round"
          strokeDasharray={circumference}
          strokeDashoffset={dashOffset}
          transform="rotate(-90 100 100)"
          filter="url(#glow)"
          className="transition-all duration-1000 ease-out"
        />
        <text
          x="100"
          y="92"
          textAnchor="middle"
          fill={colors.stroke}
          fontSize="36"
          fontWeight="bold"
        >
          {score}
        </text>
        <text
          x="100"
          y="115"
          textAnchor="middle"
          fill="hsl(215 20% 65%)"
          fontSize="12"
        >
          Risk Score
        </text>
      </svg>
      <Badge
        variant={
          level === "Critical" || level === "High"
            ? "destructive"
            : level === "Medium"
            ? "warning"
            : "success"
        }
        className="mt-2 text-sm px-3 py-1"
      >
        {level} Risk
      </Badge>
    </div>
  );
}

function SeverityIcon({ severity }: { severity: string }) {
  const lower = severity.toLowerCase();
  if (lower === "critical" || lower === "high") {
    return <ShieldAlert className="h-5 w-5 text-red-400" />;
  }
  if (lower === "medium" || lower === "warning") {
    return <AlertTriangle className="h-5 w-5 text-yellow-400" />;
  }
  return <ShieldCheck className="h-5 w-5 text-green-400" />;
}

function getSeverityBorder(severity: string) {
  const lower = severity.toLowerCase();
  if (lower === "critical" || lower === "high") return "border-l-red-500";
  if (lower === "medium" || lower === "warning") return "border-l-yellow-500";
  return "border-l-green-500";
}

function TrendArrow({ trend }: { trend: string }) {
  const lower = trend.toLowerCase();
  if (lower === "increasing" || lower === "up") {
    return (
      <div className="flex items-center gap-1 text-red-400">
        <TrendingUp className="h-4 w-4" />
        <span className="text-xs font-medium">Increasing</span>
      </div>
    );
  }
  if (lower === "decreasing" || lower === "down") {
    return (
      <div className="flex items-center gap-1 text-green-400">
        <TrendingDown className="h-4 w-4" />
        <span className="text-xs font-medium">Decreasing</span>
      </div>
    );
  }
  return (
    <div className="flex items-center gap-1 text-muted-foreground">
      <Minus className="h-4 w-4" />
      <span className="text-xs font-medium">Stable</span>
    </div>
  );
}

export default function AiInsightsPage() {
  const [data, setData] = useState<AiRiskAnalysisResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    async function load() {
      try {
        setLoading(true);
        const result = await fetchAiRiskAnalysis();
        setData(result);
      } catch (err) {
        setError(
          err instanceof Error ? err.message : "Failed to load AI analysis"
        );
      } finally {
        setLoading(false);
      }
    }
    load();
  }, []);

  if (loading) {
    return (
      <div className="flex flex-col items-center justify-center py-24">
        <div className="relative">
          <Brain className="h-16 w-16 text-primary animate-pulse" />
          <Sparkles className="h-6 w-6 text-yellow-400 absolute -top-1 -right-1 animate-bounce" />
        </div>
        <h3 className="text-lg font-semibold mt-4 mb-2">
          Analyzing Fleet Data...
        </h3>
        <p className="text-sm text-muted-foreground mb-4">
          AI is processing compliance patterns and risk factors
        </p>
        <Loader2 className="h-6 w-6 animate-spin text-primary" />
      </div>
    );
  }

  if (error) {
    return (
      <div className="flex flex-col items-center justify-center py-24 text-center">
        <AlertTriangle className="h-12 w-12 text-destructive mb-4" />
        <h3 className="text-lg font-semibold mb-2">Analysis Failed</h3>
        <p className="text-sm text-muted-foreground max-w-md">{error}</p>
      </div>
    );
  }

  if (!data) return null;

  const missingDocData = Object.entries(data.missingDocumentSummary || {}).map(
    ([name, count]) => ({ name, count })
  );

  const barColors = ["#3b82f6", "#8b5cf6", "#06b6d4", "#ec4899", "#f97316", "#22c55e"];

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3 mb-2">
        <div className="flex items-center gap-2 rounded-full bg-primary/10 px-3 py-1.5">
          <Sparkles className="h-4 w-4 text-primary" />
          <span className="text-xs font-medium text-primary">
            Powered by AI
          </span>
        </div>
        <span className="text-xs text-muted-foreground">
          Generated at{" "}
          {data.generatedAt
            ? new Date(data.generatedAt).toLocaleString()
            : "N/A"}
        </span>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <Card className="lg:col-span-1 flex flex-col items-center justify-center p-8">
          <RiskGauge score={data.riskScore} level={data.overallRiskLevel} />
          <p className="text-xs text-muted-foreground mt-4 text-center max-w-xs">
            Overall fleet risk assessment based on document compliance, expiry
            patterns, and missing documentation analysis.
          </p>
        </Card>

        <Card className="lg:col-span-2">
          <CardHeader>
            <div className="flex items-center gap-2">
              <Zap className="h-5 w-5 text-yellow-400" />
              <CardTitle className="text-base">Expiry Trend Indicators</CardTitle>
            </div>
          </CardHeader>
          <CardContent>
            {(data.expiryTrendIndicators || []).length > 0 ? (
              <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-4">
                {data.expiryTrendIndicators.map((indicator, idx) => (
                  <div
                    key={idx}
                    className="rounded-lg border bg-secondary/30 p-4 flex flex-col gap-2"
                  >
                    <div className="flex items-center justify-between">
                      <span className="text-sm font-medium">
                        {indicator.period}
                      </span>
                      <TrendArrow trend={indicator.trend} />
                    </div>
                    <div className="flex items-baseline gap-1">
                      <span className="text-2xl font-bold">
                        {indicator.expiringCount}
                      </span>
                      <span className="text-xs text-muted-foreground">
                        expiring docs
                      </span>
                    </div>
                  </div>
                ))}
              </div>
            ) : (
              <div className="flex items-center justify-center py-12 text-muted-foreground">
                No trend data available
              </div>
            )}
          </CardContent>
        </Card>
      </div>

      <div className="grid grid-cols-1 xl:grid-cols-2 gap-6">
        <Card>
          <CardHeader>
            <div className="flex items-center gap-2">
              <Lightbulb className="h-5 w-5 text-yellow-400" />
              <CardTitle className="text-base">AI Insights</CardTitle>
            </div>
          </CardHeader>
          <CardContent className="space-y-3">
            {(data.insights || []).length > 0 ? (
              data.insights.map((insight, idx) => (
                <div
                  key={idx}
                  className={`rounded-lg border-l-4 ${getSeverityBorder(
                    insight.severity
                  )} bg-secondary/30 p-4`}
                >
                  <div className="flex items-start gap-3">
                    <SeverityIcon severity={insight.severity} />
                    <div className="flex-1 min-w-0">
                      <div className="flex items-center gap-2 mb-1">
                        <Badge variant="outline" className="text-[10px]">
                          {insight.category}
                        </Badge>
                        <Badge
                          variant={
                            insight.severity.toLowerCase() === "critical" ||
                            insight.severity.toLowerCase() === "high"
                              ? "destructive"
                              : insight.severity.toLowerCase() === "medium"
                              ? "warning"
                              : "secondary"
                          }
                          className="text-[10px]"
                        >
                          {insight.severity}
                        </Badge>
                      </div>
                      <p className="text-sm text-foreground mb-2">
                        {insight.message}
                      </p>
                      <p className="text-xs text-muted-foreground">
                        <span className="font-medium text-primary">
                          Recommendation:
                        </span>{" "}
                        {insight.recommendation}
                      </p>
                    </div>
                  </div>
                </div>
              ))
            ) : (
              <div className="flex items-center justify-center py-12 text-muted-foreground">
                No insights available
              </div>
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <div className="flex items-center gap-2">
              <FileWarning className="h-5 w-5 text-orange-400" />
              <CardTitle className="text-base">
                Missing Document Summary
              </CardTitle>
            </div>
          </CardHeader>
          <CardContent>
            {missingDocData.length > 0 ? (
              <ResponsiveContainer width="100%" height={350}>
                <BarChart
                  data={missingDocData}
                  layout="vertical"
                  margin={{ top: 5, right: 30, left: 20, bottom: 5 }}
                >
                  <CartesianGrid
                    strokeDasharray="3 3"
                    stroke="hsl(217 33% 22%)"
                    horizontal={false}
                  />
                  <XAxis
                    type="number"
                    tick={{ fill: "hsl(215 20% 65%)", fontSize: 11 }}
                  />
                  <YAxis
                    dataKey="name"
                    type="category"
                    tick={{ fill: "hsl(215 20% 65%)", fontSize: 11 }}
                    width={140}
                  />
                  <RechartsTooltip
                    contentStyle={{
                      backgroundColor: "hsl(222 47% 14%)",
                      border: "1px solid hsl(217 33% 22%)",
                      borderRadius: "8px",
                      color: "hsl(210 40% 98%)",
                    }}
                    formatter={(value: number) => [`${value}`, "Missing"]}
                  />
                  <Bar dataKey="count" radius={[0, 4, 4, 0]}>
                    {missingDocData.map((_, index) => (
                      <Cell
                        key={`cell-${index}`}
                        fill={barColors[index % barColors.length]}
                      />
                    ))}
                  </Bar>
                </BarChart>
              </ResponsiveContainer>
            ) : (
              <div className="flex flex-col items-center justify-center h-[350px] text-muted-foreground">
                <ShieldCheck className="h-10 w-10 mb-3 text-green-400" />
                <p className="text-sm">No missing documents detected</p>
              </div>
            )}
          </CardContent>
        </Card>
      </div>

      <Card>
        <CardHeader>
          <div className="flex items-center gap-2">
            <Truck className="h-5 w-5 text-red-400" />
            <CardTitle className="text-base">Top Risky Trucks</CardTitle>
          </div>
        </CardHeader>
        <CardContent>
          {(data.topRiskyTrucks || []).length > 0 ? (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Registration</TableHead>
                  <TableHead>Customer</TableHead>
                  <TableHead>Risk Score</TableHead>
                  <TableHead className="text-center">Missing</TableHead>
                  <TableHead className="text-center">Expiring</TableHead>
                  <TableHead>Risk Level</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {data.topRiskyTrucks.map((truck) => {
                  const riskLevel =
                    truck.riskScore >= 75
                      ? "Critical"
                      : truck.riskScore >= 50
                      ? "High"
                      : truck.riskScore >= 25
                      ? "Medium"
                      : "Low";
                  return (
                    <TableRow key={truck.truckId}>
                      <TableCell className="font-medium">
                        {truck.registrationNumber}
                      </TableCell>
                      <TableCell className="text-muted-foreground">
                        {truck.customerName}
                      </TableCell>
                      <TableCell>
                        <div className="flex items-center gap-2">
                          <div className="h-2 w-16 rounded-full bg-secondary overflow-hidden">
                            <div
                              className="h-full rounded-full transition-all"
                              style={{
                                width: `${truck.riskScore}%`,
                                backgroundColor:
                                  truck.riskScore >= 75
                                    ? "#ef4444"
                                    : truck.riskScore >= 50
                                    ? "#eab308"
                                    : truck.riskScore >= 25
                                    ? "#3b82f6"
                                    : "#22c55e",
                              }}
                            />
                          </div>
                          <span className="text-sm font-medium w-8">
                            {truck.riskScore}
                          </span>
                        </div>
                      </TableCell>
                      <TableCell className="text-center">
                        <Badge variant={truck.missingCount > 0 ? "destructive" : "secondary"}>
                          {truck.missingCount}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-center">
                        <Badge variant={truck.expiringCount > 0 ? "warning" : "secondary"}>
                          {truck.expiringCount}
                        </Badge>
                      </TableCell>
                      <TableCell>
                        <Badge
                          variant={
                            riskLevel === "Critical" || riskLevel === "High"
                              ? "destructive"
                              : riskLevel === "Medium"
                              ? "warning"
                              : "success"
                          }
                        >
                          {riskLevel}
                        </Badge>
                      </TableCell>
                    </TableRow>
                  );
                })}
              </TableBody>
            </Table>
          ) : (
            <div className="flex items-center justify-center py-12 text-muted-foreground">
              No risky trucks identified
            </div>
          )}
        </CardContent>
      </Card>

      <div className="flex items-center justify-center py-4">
        <div className="flex items-center gap-2 rounded-full bg-secondary/50 px-4 py-2">
          <Brain className="h-4 w-4 text-primary" />
          <span className="text-xs text-muted-foreground">
            Analysis powered by AI · Copilot integration ready
          </span>
          <Sparkles className="h-3 w-3 text-yellow-400" />
        </div>
      </div>
    </div>
  );
}
