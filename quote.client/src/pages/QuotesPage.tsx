// src/pages/QuotesPage.tsx
import React, { useState, useMemo } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { quotesApi } from '../services/api';
import { useAuth } from '../context/AuthContext';
import CreateQuoteModal from '../components/quotes/CreateQuoteModal';

// ── Status config ─────────────────────────────────────────────────────────────
const STATUS_META: Record<string, { badge: string; dot: string }> = {
  Draft:      { badge: 'badge badge-draft',      dot: 'bg-slate-400' },
  Submitted:  { badge: 'badge badge-submitted',  dot: 'bg-amber-500' },
  Approved:   { badge: 'badge badge-approved',   dot: 'bg-emerald-500' },
  Rejected:   { badge: 'badge badge-rejected',   dot: 'bg-red-500' },
  Finalized:  { badge: 'badge badge-finalized',  dot: 'bg-blue-500' },
};

function StatusBadge({ status }: { status: string }) {
  const meta = STATUS_META[status] ?? { badge: 'badge badge-draft', dot: 'bg-slate-400' };
  const statusLabels: Record<string, string> = {
    Draft: '✏ Draft',
    Submitted: '⏳ Submitted',
    Approved: '✓ Approved',
    Rejected: '✗ Rejected',
    Finalized: '■ Finalized',
  };
  return (
    <span className={meta.badge} role="status">
      <span className={`w-1.5 h-1.5 rounded-full ${meta.dot}`} aria-hidden="true" />
      <span aria-label={`Status: ${status}`}>{statusLabels[status] ?? status}</span>
    </span>
  );
}

const ALL_STATUSES = ['Draft', 'Submitted', 'Approved', 'Rejected', 'Finalized'];

// ── Skeleton row ──────────────────────────────────────────────────────────────
function SkeletonRow() {
  return (
    <tr className="border-b border-slate-50">
      {[...Array(9)].map((_, i) => (
        <td key={i} className="px-4 py-4">
          <div className="h-3 bg-slate-100 rounded animate-pulse" style={{ width: `${40 + Math.random() * 40}%` }} />
        </td>
      ))}
    </tr>
  );
}

// ── Component ─────────────────────────────────────────────────────────────────
export default function QuotesPage() {
  const navigate = useNavigate();
  const { user } = useAuth();
  const [showCreate, setShowCreate] = useState(false);
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');
  const [sortField, setSortField] = useState<string>('');
  const [sortDir, setSortDir] = useState<'asc' | 'desc'>('desc');

  const { data: quotes = [], isLoading } = useQuery({
    queryKey: ['quotes'],
    queryFn: () => quotesApi.getAll().then(r => r.data),
  });

  const toggleSort = (field: string) => {
    if (sortField === field) setSortDir(d => d === 'asc' ? 'desc' : 'asc');
    else { setSortField(field); setSortDir('desc'); }
  };

  const filtered = useMemo(() => {
    let list = (quotes as any[]).filter((q: any) => {
      const matchStatus = !statusFilter || q.status === statusFilter;
      const matchSearch = !search ||
        q.quoteName.toLowerCase().includes(search.toLowerCase()) ||
        q.quoteId.toLowerCase().includes(search.toLowerCase()) ||
        q.customerName.toLowerCase().includes(search.toLowerCase());
      return matchStatus && matchSearch;
    });

    if (sortField) {
      list = [...list].sort((a: any, b: any) => {
        let va = a[sortField], vb = b[sortField];
        if (typeof va === 'string') va = va.toLowerCase();
        if (typeof vb === 'string') vb = vb.toLowerCase();
        if (va < vb) return sortDir === 'asc' ? -1 : 1;
        if (va > vb) return sortDir === 'asc' ? 1 : -1;
        return 0;
      });
    }
    return list;
  }, [quotes, statusFilter, search, sortField, sortDir]);

  const countByStatus = useMemo(() =>
    (quotes as any[]).reduce((acc: Record<string, number>, q: any) => {
      acc[q.status] = (acc[q.status] || 0) + 1;
      return acc;
    }, {}),
    [quotes]
  );

  const SortIcon = ({ field }: { field: string }) => {
    if (sortField !== field) return <span className="text-slate-300 ml-1">↕</span>;
    return <span className="text-blue-500 ml-1">{sortDir === 'asc' ? '↑' : '↓'}</span>;
  };

  const SortableTh = ({ field, children }: { field: string; children: React.ReactNode }) => (
    <th
      className="text-left px-4 py-3 text-xs font-semibold text-slate-500 uppercase tracking-wide whitespace-nowrap cursor-pointer select-none hover:text-slate-700 transition-colors"
      onClick={() => toggleSort(field)}
    >
      {children}
      <SortIcon field={field} />
    </th>
  );

  return (
    <div className="p-6 space-y-5 max-w-[1400px] mx-auto animate-fade-in">
      {/* ── Page header ── */}
      <div className="page-header">
        <div>
          <h1 className="page-title">Quotes</h1>
          <p className="page-subtitle">{quotes.length} total · {filtered.length} shown</p>
        </div>
        <button onClick={() => setShowCreate(true)} className="btn-primary">
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
            <path strokeLinecap="round" strokeLinejoin="round" d="M12 4.5v15m7.5-7.5h-15" />
          </svg>
          Create Quote
        </button>
      </div>

      {/* ── Status quick filter pills ── */}
      <div className="flex items-center gap-2 flex-wrap">
        <button
          onClick={() => setStatusFilter('')}
          className={`px-3 py-1.5 rounded-xl text-xs font-semibold transition-all ${
            !statusFilter
              ? 'bg-slate-900 text-white shadow-sm'
              : 'bg-white text-slate-600 border border-slate-200 hover:border-slate-300'
          }`}
        >
          All ({quotes.length})
        </button>
        {ALL_STATUSES.map(s => (
          <button
            key={s}
            onClick={() => setStatusFilter(statusFilter === s ? '' : s)}
            className={`px-3 py-1.5 rounded-xl text-xs font-semibold transition-all ${
              statusFilter === s
                ? 'bg-slate-900 text-white shadow-sm'
                : 'bg-white text-slate-600 border border-slate-200 hover:border-slate-300'
            }`}
          >
            {s} ({countByStatus[s] || 0})
          </button>
        ))}
      </div>

      {/* ── Search ── */}
      <div className="relative max-w-sm">
        <svg className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2} aria-hidden="true">
          <path strokeLinecap="round" strokeLinejoin="round" d="M21 21l-5.197-5.197m0 0A7.5 7.5 0 105.196 15.803 7.5 7.5 0 0016.803 15.803z" />
        </svg>
        <input
          className="input pl-9"
          placeholder="Search by name, ID, or customer…"
          value={search}
          onChange={e => setSearch(e.target.value)}
          aria-label="Search quotes by name, ID, or customer"
        />
        {search && (
          <button
            onClick={() => setSearch('')}
            className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600"
            aria-label="Clear search"
          >
            ✕
          </button>
        )}
      </div>

      {/* ── Table ── */}
      <div className="card overflow-hidden">
        <div className="overflow-x-auto">
          <table className="data-table">
            <thead>
              <tr>
                <SortableTh field="quoteId">Quote ID</SortableTh>
                <SortableTh field="quoteName">Name</SortableTh>
                <SortableTh field="customerName">Customer</SortableTh>
                <th className="text-left px-4 py-3 text-xs font-semibold text-slate-500 uppercase tracking-wide">Version</th>
                <SortableTh field="totalCost">Total Cost</SortableTh>
                <SortableTh field="marginPercent">Margin</SortableTh>
                <SortableTh field="finalPrice">Final Price</SortableTh>
                <SortableTh field="status">Status</SortableTh>
                <SortableTh field="createdByName">Created By</SortableTh>
              </tr>
            </thead>
            <tbody>
              {isLoading ? (
                <>
                  {[...Array(6)].map((_, i) => <SkeletonRow key={i} />)}
                </>
              ) : filtered.length === 0 ? (
                <tr>
                  <td colSpan={9} className="px-4 py-16 text-center">
                    <div className="flex flex-col items-center gap-3">
                      <div className="w-14 h-14 bg-slate-100 rounded-2xl flex items-center justify-center">
                        <svg className="w-6 h-6 text-slate-400" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.5}>
                          <path strokeLinecap="round" strokeLinejoin="round" d="M21 21l-5.197-5.197m0 0A7.5 7.5 0 105.196 15.803 7.5 7.5 0 0016.803 15.803z" />
                        </svg>
                      </div>
                      <p className="text-slate-600 font-semibold">No quotes found</p>
                      <p className="text-slate-400 text-sm">
                        {search || statusFilter ? 'Try adjusting your filters' : 'Create your first quote to get started'}
                      </p>
                      {(search || statusFilter) && (
                        <button
                          onClick={() => { setSearch(''); setStatusFilter(''); }}
                          className="btn-secondary text-xs"
                        >
                          Clear filters
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ) : (
                filtered.map((q: any) => (
                  <tr
                    key={q.id}
                    className="cursor-pointer"
                    onClick={() => navigate(`/quotes/${q.id}`)}
                    onKeyDown={e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); navigate(`/quotes/${q.id}`); }}}
                    tabIndex={0}
                    role="link"
                    aria-label={`Quote ${q.quoteId}: ${q.quoteName} for ${q.customerName}, status ${q.status}, final price $${q.finalPrice?.toLocaleString()}`}
                  >
                    <td className="font-mono text-blue-600 text-xs font-semibold">{q.quoteId}</td>
                    <td>
                      <p className="font-medium text-slate-800">{q.quoteName}</p>
                    </td>
                    <td className="text-slate-600">{q.customerName}</td>
                    <td>
                      <span className="flex items-center gap-1 text-slate-600">
                        V{q.versionNumber}
                        {q.isFinal && <span className="text-purple-500 text-xs">★</span>}
                      </span>
                    </td>
                    <td className="font-mono text-slate-700">${q.totalCost.toLocaleString()}</td>
                    <td>
                      <span className="inline-flex items-center gap-1 text-slate-600">
                        <span className="font-medium">{q.marginPercent}%</span>
                        <span className="text-xs text-slate-400">({q.marginLevel})</span>
                      </span>
                    </td>
                    <td className="font-mono font-semibold text-emerald-700">${q.finalPrice.toLocaleString()}</td>
                    <td><StatusBadge status={q.status} /></td>
                    <td className="text-slate-500 text-xs">{q.createdByName}</td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {/* Table footer */}
        {!isLoading && filtered.length > 0 && (
          <div className="px-4 py-3 border-t border-slate-100 flex items-center justify-between">
            <p className="text-xs text-slate-400">
              Showing {filtered.length} of {quotes.length} quotes
            </p>
            <p className="text-xs text-slate-400">
              Total value:{' '}
              <span className="font-semibold text-slate-600">
                ${filtered.reduce((s: number, q: any) => s + (q.finalPrice || 0), 0).toLocaleString()}
              </span>
            </p>
          </div>
        )}
      </div>

      {showCreate && (
        <CreateQuoteModal
          onClose={() => setShowCreate(false)}
          onCreated={(id) => { setShowCreate(false); navigate(`/quotes/${id}`); }}
        />
      )}
    </div>
  );
}
