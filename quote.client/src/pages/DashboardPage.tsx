// src/pages/DashboardPage.tsx
import React, { useMemo } from 'react';
import { useQuery } from '@tanstack/react-query';
import { quotesApi } from '../services/api';
import { useAuth } from '../context/AuthContext';
import { useNavigate } from 'react-router-dom';
import {
  BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip,
  ResponsiveContainer, PieChart, Pie, Cell, Legend,
} from 'recharts';

// ─── Shared helpers ────────────────────────────────────────────────────────

const STATUS_META: Record<string, { badge: string; dot: string }> = {
  Draft:     { badge: 'badge badge-draft',     dot: 'bg-slate-400' },
  Submitted: { badge: 'badge badge-submitted', dot: 'bg-amber-500' },
  Approved:  { badge: 'badge badge-approved',  dot: 'bg-emerald-500' },
  Rejected:  { badge: 'badge badge-rejected',  dot: 'bg-red-500' },
  Finalized: { badge: 'badge badge-finalized', dot: 'bg-blue-500' },
};

function StatusBadge({ status }: { status: string }) {
  const m = STATUS_META[status] ?? STATUS_META.Draft;
  const statusLabels: Record<string, string> = {
    Draft: '✏ Draft',
    Submitted: '⏳ Submitted',
    Approved: '✓ Approved',
    Rejected: '✗ Rejected',
    Finalized: '■ Finalized',
  };
  return (
    <span className={m.badge} role="status">
      <span className={`w-1.5 h-1.5 rounded-full ${m.dot}`} aria-hidden="true" />
      <span aria-label={`Status: ${status}`}>{statusLabels[status] ?? status}</span>
    </span>
  );
}

const PIE_COLORS: Record<string, string> = {
  Draft: '#94a3b8', Submitted: '#f59e0b',
  Approved: '#10b981', Rejected: '#ef4444', Finalized: '#3b82f6',
};

const ChartTooltip = ({ active, payload, label }: any) => {
  if (!active || !payload?.length) return null;
  return (
    <div className="bg-slate-900 text-white text-xs rounded-lg px-3 py-2 shadow-xl border border-slate-700">
      {label && <p className="font-semibold mb-0.5">{label}</p>}
      {payload.map((p: any) => (
        <p key={p.name}>
          {p.name}:{' '}
          <span className="font-bold">
            {typeof p.value === 'number' && p.value > 999
              ? `$${p.value.toLocaleString()}`
              : p.value}
          </span>
        </p>
      ))}
    </div>
  );
};

// ─── Stat card ────────────────────────────────────────────────────────────

interface StatCardProps {
  label: string;
  value: string | number;
  sub?: string;
  iconBg: string;
  icon: React.ReactNode;
  accent?: string; // left-border accent color class
}

function StatCard({ label, value, sub, iconBg, icon, accent = 'border-l-blue-500' }: StatCardProps) {
  return (
    <div className={`stat-card border-l-4 ${accent}`} role="group" aria-label={`${label}: ${value}${sub ? `, ${sub}` : ''}`}>
      <div className={`stat-icon ${iconBg}`} aria-hidden="true">{icon}</div>
      <div className="min-w-0">
        <p className="text-xs text-slate-500 font-semibold uppercase tracking-wide">{label}</p>
        <p className="text-2xl font-bold text-slate-900 mt-0.5 leading-none">{value}</p>
        {sub && <p className="text-xs text-slate-400 mt-1">{sub}</p>}
      </div>
    </div>
  );
}

// ─── Loading skeleton ─────────────────────────────────────────────────────

function TableSkeleton({ rows = 5, cols = 6 }: { rows?: number; cols?: number }) {
  return (
    <div className="divide-y divide-slate-100" role="status" aria-label="Loading data">
      <span className="sr-only">Loading...</span>
      {Array.from({ length: rows }).map((_, r) => (
        <div key={r} className="px-5 py-3.5 flex gap-4">
          {Array.from({ length: cols }).map((_, c) => (
            <div key={c} className="h-3 bg-slate-100 rounded animate-pulse flex-1" style={{ maxWidth: `${50 + (c * 20) % 60}%` }} />
          ))}
        </div>
      ))}
    </div>
  );
}

// ─── Empty state ─────────────────────────────────────────────────────────

function EmptyQuotes({ onAction }: { onAction: () => void }) {
  return (
    <div className="py-14 flex flex-col items-center gap-3">
      <div className="w-14 h-14 bg-slate-100 rounded-xl flex items-center justify-center">
        <svg className="w-6 h-6 text-slate-400" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.5}>
          <path strokeLinecap="round" strokeLinejoin="round" d="M19.5 14.25v-2.625a3.375 3.375 0 00-3.375-3.375h-1.5A1.125 1.125 0 0113.5 7.125v-1.5a3.375 3.375 0 00-3.375-3.375H8.25m0 12.75h7.5m-7.5 3H12M10.5 2.25H5.625c-.621 0-1.125.504-1.125 1.125v17.25c0 .621.504 1.125 1.125 1.125h12.75c.621 0 1.125-.504 1.125-1.125V11.25a9 9 0 00-9-9z" />
        </svg>
      </div>
      <p className="text-slate-600 font-medium">No quotes yet</p>
      <p className="text-slate-400 text-sm">Get started by creating your first quote</p>
      <button onClick={onAction} className="btn-primary mt-1">+ Create Quote</button>
    </div>
  );
}

// ═══════════════════════════════════════════════════════════════════════════
//  SALES REP DASHBOARD  — focused on own activity, no financial pipeline
// ═══════════════════════════════════════════════════════════════════════════

function SalesRepDashboard({ quotes, isLoading, navigate }: { quotes: any[]; isLoading: boolean; navigate: (p: string) => void }) {
  const myQuotes = quotes; // API already scopes to the user on the backend

  const byStatus = useMemo(() =>
    myQuotes.reduce((acc: Record<string, number>, q: any) => {
      acc[q.status] = (acc[q.status] || 0) + 1;
      return acc;
    }, {}), [myQuotes]);

  const drafts    = myQuotes.filter((q: any) => q.status === 'Draft');
  const submitted = myQuotes.filter((q: any) => q.status === 'Submitted');
  const approved  = myQuotes.filter((q: any) => q.status === 'Approved' || q.status === 'Finalized');
  const rejected  = myQuotes.filter((q: any) => q.status === 'Rejected');
  const recent    = myQuotes.slice(0, 8);

  return (
    <div className="p-6 space-y-5 max-w-[1200px] mx-auto animate-fade-in">
      {/* Header */}
      <div className="page-header">
        <div>
          <h1 className="page-title">My Quotes</h1>
          <p className="page-subtitle">
            {new Date().toLocaleDateString('en-US', { weekday: 'long', month: 'long', day: 'numeric', year: 'numeric' })}
          </p>
        </div>
        <button onClick={() => navigate('/quotes')} className="btn-primary">
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
            <path strokeLinecap="round" strokeLinejoin="round" d="M12 4.5v15m7.5-7.5h-15" />
          </svg>
          New Quote
        </button>
      </div>

      {/* KPIs — activity-focused, no revenue/pipeline numbers */}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
        <StatCard
          label="Total Quotes"
          value={myQuotes.length}
          sub="All time"
          iconBg="bg-blue-50"
          accent="border-l-blue-500"
          icon={<svg className="w-5 h-5 text-blue-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}><path strokeLinecap="round" strokeLinejoin="round" d="M19.5 14.25v-2.625a3.375 3.375 0 00-3.375-3.375h-1.5A1.125 1.125 0 0113.5 7.125v-1.5a3.375 3.375 0 00-3.375-3.375H8.25m0 12.75h7.5m-7.5 3H12M10.5 2.25H5.625c-.621 0-1.125.504-1.125 1.125v17.25c0 .621.504 1.125 1.125 1.125h12.75c.621 0 1.125-.504 1.125-1.125V11.25a9 9 0 00-9-9z" /></svg>}
        />
        <StatCard
          label="In Draft"
          value={drafts.length}
          sub="Needs completion"
          iconBg="bg-slate-100"
          accent="border-l-slate-400"
          icon={<svg className="w-5 h-5 text-slate-500" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}><path strokeLinecap="round" strokeLinejoin="round" d="M16.862 4.487l1.687-1.688a1.875 1.875 0 112.652 2.652L10.582 16.07a4.5 4.5 0 01-1.897 1.13L6 18l.8-2.685a4.5 4.5 0 011.13-1.897l8.932-8.931zm0 0L19.5 7.125" /></svg>}
        />
        <StatCard
          label="Awaiting Approval"
          value={submitted.length}
          sub="Sent to manager"
          iconBg="bg-amber-50"
          accent="border-l-amber-500"
          icon={<svg className="w-5 h-5 text-amber-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}><path strokeLinecap="round" strokeLinejoin="round" d="M12 6v6h4.5m4.5 0a9 9 0 11-18 0 9 9 0 0118 0z" /></svg>}
        />
        <StatCard
          label="Approved"
          value={approved.length}
          sub={`${rejected.length} rejected`}
          iconBg="bg-emerald-50"
          accent="border-l-emerald-500"
          icon={<svg className="w-5 h-5 text-emerald-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}><path strokeLinecap="round" strokeLinejoin="round" d="M9 12.75L11.25 15 15 9.75M21 12a9 9 0 11-18 0 9 9 0 0118 0z" /></svg>}
        />
      </div>

      {/* Action needed — drafts that haven't been submitted */}
      {drafts.length > 0 && (
        <div className="card border-l-4 border-l-slate-300">
          <div className="card-header">
            <div className="flex items-center gap-2">
              <h2 className="font-semibold text-slate-800">Drafts — Action Required</h2>
              <span className="badge badge-draft">{drafts.length}</span>
            </div>
            <button onClick={() => navigate('/quotes')} className="text-xs text-blue-600 hover:underline font-medium">View all →</button>
          </div>
          <div className="overflow-x-auto">
            <table className="data-table">
              <thead>
                <tr>
                  {['Quote ID', 'Name', 'Customer', 'Total Cost', 'Version', ''].map(h => <th key={h}>{h}</th>)}
                </tr>
              </thead>
              <tbody>
                {drafts.slice(0, 5).map((q: any) => (
                  <tr key={q.id} className="cursor-pointer" onClick={() => navigate(`/quotes/${q.id}`)}
                    onKeyDown={e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); navigate(`/quotes/${q.id}`); }}}
                    tabIndex={0} role="link" aria-label={`Draft quote ${q.quoteId}: ${q.quoteName}`}>
                    <td className="font-mono text-blue-600 text-xs font-semibold">{q.quoteId}</td>
                    <td className="font-medium text-slate-800">{q.quoteName}</td>
                    <td className="text-slate-600">{q.customerName}</td>
                    <td className="font-mono text-slate-700">${q.totalCost.toLocaleString()}</td>
                    <td className="text-slate-500">V{q.versionNumber}{q.isFinal && ' ★'}</td>
                    <td><span className="text-blue-500 text-xs font-medium">Continue →</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Rejected — needs re-work */}
      {rejected.length > 0 && (
        <div className="card border-l-4 border-l-red-400">
          <div className="card-header">
            <div className="flex items-center gap-2">
              <h2 className="font-semibold text-slate-800">Rejected — Needs Revision</h2>
              <span className="badge badge-rejected">{rejected.length}</span>
            </div>
          </div>
          <div className="overflow-x-auto">
            <table className="data-table">
              <thead>
                <tr>
                  {['Quote ID', 'Name', 'Customer', 'Final Price', ''].map(h => <th key={h}>{h}</th>)}
                </tr>
              </thead>
              <tbody>
                {rejected.slice(0, 3).map((q: any) => (
                  <tr key={q.id} className="cursor-pointer" onClick={() => navigate(`/quotes/${q.id}`)}
                    onKeyDown={e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); navigate(`/quotes/${q.id}`); }}}
                    tabIndex={0} role="link" aria-label={`Rejected quote ${q.quoteId}: ${q.quoteName}`}>
                    <td className="font-mono text-blue-600 text-xs font-semibold">{q.quoteId}</td>
                    <td className="font-medium text-slate-800">{q.quoteName}</td>
                    <td className="text-slate-600">{q.customerName}</td>
                    <td className="font-mono text-slate-700">${q.finalPrice.toLocaleString()}</td>
                    <td><span className="text-blue-500 text-xs font-medium">Revise →</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Recent activity */}
      <div className="card">
        <div className="card-header">
          <h2 className="font-semibold text-slate-800">Recent Activity</h2>
          <button onClick={() => navigate('/quotes')} className="text-xs text-blue-600 hover:underline font-medium">View all →</button>
        </div>
        {isLoading ? (
          <TableSkeleton />
        ) : recent.length === 0 ? (
          <EmptyQuotes onAction={() => navigate('/quotes')} />
        ) : (
          <div className="overflow-x-auto">
            <table className="data-table">
              <thead>
                <tr>
                  {['Quote ID', 'Name', 'Customer', 'Version', 'Final Price', 'Status'].map(h => <th key={h}>{h}</th>)}
                </tr>
              </thead>
              <tbody>
                {recent.map((q: any) => (
                  <tr key={q.id} className="cursor-pointer" onClick={() => navigate(`/quotes/${q.id}`)}
                    onKeyDown={e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); navigate(`/quotes/${q.id}`); }}}
                    tabIndex={0} role="link" aria-label={`Quote ${q.quoteId}: ${q.quoteName}, status ${q.status}`}>
                    <td className="font-mono text-blue-600 text-xs font-semibold">{q.quoteId}</td>
                    <td className="font-medium text-slate-800">{q.quoteName}</td>
                    <td className="text-slate-600">{q.customerName}</td>
                    <td className="text-slate-500">V{q.versionNumber}{q.isFinal && ' ★'}</td>
                    <td className="font-mono font-semibold text-emerald-700">${q.finalPrice.toLocaleString()}</td>
                    <td><StatusBadge status={q.status} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

// ═══════════════════════════════════════════════════════════════════════════
//  MANAGER / ADMIN DASHBOARD  — full pipeline, team stats, approvals queue
// ═══════════════════════════════════════════════════════════════════════════

function ManagerDashboard({ quotes, isLoading, navigate, isAdmin }: {
  quotes: any[]; isLoading: boolean; navigate: (p: string) => void; isAdmin: boolean;
}) {
  const stats = useMemo(() => {
    const byStatus = quotes.reduce((acc: Record<string, number>, q: any) => {
      acc[q.status] = (acc[q.status] || 0) + 1;
      return acc;
    }, {} as Record<string, number>);

    const closedCount = (byStatus.Approved || 0) + (byStatus.Finalized || 0);
    const winRate     = quotes.length ? Math.round(closedCount / quotes.length * 100) : 0;
    const pipeline    = quotes
      .filter((q: any) => q.status === 'Approved' || q.status === 'Finalized')
      .reduce((s: number, q: any) => s + (q.finalPrice || 0), 0);
    const avgDeal     = quotes.length
      ? Math.round(quotes.reduce((s: number, q: any) => s + (q.finalPrice || 0), 0) / quotes.length)
      : 0;

    return { byStatus, winRate, pipeline, avgDeal };
  }, [quotes]);

  const pending = quotes.filter((q: any) => q.status === 'Submitted');
  const recent  = quotes.slice(0, 10);

  // Top customers by revenue
  const customerData = useMemo(() => {
    const map: Record<string, number> = {};
    quotes.forEach((q: any) => {
      map[q.customerName] = (map[q.customerName] || 0) + (q.finalPrice || 0);
    });
    return Object.entries(map)
      .sort(([, a], [, b]) => b - a)
      .slice(0, 6)
      .map(([name, value]) => ({
        name: name.length > 14 ? name.slice(0, 14) + '…' : name,
        value,
      }));
  }, [quotes]);

  const pieData = useMemo(() =>
    Object.entries(stats.byStatus).map(([name, value]) => ({ name, value })),
    [stats.byStatus]);

  // Quotes by rep
  const repData = useMemo(() => {
    const map: Record<string, number> = {};
    quotes.forEach((q: any) => {
      map[q.createdByName] = (map[q.createdByName] || 0) + 1;
    });
    return Object.entries(map)
      .sort(([, a], [, b]) => b - a)
      .map(([name, count]) => ({ name: name.split(' ')[0], count }));
  }, [quotes]);

  return (
    <div className="p-6 space-y-5 max-w-[1400px] mx-auto animate-fade-in">
      {/* Header */}
      <div className="page-header">
        <div>
          <h1 className="page-title">{isAdmin ? 'Admin Overview' : 'Sales Overview'}</h1>
          <p className="page-subtitle">
            {new Date().toLocaleDateString('en-US', { weekday: 'long', month: 'long', day: 'numeric', year: 'numeric' })}
          </p>
        </div>
        <div className="flex gap-2">
          <button onClick={() => navigate('/quotes')} className="btn-secondary">All Quotes</button>
          <button onClick={() => navigate('/quotes')} className="btn-primary">
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
              <path strokeLinecap="round" strokeLinejoin="round" d="M12 4.5v15m7.5-7.5h-15" />
            </svg>
            New Quote
          </button>
        </div>
      </div>

      {/* KPIs */}
      <div className="grid grid-cols-2 xl:grid-cols-4 gap-4">
        <StatCard
          label="Total Quotes"
          value={quotes.length}
          sub={`${stats.byStatus.Draft || 0} in draft`}
          iconBg="bg-blue-50"
          accent="border-l-blue-500"
          icon={<svg className="w-5 h-5 text-blue-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}><path strokeLinecap="round" strokeLinejoin="round" d="M19.5 14.25v-2.625a3.375 3.375 0 00-3.375-3.375h-1.5A1.125 1.125 0 0113.5 7.125v-1.5a3.375 3.375 0 00-3.375-3.375H8.25m0 12.75h7.5m-7.5 3H12M10.5 2.25H5.625c-.621 0-1.125.504-1.125 1.125v17.25c0 .621.504 1.125 1.125 1.125h12.75c.621 0 1.125-.504 1.125-1.125V11.25a9 9 0 00-9-9z" /></svg>}
        />
        <StatCard
          label="Closed Revenue"
          value={`$${(stats.pipeline / 1000).toFixed(1)}k`}
          sub="Approved + Finalized"
          iconBg="bg-emerald-50"
          accent="border-l-emerald-500"
          icon={<svg className="w-5 h-5 text-emerald-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}><path strokeLinecap="round" strokeLinejoin="round" d="M2.25 18.75a60.07 60.07 0 0115.797 2.101c.727.198 1.453-.342 1.453-1.096V18.75M3.75 4.5v.75A.75.75 0 013 6h-.75m0 0v-.375c0-.621.504-1.125 1.125-1.125H20.25M2.25 6v9m18-10.5v.75c0 .414.336.75.75.75h.75m-1.5-1.5h.375c.621 0 1.125.504 1.125 1.125v9.75c0 .621-.504 1.125-1.125 1.125h-.375m1.5-1.5H21a.75.75 0 00-.75.75v.75m0 0H3.75m0 0h-.375a1.125 1.125 0 01-1.125-1.125V15m1.5 1.5v-.75A.75.75 0 003 15h-.75M15 10.5a3 3 0 11-6 0 3 3 0 016 0zm3 0h.008v.008H18V10.5zm-12 0h.008v.008H6V10.5z" /></svg>}
        />
        <StatCard
          label="Win Rate"
          value={`${stats.winRate}%`}
          sub="Approved ÷ Total"
          iconBg="bg-violet-50"
          accent="border-l-violet-500"
          icon={<svg className="w-5 h-5 text-violet-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}><path strokeLinecap="round" strokeLinejoin="round" d="M16.5 18.75h-9m9 0a3 3 0 013 3h-15a3 3 0 013-3m9 0v-3.375c0-.621-.503-1.125-1.125-1.125h-.871M7.5 18.75v-3.375c0-.621.504-1.125 1.125-1.125h.872m5.007 0H9.497m5.007 0a7.454 7.454 0 01-.982-3.172M9.497 14.25a7.454 7.454 0 00.981-3.172M5.25 4.236c-.982.143-1.954.317-2.916.52A6.003 6.003 0 007.73 9.728M5.25 4.236V4.5c0 2.108.966 3.99 2.48 5.228M5.25 4.236V2.721C7.456 2.41 9.71 2.25 12 2.25c2.291 0 4.545.16 6.75.47v1.516M7.73 9.728a6.726 6.726 0 002.748 1.35m8.272-6.842V4.5c0 2.108-.966 3.99-2.48 5.228m2.48-5.492a46.32 46.32 0 012.916.52 6.003 6.003 0 01-5.395 4.972m0 0a6.726 6.726 0 01-2.749 1.35m0 0a6.772 6.772 0 01-3.044 0" /></svg>}
        />
        <StatCard
          label="Avg Deal Size"
          value={`$${stats.avgDeal.toLocaleString()}`}
          sub="Across all quotes"
          iconBg="bg-amber-50"
          accent="border-l-amber-500"
          icon={<svg className="w-5 h-5 text-amber-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}><path strokeLinecap="round" strokeLinejoin="round" d="M3 13.125C3 12.504 3.504 12 4.125 12h2.25c.621 0 1.125.504 1.125 1.125v6.75C7.5 20.496 6.996 21 6.375 21h-2.25A1.125 1.125 0 013 19.875v-6.75zM9.75 8.625c0-.621.504-1.125 1.125-1.125h2.25c.621 0 1.125.504 1.125 1.125v11.25c0 .621-.504 1.125-1.125 1.125h-2.25a1.125 1.125 0 01-1.125-1.125V8.625zM16.5 4.125c0-.621.504-1.125 1.125-1.125h2.25C20.496 3 21 3.504 21 4.125v15.75c0 .621-.504 1.125-1.125 1.125h-2.25a1.125 1.125 0 01-1.125-1.125V4.125z" /></svg>}
        />
      </div>

      {/* Pending approvals — priority block */}
      {pending.length > 0 && (
        <div className="card border border-amber-200 border-l-4 border-l-amber-500">
          <div className="card-header bg-amber-50/50">
            <div className="flex items-center gap-2">
              <span className="w-2 h-2 rounded-full bg-amber-500 animate-pulse" />
              <h2 className="font-semibold text-slate-800">Pending Approvals</h2>
              <span className="badge badge-submitted">{pending.length}</span>
            </div>
            <button onClick={() => navigate('/quotes')} className="text-xs text-blue-600 hover:underline font-medium">
              View all →
            </button>
          </div>
          <div className="overflow-x-auto">
            <table className="data-table">
              <thead>
                <tr>
                  {['Quote ID', 'Name', 'Customer', 'Final Price', 'Submitted By', ''].map(h => <th key={h}>{h}</th>)}
                </tr>
              </thead>
              <tbody>
                {pending.map((q: any) => (
                  <tr key={q.id} className="cursor-pointer" onClick={() => navigate(`/quotes/${q.id}`)}
                    onKeyDown={e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); navigate(`/quotes/${q.id}`); }}}
                    tabIndex={0} role="link" aria-label={`Pending approval: ${q.quoteId} ${q.quoteName} by ${q.createdByName}`}>
                    <td className="font-mono text-blue-600 text-xs font-semibold">{q.quoteId}</td>
                    <td className="font-medium text-slate-800">{q.quoteName}</td>
                    <td className="text-slate-600">{q.customerName}</td>
                    <td className="font-semibold text-emerald-700">${q.finalPrice.toLocaleString()}</td>
                    <td className="text-slate-500 text-xs">{q.createdByName}</td>
                    <td>
                      <span className="inline-flex items-center gap-1 text-xs font-semibold text-amber-700 bg-amber-50 border border-amber-200 px-2 py-0.5 rounded-full">
                        Review →
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Charts row */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
        {/* Revenue by customer */}
        <div className="card lg:col-span-2">
          <div className="card-header">
            <h2 className="font-semibold text-slate-800">Revenue by Customer</h2>
            <span className="text-xs text-slate-400 bg-slate-100 px-2 py-1 rounded-full">Top 6</span>
          </div>
          <div className="card-body pt-2">
            {customerData.length > 0 ? (
              <ResponsiveContainer width="100%" height={210}>
                <BarChart data={customerData} margin={{ top: 4, right: 8, bottom: 0, left: 0 }}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#f1f5f9" vertical={false} />
                  <XAxis dataKey="name" tick={{ fontSize: 11, fill: '#94a3b8' }} axisLine={false} tickLine={false} />
                  <YAxis tickFormatter={v => `$${(v / 1000).toFixed(0)}k`} tick={{ fontSize: 11, fill: '#94a3b8' }} axisLine={false} tickLine={false} width={44} />
                  <Tooltip content={<ChartTooltip />} />
                  <Bar dataKey="value" name="Revenue" radius={[5, 5, 0, 0]} maxBarSize={44}>
                    {customerData.map((_, i) => (
                      <Cell key={i} fill={i === 0 ? '#3b82f6' : i === 1 ? '#6366f1' : '#8b5cf6'} />
                    ))}
                  </Bar>
                </BarChart>
              </ResponsiveContainer>
            ) : (
              <div className="h-[210px] flex items-center justify-center text-slate-400 text-sm">
                No revenue data yet
              </div>
            )}
          </div>
        </div>

        {/* Status mix */}
        <div className="card">
          <div className="card-header">
            <h2 className="font-semibold text-slate-800">Status Mix</h2>
          </div>
          <div className="card-body pt-2">
            {pieData.length > 0 ? (
              <ResponsiveContainer width="100%" height={210}>
                <PieChart>
                  <Pie
                    data={pieData}
                    cx="50%" cy="42%"
                    innerRadius={52} outerRadius={78}
                    paddingAngle={3} dataKey="value"
                  >
                    {pieData.map(entry => (
                      <Cell key={entry.name} fill={PIE_COLORS[entry.name] ?? '#94a3b8'} />
                    ))}
                  </Pie>
                  <Tooltip content={<ChartTooltip />} />
                  <Legend iconType="circle" iconSize={8}
                    formatter={v => <span className="text-xs text-slate-600">{v}</span>} />
                </PieChart>
              </ResponsiveContainer>
            ) : (
              <div className="h-[210px] flex items-center justify-center text-slate-400 text-sm">
                No data yet
              </div>
            )}
          </div>
        </div>
      </div>

      {/* Quotes by rep (admin only — team view) */}
      {isAdmin && repData.length > 0 && (
        <div className="card">
          <div className="card-header">
            <h2 className="font-semibold text-slate-800">Quotes by Sales Rep</h2>
          </div>
          <div className="card-body pt-2">
            <ResponsiveContainer width="100%" height={160}>
              <BarChart data={repData} layout="vertical" margin={{ top: 0, right: 8, bottom: 0, left: 0 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#f1f5f9" horizontal={false} />
                <XAxis type="number" tick={{ fontSize: 11, fill: '#94a3b8' }} axisLine={false} tickLine={false} />
                <YAxis dataKey="name" type="category" tick={{ fontSize: 12, fill: '#64748b', fontWeight: 500 }} axisLine={false} tickLine={false} width={72} />
                <Tooltip content={<ChartTooltip />} />
                <Bar dataKey="count" name="Quotes" fill="#10b981" radius={[0, 5, 5, 0]} maxBarSize={20} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>
      )}

      {/* Recent quotes */}
      <div className="card">
        <div className="card-header">
          <h2 className="font-semibold text-slate-800">Recent Quotes</h2>
          <button onClick={() => navigate('/quotes')} className="text-xs text-blue-600 hover:underline font-medium">View all →</button>
        </div>
        {isLoading ? (
          <TableSkeleton rows={6} cols={7} />
        ) : recent.length === 0 ? (
          <EmptyQuotes onAction={() => navigate('/quotes')} />
        ) : (
          <div className="overflow-x-auto">
            <table className="data-table">
              <thead>
                <tr>
                  {['Quote ID', 'Name', 'Customer', 'Ver.', 'Total Cost', 'Final Price', 'Status', 'Created By'].map(h => <th key={h}>{h}</th>)}
                </tr>
              </thead>
              <tbody>
                {recent.map((q: any) => (
                  <tr key={q.id} className="cursor-pointer" onClick={() => navigate(`/quotes/${q.id}`)}
                    onKeyDown={e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); navigate(`/quotes/${q.id}`); }}}
                    tabIndex={0} role="link" aria-label={`Quote ${q.quoteId}: ${q.quoteName}, status ${q.status}`}>
                    <td className="font-mono text-blue-600 text-xs font-semibold">{q.quoteId}</td>
                    <td className="font-medium text-slate-800">{q.quoteName}</td>
                    <td className="text-slate-600">{q.customerName}</td>
                    <td className="text-slate-500">V{q.versionNumber}{q.isFinal && ' ★'}</td>
                    <td className="font-mono text-slate-600">${q.totalCost.toLocaleString()}</td>
                    <td className="font-mono font-semibold text-emerald-700">${q.finalPrice.toLocaleString()}</td>
                    <td><StatusBadge status={q.status} /></td>
                    <td className="text-slate-500 text-xs">{q.createdByName}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

// ═══════════════════════════════════════════════════════════════════════════
//  ROOT — pick the right dashboard based on role
// ═══════════════════════════════════════════════════════════════════════════

export default function DashboardPage() {
  const { isSalesRep, isAdmin } = useAuth();
  const navigate = useNavigate();

  const { data: quotes = [], isLoading } = useQuery({
    queryKey: ['quotes'],
    queryFn: () => quotesApi.getAll().then(r => r.data),
  });

  const props = { quotes: quotes as any[], isLoading, navigate };

  return isSalesRep
    ? <SalesRepDashboard {...props} />
    : <ManagerDashboard {...props} isAdmin={isAdmin} />;
}
