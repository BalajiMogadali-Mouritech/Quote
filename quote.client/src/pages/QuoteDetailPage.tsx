// src/pages/QuoteDetailPage.tsx
import React, { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import toast from 'react-hot-toast';
import { quotesApi, componentsApi } from '../services/api';
import { useAuth } from '../context/AuthContext';

// ── Status config ─────────────────────────────────────────────────────────────
const STATUS_META: Record<string, { badge: string; dot: string; step: number }> = {
  Draft:      { badge: 'badge badge-draft',      dot: 'bg-slate-400', step: 0 },
  Submitted:  { badge: 'badge badge-submitted',  dot: 'bg-amber-500', step: 1 },
  Approved:   { badge: 'badge badge-approved',   dot: 'bg-emerald-500', step: 2 },
  Rejected:   { badge: 'badge badge-rejected',   dot: 'bg-red-500', step: 2 },
  Finalized:  { badge: 'badge badge-finalized',  dot: 'bg-blue-500', step: 3 },
};

function StatusBadge({ status }: { status: string }) {
  const meta = STATUS_META[status] ?? { badge: 'badge badge-draft', dot: 'bg-slate-400', step: 0 };
  const statusLabels: Record<string, string> = {
    Draft: '✏ Draft',
    Submitted: '⏳ Submitted',
    Approved: '✓ Approved',
    Rejected: '✗ Rejected',
    Finalized: '■ Finalized',
  };
  return (
    <span className={`${meta.badge} text-sm px-3 py-1.5`} role="status">
      <span className={`w-2 h-2 rounded-full ${meta.dot}`} aria-hidden="true" />
      <span aria-label={`Status: ${status}`}>{statusLabels[status] ?? status}</span>
    </span>
  );
}

// ── Workflow progress bar ─────────────────────────────────────────────────────
const STEPS = ['Draft', 'Submitted', 'Approved / Rejected', 'Finalized'];

function WorkflowProgress({ status }: { status: string }) {
  const step = STATUS_META[status]?.step ?? 0;
  const isRejected = status === 'Rejected';
  return (
    <div className="flex items-center gap-0" role="progressbar" aria-valuenow={step + 1} aria-valuemin={1} aria-valuemax={STEPS.length} aria-label={`Workflow progress: ${status}`}>
      {STEPS.map((label, i) => {
        const done = i < step;
        const active = i === step;
        const isRejStep = isRejected && i === 2;
        return (
          <React.Fragment key={label}>
            <div className="flex flex-col items-center min-w-0">
              <div
                className={`w-6 h-6 rounded-full flex items-center justify-center text-xs font-bold border-2 flex-shrink-0 transition-all ${
                  isRejStep
                    ? 'bg-red-500 border-red-500 text-white'
                    : done
                    ? 'bg-blue-600 border-blue-600 text-white'
                    : active
                    ? 'bg-white border-blue-600 text-blue-600'
                    : 'bg-white border-slate-200 text-slate-300'
                }`}
              >
                {done ? '✓' : i + 1}
              </div>
              <p className={`text-[10px] mt-1 text-center whitespace-nowrap hidden sm:block ${active || done ? 'text-slate-600 font-medium' : 'text-slate-300'}`}>
                {label}
              </p>
            </div>
            {i < STEPS.length - 1 && (
              <div className={`flex-1 h-0.5 mx-1 mb-4 transition-all ${i < step ? 'bg-blue-600' : 'bg-slate-100'}`} />
            )}
          </React.Fragment>
        );
      })}
    </div>
  );
}

// ── Pricing ring ─────────────────────────────────────────────────────────────
function PricingRing({ marginPercent, totalCost, finalPrice }: { marginPercent: number; totalCost: number; finalPrice: number }) {
  const r = 36;
  const circ = 2 * Math.PI * r;
  const dashoffset = circ * (1 - marginPercent / 100);
  return (
    <div className="flex items-center gap-5 py-2" role="group" aria-label={`Pricing: total cost $${totalCost.toLocaleString()}, margin ${marginPercent}%, final price $${finalPrice.toLocaleString()}`}>
      <div className="relative flex-shrink-0">
        <svg width="88" height="88" viewBox="0 0 88 88" role="img" aria-label={`Margin: ${marginPercent}%`}>
          <circle cx="44" cy="44" r={r} fill="none" stroke="#f1f5f9" strokeWidth="8" />
          <circle
            cx="44" cy="44" r={r} fill="none"
            stroke="#3b82f6" strokeWidth="8"
            strokeDasharray={circ}
            strokeDashoffset={dashoffset}
            strokeLinecap="round"
            transform="rotate(-90 44 44)"
            style={{ transition: 'stroke-dashoffset 0.6s ease' }}
          />
        </svg>
        <div className="absolute inset-0 flex flex-col items-center justify-center">
          <p className="text-lg font-bold text-slate-800">{marginPercent}%</p>
          <p className="text-[10px] text-slate-400 leading-none">margin</p>
        </div>
      </div>
      <div className="space-y-2 flex-1 min-w-0">
        <div className="flex justify-between text-sm">
          <span className="text-slate-500">Total Cost</span>
          <span className="font-mono font-medium">${totalCost.toLocaleString()}</span>
        </div>
        <div className="flex justify-between text-sm">
          <span className="text-slate-500">Margin</span>
          <span className="font-mono text-blue-600 font-semibold">{marginPercent}%</span>
        </div>
        <div className="flex justify-between text-sm pt-2 border-t border-slate-100">
          <span className="font-semibold text-slate-800">Final Price</span>
          <span className="font-mono font-bold text-emerald-600 text-base">${finalPrice.toLocaleString()}</span>
        </div>
      </div>
    </div>
  );
}

// ── Main ──────────────────────────────────────────────────────────────────────
export default function QuoteDetailPage() {
  const { id } = useParams<{ id: string }>();
  const qid = Number(id);
  const navigate = useNavigate();
  const qc = useQueryClient();
  const { user, isManager } = useAuth();

  const [showAddItem, setShowAddItem] = useState(false);
  const [newItem, setNewItem] = useState({ componentType: 'Equipment', description: '', cost: '', masterComponentId: '' });
  const [approvalNotes, setApprovalNotes] = useState('');
  const [showApproval, setShowApproval] = useState(false);

  const { data: quote, isLoading } = useQuery({
    queryKey: ['quote', qid],
    queryFn: () => quotesApi.getById(qid).then(r => r.data),
  });

  const { data: versions } = useQuery({
    queryKey: ['versions', qid],
    queryFn: () => quotesApi.getVersions(qid).then(r => r.data),
    enabled: !!quote,
  });

  const { data: components = [] } = useQuery({
    queryKey: ['mastercomponents'],
    queryFn: () => componentsApi.getAll().then(r => r.data),
  });

  const invalidate = () => {
    qc.invalidateQueries({ queryKey: ['quote', qid] });
    qc.invalidateQueries({ queryKey: ['quotes'] });
    qc.invalidateQueries({ queryKey: ['versions', qid] });
  };

  const addItemMutation = useMutation({
    mutationFn: (data: any) => quotesApi.addLineItem(qid, data),
    onSuccess: () => {
      invalidate();
      toast.success('Line item added');
      setShowAddItem(false);
      setNewItem({ componentType: 'Equipment', description: '', cost: '', masterComponentId: '' });
    },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed to add item'),
  });

  const removeItemMutation = useMutation({
    mutationFn: (itemId: number) => quotesApi.removeLineItem(qid, itemId),
    onSuccess: () => { invalidate(); toast.success('Item removed'); },
  });

  const versionMutation = useMutation({
    mutationFn: () => quotesApi.createVersion(qid),
    onSuccess: (res) => { invalidate(); toast.success('New version created'); navigate(`/quotes/${res.data.id}`); },
  });

  const finalizeMutation = useMutation({
    mutationFn: () => quotesApi.finalize(qid),
    onSuccess: () => { invalidate(); toast.success('Marked as final version'); },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const submitMutation = useMutation({
    mutationFn: () => quotesApi.submit(qid),
    onSuccess: () => { invalidate(); toast.success('Submitted for approval'); },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const approveMutation = useMutation({
    mutationFn: (action: string) => quotesApi.approve(qid, { action, notes: approvalNotes }),
    onSuccess: (_, action) => { invalidate(); toast.success(`Quote ${action}d`); setShowApproval(false); },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const handleAddItem = (e: React.FormEvent) => {
    e.preventDefault();
    if (!newItem.description || !newItem.cost) return toast.error('Fill in all fields');
    addItemMutation.mutate({
      componentType: newItem.componentType,
      description: newItem.description,
      cost: parseFloat(newItem.cost),
      masterComponentId: newItem.masterComponentId ? parseInt(newItem.masterComponentId) : null,
    });
  };

  const handleSelectComponent = (compId: string) => {
    const comp = (components as any[]).find((c: any) => c.id === parseInt(compId));
    if (comp) {
      setNewItem(p => ({
        ...p,
        masterComponentId: compId,
        componentType: comp.componentType,
        description: comp.name,
        cost: comp.defaultCost.toString(),
      }));
    }
  };

  const handleExport = async () => {
    try {
      const res = await quotesApi.exportExcel(qid);
      const url = URL.createObjectURL(new Blob([res.data]));
      const a = document.createElement('a');
      a.href = url;
      a.download = `${quote.quoteId}-V${quote.versionNumber}.xlsx`;
      a.click();
      toast.success('Export downloaded');
    } catch {
      toast.error('Export failed');
    }
  };

  const canEdit = quote && quote.status === 'Draft' &&
    (user?.role !== 'SalesRep' || quote.createdByName === user?.name);

  // ── Equipment vs Labour split for cost bar ──────────────────────────────
  const equipCost = quote?.lineItems?.filter((li: any) => li.componentType === 'Equipment').reduce((s: number, li: any) => s + li.cost, 0) ?? 0;
  const labourCost = quote?.lineItems?.filter((li: any) => li.componentType === 'Labour').reduce((s: number, li: any) => s + li.cost, 0) ?? 0;
  const totalForBar = equipCost + labourCost || 1;

  if (isLoading) {
    return (
      <div className="p-8 flex items-center justify-center min-h-[400px]" role="status" aria-busy="true" aria-label="Loading quote">
        <div className="flex items-center gap-3 text-slate-400">
          <svg className="w-5 h-5 animate-spin" fill="none" viewBox="0 0 24 24" aria-hidden="true">
            <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
            <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
          </svg>
          <span>Loading quote…</span>
        </div>
      </div>
    );
  }

  if (!quote) {
    return (
      <div className="p-8 text-center">
        <p className="text-red-500 font-medium">Quote not found</p>
        <button onClick={() => navigate('/quotes')} className="btn-secondary mt-4 mx-auto">← Back to Quotes</button>
      </div>
    );
  }

  return (
    <div className="p-6 max-w-[1200px] mx-auto space-y-6 animate-fade-in">
      {/* ── Back + header ── */}
      <div>
        <button onClick={() => navigate('/quotes')} className="flex items-center gap-1.5 text-sm text-slate-500 hover:text-slate-800 transition-colors mb-4" aria-label="Back to Quotes list">
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2} aria-hidden="true">
            <path strokeLinecap="round" strokeLinejoin="round" d="M10.5 19.5L3 12m0 0l7.5-7.5M3 12h18" />
          </svg>
          Back to Quotes
        </button>

        <div className="flex items-start justify-between flex-wrap gap-4">
          <div>
            <h1 className="text-2xl font-bold text-slate-900">{quote.quoteName}</h1>
            <p className="text-slate-400 text-sm font-mono mt-0.5">
              {quote.quoteId} · Version {quote.versionNumber}
              {quote.isFinal && <span className="ml-2 text-purple-500">★ Final</span>}
            </p>
          </div>
          <div className="flex items-center gap-3">
            {versions?.versions?.length > 1 && (
              <button
                onClick={() => navigate(`/quotes/${qid}/compare`)}
                className="btn-secondary text-xs"
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                  <path strokeLinecap="round" strokeLinejoin="round" d="M7.5 21L3 16.5m0 0L7.5 12M3 16.5h13.5m0-13.5L21 7.5m0 0L16.5 12M21 7.5H7.5" />
                </svg>
                Compare Versions ({versions.versions.length})
              </button>
            )}
            <StatusBadge status={quote.status} />
          </div>
        </div>

        {/* Workflow progress */}
        <div className="mt-5 bg-white rounded-2xl border border-slate-100 shadow-sm px-6 py-4">
          <WorkflowProgress status={quote.status} />
        </div>
      </div>

      {/* ── Two-column layout ── */}
      <div className="grid grid-cols-1 xl:grid-cols-3 gap-5">
        {/* Left: main content */}
        <div className="xl:col-span-2 space-y-5">
          {/* Customer details */}
          <div className="card">
            <div className="card-header">
              <div className="flex items-center gap-2">
                <div className="w-7 h-7 rounded-lg bg-blue-50 flex items-center justify-center">
                  <svg className="w-4 h-4 text-blue-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M15 9h3.75M15 12h3.75M15 15h3.75M4.5 19.5h15a2.25 2.25 0 002.25-2.25V6.75A2.25 2.25 0 0019.5 4.5h-15a2.25 2.25 0 00-2.25 2.25v10.5A2.25 2.25 0 004.5 19.5zm6-10.125a1.875 1.875 0 11-3.75 0 1.875 1.875 0 013.75 0zm1.294 6.336a6.721 6.721 0 01-3.17.789 6.721 6.721 0 01-3.168-.789 3.376 3.376 0 016.338 0z" />
                  </svg>
                </div>
                <h2 className="font-semibold text-slate-800">Customer Details</h2>
              </div>
              {quote.customer.isExisting && (
                <span className="badge badge-approved text-xs">Existing Customer</span>
              )}
            </div>
            <div className="card-body">
              <div className="grid grid-cols-2 gap-x-6 gap-y-3 text-sm">
                <div>
                  <p className="label mb-0.5">Name</p>
                  <p className="font-medium text-slate-800">{quote.customer.name}</p>
                </div>
                <div>
                  <p className="label mb-0.5">Contact</p>
                  <p className="font-medium text-slate-800">{quote.customer.contactNo}</p>
                </div>
                <div className="col-span-2">
                  <p className="label mb-0.5">Address</p>
                  <p className="font-medium text-slate-800">{quote.customer.address}</p>
                </div>
                {quote.customer.isExisting && quote.customer.contractDetails && (
                  <div className="col-span-2">
                    <p className="label mb-0.5">Contract Details</p>
                    <p className="font-medium text-slate-800">{quote.customer.contractDetails}</p>
                  </div>
                )}
              </div>
            </div>
          </div>

          {/* Cost components */}
          <div className="card">
            <div className="card-header">
              <div className="flex items-center gap-2">
                <div className="w-7 h-7 rounded-lg bg-slate-50 flex items-center justify-center">
                  <svg className="w-4 h-4 text-slate-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M6.429 9.75L2.25 12l4.179 2.25m0-4.5l5.571 3 5.571-3m-11.142 0L2.25 7.5 12 2.25l9.75 5.25-4.179 2.25m0 0L21.75 12l-4.179 2.25m0 0l4.179 2.25L12 21.75 2.25 16.5l4.179-2.25m11.142 0l-5.571 3-5.571-3" />
                  </svg>
                </div>
                <h2 className="font-semibold text-slate-800">Cost Components</h2>
                <span className="text-xs text-slate-400">({quote.lineItems.length} items)</span>
              </div>
              {canEdit && (
                <button
                  onClick={() => setShowAddItem(!showAddItem)}
                  className="btn-primary text-xs px-3 py-1.5"
                >
                  {showAddItem ? '✕ Cancel' : '+ Add Item'}
                </button>
              )}
            </div>

            {/* Cost breakdown bar */}
            {quote.lineItems.length > 0 && (
              <div className="px-6 py-3 bg-slate-50 border-b border-slate-100">
                <div className="flex items-center gap-3 text-xs mb-1.5">
                  <span className="flex items-center gap-1.5 text-blue-600 font-medium">
                    <span className="w-2.5 h-2.5 rounded-sm bg-blue-500 inline-block" />
                    Equipment ${equipCost.toLocaleString()} ({Math.round(equipCost / totalForBar * 100)}%)
                  </span>
                  <span className="flex items-center gap-1.5 text-orange-600 font-medium">
                    <span className="w-2.5 h-2.5 rounded-sm bg-orange-400 inline-block" />
                    Labour ${labourCost.toLocaleString()} ({Math.round(labourCost / totalForBar * 100)}%)
                  </span>
                </div>
                <div className="h-2 bg-slate-200 rounded-full overflow-hidden flex">
                  <div
                    className="h-full bg-blue-500 rounded-l-full transition-all"
                    style={{ width: `${(equipCost / totalForBar) * 100}%` }}
                  />
                  <div
                    className="h-full bg-orange-400 rounded-r-full transition-all"
                    style={{ width: `${(labourCost / totalForBar) * 100}%` }}
                  />
                </div>
              </div>
            )}

            {/* Add item form */}
            {showAddItem && canEdit && (
              <div className="px-6 py-4 border-b border-blue-100 bg-blue-50/60">
                <form onSubmit={handleAddItem} className="space-y-3">
                  <div className="grid grid-cols-2 gap-3">
                    <div>
                      <label className="label">From Master List</label>
                      <select
                        className="input"
                        value={newItem.masterComponentId}
                        onChange={e => handleSelectComponent(e.target.value)}
                      >
                        <option value="">— Select component —</option>
                        {(components as any[]).filter((c: any) => c.isActive).map((c: any) => (
                          <option key={c.id} value={c.id}>
                            {c.componentType} – {c.name} (${c.defaultCost})
                          </option>
                        ))}
                      </select>
                    </div>
                    <div>
                      <label className="label">Type</label>
                      <select
                        className="input"
                        value={newItem.componentType}
                        onChange={e => setNewItem(p => ({ ...p, componentType: e.target.value }))}
                      >
                        <option>Equipment</option>
                        <option>Labour</option>
                      </select>
                    </div>
                    <div>
                      <label className="label">Description</label>
                      <input
                        className="input"
                        placeholder="Describe the component…"
                        value={newItem.description}
                        onChange={e => setNewItem(p => ({ ...p, description: e.target.value }))}
                      />
                    </div>
                    <div>
                      <label className="label">Cost ($)</label>
                      <input
                        type="number"
                        step="0.01"
                        min="0"
                        className="input"
                        placeholder="0.00"
                        value={newItem.cost}
                        onChange={e => setNewItem(p => ({ ...p, cost: e.target.value }))}
                      />
                    </div>
                  </div>
                  <div className="flex gap-2 justify-end">
                    <button type="button" onClick={() => setShowAddItem(false)} className="btn-secondary text-xs px-4">
                      Cancel
                    </button>
                    <button type="submit" className="btn-primary text-xs px-4" disabled={addItemMutation.isPending}>
                      {addItemMutation.isPending ? 'Adding…' : 'Add Item'}
                    </button>
                  </div>
                </form>
              </div>
            )}

            {/* Line items table */}
            <div className="overflow-x-auto">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Type</th>
                    <th>Description</th>
                    <th className="text-right">Cost</th>
                    {canEdit && <th className="w-10"></th>}
                  </tr>
                </thead>
                <tbody>
                  {quote.lineItems.map((li: any) => (
                    <tr key={li.id}>
                      <td>
                        <span className={`badge text-xs ${li.componentType === 'Equipment' ? 'bg-blue-50 text-blue-700 border border-blue-100' : 'bg-orange-50 text-orange-700 border border-orange-100'}`}>
                          {li.componentType === 'Equipment' ? '🔧' : '👷'} {li.componentType}
                        </span>
                      </td>
                      <td className="text-slate-700">{li.description}</td>
                      <td className="text-right font-mono font-medium text-slate-800">${li.cost.toLocaleString()}</td>
                      {canEdit && (
                        <td className="text-center">
                          <button
                            onClick={() => removeItemMutation.mutate(li.id)}
                            className="w-7 h-7 rounded-lg hover:bg-red-50 flex items-center justify-center text-slate-300 hover:text-red-500 transition-colors mx-auto"
                          >
                            ✕
                          </button>
                        </td>
                      )}
                    </tr>
                  ))}
                  {quote.lineItems.length === 0 && (
                    <tr>
                      <td colSpan={4} className="px-4 py-10 text-center text-slate-400">
                        <div className="flex flex-col items-center gap-2">
                          <svg className="w-8 h-8 text-slate-200" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.5}>
                            <path strokeLinecap="round" strokeLinejoin="round" d="M6.429 9.75L2.25 12l4.179 2.25m0-4.5l5.571 3 5.571-3m-11.142 0L2.25 7.5 12 2.25l9.75 5.25-4.179 2.25m0 0L21.75 12l-4.179 2.25m0 0l4.179 2.25L12 21.75 2.25 16.5l4.179-2.25m11.142 0l-5.571 3-5.571-3" />
                          </svg>
                          <span className="text-sm">No cost components yet</span>
                          {canEdit && (
                            <button onClick={() => setShowAddItem(true)} className="btn-primary text-xs mt-1">
                              + Add First Item
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  )}
                </tbody>
                {quote.lineItems.length > 0 && (
                  <tfoot>
                    <tr className="border-t-2 border-slate-200 bg-slate-50">
                      <td className="px-4 py-3 font-semibold text-slate-700" colSpan={2}>Subtotal</td>
                      <td className="px-4 py-3 text-right font-mono font-bold text-slate-900">${quote.totalCost.toLocaleString()}</td>
                      {canEdit && <td />}
                    </tr>
                  </tfoot>
                )}
              </table>
            </div>
          </div>

          {/* Version history */}
          {versions?.versions?.length > 1 && (
            <div className="card">
              <div className="card-header">
                <div className="flex items-center gap-2">
                  <div className="w-7 h-7 rounded-lg bg-indigo-50 flex items-center justify-center">
                    <svg className="w-4 h-4 text-indigo-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}>
                      <path strokeLinecap="round" strokeLinejoin="round" d="M7.5 21L3 16.5m0 0L7.5 12M3 16.5h13.5m0-13.5L21 7.5m0 0L16.5 12M21 7.5H7.5" />
                    </svg>
                  </div>
                  <h2 className="font-semibold text-slate-800">Version History</h2>
                </div>
                <button
                  onClick={() => navigate(`/quotes/${qid}/compare`)}
                  className="btn-secondary text-xs"
                >
                  Full Compare →
                </button>
              </div>
              <div className="overflow-x-auto">
                <table className="data-table">
                  <thead>
                    <tr>
                      {['Version', 'Total Cost', 'Margin', 'Margin Level', 'Final Price', 'Status', ''].map(h => (
                        <th key={h}>{h}</th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {versions.versions.map((v: any) => (
                      <tr
                        key={v.id}
                        className={v.id === qid ? 'bg-blue-50/60' : 'cursor-pointer'}
                        onClick={() => v.id !== qid && navigate(`/quotes/${v.id}`)}
                      >
                        <td>
                          <span className="font-semibold text-slate-700">
                            V{v.versionNumber}
                            {v.isFinal && <span className="ml-1 text-purple-500">★</span>}
                            {v.id === qid && <span className="ml-2 text-xs text-blue-600 font-normal">(current)</span>}
                          </span>
                        </td>
                        <td className="font-mono">${v.totalCost.toLocaleString()}</td>
                        <td className={`font-semibold ${v.totalCost !== versions.versions[0]?.totalCost ? 'text-orange-500' : 'text-slate-700'}`}>
                          {v.marginPercent}%
                        </td>
                        <td className="text-slate-500 text-xs">{v.marginLevel}</td>
                        <td className="font-mono font-bold text-emerald-700">${v.finalPrice.toLocaleString()}</td>
                        <td>
                          <span className={`badge ${STATUS_META[v.status]?.badge ?? 'badge badge-draft'}`}>
                            {v.status}
                          </span>
                        </td>
                        <td>
                          {v.id !== qid && (
                            <span className="text-blue-500 text-xs font-medium">View →</span>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>

        {/* Right: sidebar */}
        <div className="space-y-5">
          {/* Pricing summary */}
          <div className="card">
            <div className="card-header">
              <h2 className="font-semibold text-slate-800">Pricing Summary</h2>
              <span className="text-xs text-slate-400">{quote.marginLevel}</span>
            </div>
            <div className="card-body">
              <PricingRing
                marginPercent={quote.marginPercent}
                totalCost={quote.totalCost}
                finalPrice={quote.finalPrice}
              />
              <p className="text-xs text-slate-400 mt-3 text-center">
                Formula: Cost ÷ (1 − Margin%)
              </p>
            </div>
          </div>

          {/* Actions */}
          <div className="card">
            <div className="card-header">
              <h2 className="font-semibold text-slate-800">Actions</h2>
            </div>
            <div className="card-body space-y-2">
              {/* Create Version */}
              {quote.status === 'Draft' && (
                <button
                  className="w-full btn-secondary"
                  onClick={() => versionMutation.mutate()}
                  disabled={versionMutation.isPending}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M15.75 17.25v3.375c0 .621-.504 1.125-1.125 1.125h-9.75a1.125 1.125 0 01-1.125-1.125V7.875c0-.621.504-1.125 1.125-1.125H6.75a9.06 9.06 0 011.5.124m7.5 10.376h3.375c.621 0 1.125-.504 1.125-1.125V11.25c0-4.46-3.243-8.161-7.5-8.876a9.06 9.06 0 00-1.5-.124H9.375c-.621 0-1.125.504-1.125 1.125v3.5m7.5 10.375H9.375a1.125 1.125 0 01-1.125-1.125v-9.25m12 6.625v-1.875a3.375 3.375 0 00-3.375-3.375h-1.5a1.125 1.125 0 01-1.125-1.125v-1.5a3.375 3.375 0 00-3.375-3.375H9.75" />
                  </svg>
                  {versionMutation.isPending ? 'Creating…' : 'Create New Version'}
                </button>
              )}

              {/* Mark Final */}
              {quote.status === 'Draft' && !quote.isFinal && (
                <button
                  className="w-full btn-secondary"
                  onClick={() => finalizeMutation.mutate()}
                  disabled={finalizeMutation.isPending}
                >
                  ★ Mark as Final Version
                </button>
              )}

              {/* Submit for Approval */}
              {quote.status === 'Draft' && quote.isFinal && quote.lineItems.length > 0 && (
                <button
                  className="w-full btn-primary"
                  onClick={() => submitMutation.mutate()}
                  disabled={submitMutation.isPending}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M6 12L3.269 3.126A59.768 59.768 0 0121.485 12 59.77 59.77 0 013.27 20.876L5.999 12zm0 0h7.5" />
                  </svg>
                  {submitMutation.isPending ? 'Submitting…' : 'Submit for Approval'}
                </button>
              )}

              {/* Approve / Reject (Manager) */}
              {isManager && quote.status === 'Submitted' && (
                <div className="space-y-2">
                  <button
                    className="w-full btn-success"
                    onClick={() => setShowApproval(v => !v)}
                  >
                    <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                      <path strokeLinecap="round" strokeLinejoin="round" d="M9 12.75L11.25 15 15 9.75M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
                    </svg>
                    Review & Decide
                  </button>
                  {showApproval && (
                    <div className="bg-slate-50 rounded-xl p-3 space-y-2 border border-slate-100 animate-slide-up">
                      <textarea
                        className="input resize-none"
                        rows={2}
                        placeholder="Notes (optional)…"
                        value={approvalNotes}
                        onChange={e => setApprovalNotes(e.target.value)}
                      />
                      <div className="flex gap-2">
                        <button
                          className="flex-1 btn-success text-xs py-2"
                          onClick={() => approveMutation.mutate('Approve')}
                          disabled={approveMutation.isPending}
                        >
                          ✓ Approve
                        </button>
                        <button
                          className="flex-1 btn-danger text-xs py-2"
                          onClick={() => approveMutation.mutate('Reject')}
                          disabled={approveMutation.isPending}
                        >
                          ✕ Reject
                        </button>
                      </div>
                    </div>
                  )}
                </div>
              )}

              {/* Export */}
              {(quote.status === 'Approved' || quote.status === 'Finalized') && (
                <button className="w-full btn-primary bg-violet-600 hover:bg-violet-700" onClick={handleExport}>
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M3 16.5v2.25A2.25 2.25 0 005.25 21h13.5A2.25 2.25 0 0021 18.75V16.5M16.5 12L12 16.5m0 0L7.5 12m4.5 4.5V3" />
                  </svg>
                  Export to Excel
                </button>
              )}

              {/* Approval info */}
              {quote.approvedByName && (
                <div className="text-xs text-slate-500 pt-2 border-t border-slate-100 space-y-1">
                  <p>
                    <span className={`font-semibold ${quote.status === 'Approved' ? 'text-emerald-600' : 'text-red-500'}`}>
                      {quote.status}
                    </span>{' '}
                    by <strong>{quote.approvedByName}</strong>
                  </p>
                  {quote.approvalNotes && (
                    <p className="italic text-slate-400">"{quote.approvalNotes}"</p>
                  )}
                </div>
              )}
            </div>
          </div>

          {/* Quote meta */}
          <div className="card">
            <div className="card-body space-y-2 text-xs text-slate-500">
              <div className="flex justify-between">
                <span className="text-slate-400">Created by</span>
                <span className="font-medium text-slate-700">{quote.createdByName}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-400">Quote date</span>
                <span className="font-medium text-slate-700">{quote.quoteDate?.split('T')[0]}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-400">Created at</span>
                <span className="font-medium text-slate-700">{new Date(quote.createdAt).toLocaleDateString()}</span>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
