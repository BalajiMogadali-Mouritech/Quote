// src/pages/VersionComparePage.tsx
import React, { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import toast from 'react-hot-toast';
import { quotesApi } from '../services/api';
import { useAuth } from '../context/AuthContext';

const STATUS_COLORS: Record<string, string> = {
  Draft:     'bg-gray-100 text-gray-600',
  Submitted: 'bg-yellow-100 text-yellow-700',
  Approved:  'bg-green-100 text-green-700',
  Rejected:  'bg-red-100 text-red-700',
  Finalized: 'bg-blue-100 text-blue-700',
};

const MARGIN_LEVEL_COLORS: Record<string, string> = {
  Global:     'bg-red-50 text-red-600',
  Group:      'bg-blue-50 text-blue-600',
  Individual: 'bg-green-50 text-green-700',
};

type Version = {
  id: number;
  quoteId: string;
  versionNumber: number;
  totalCost: number;
  marginPercent: number;
  marginLevel: string;
  finalPrice: number;
  isFinal: boolean;
  status: string;
};

function DiffCell({
  value,
  baseline,
  format = 'currency',
}: {
  value: number;
  baseline: number;
  format?: 'currency' | 'percent';
}) {
  const diff = value - baseline;
  const fmt = (n: number) =>
    format === 'currency'
      ? `$${n.toLocaleString('en-AU', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`
      : `${n.toFixed(1)}%`;

  if (diff === 0 || baseline === 0) {
    return (
      <span className="font-mono font-semibold text-gray-700">{fmt(value)}</span>
    );
  }

  const isUp = diff > 0;
  return (
    <div>
      <span className={`font-mono font-semibold ${isUp ? 'text-green-600' : 'text-red-600'}`}>
        {fmt(value)}
      </span>
      <span
        className={`ml-2 text-xs font-semibold px-1.5 py-0.5 rounded ${
          isUp ? 'bg-green-50 text-green-600' : 'bg-red-50 text-red-600'
        }`}
      >
        {isUp ? '▲' : '▼'}{' '}
        {format === 'currency'
          ? `$${Math.abs(diff).toLocaleString('en-AU', { minimumFractionDigits: 0, maximumFractionDigits: 0 })}`
          : `${Math.abs(diff).toFixed(1)}%`}
      </span>
    </div>
  );
}

export default function VersionComparePage() {
  const { id } = useParams<{ id: string }>();
  const qid = Number(id);
  const navigate = useNavigate();
  const qc = useQueryClient();
  const { isManager } = useAuth();

  const [selectedForFinal, setSelectedForFinal] = useState<number | null>(null);
  const [approvalNotes, setApprovalNotes] = useState('');
  const [showApprovalFor, setShowApprovalFor] = useState<number | null>(null);

  // Load the versions list
  const { data: versionsData, isLoading } = useQuery({
    queryKey: ['versions', qid],
    queryFn: () => quotesApi.getVersions(qid).then((r) => r.data),
  });

  const versions: Version[] = versionsData?.versions ?? [];
  const baseline = versions[0]; // V1 is baseline for diffs

  // Load full detail for each version so we can show line items
  const versionDetails = useQuery({
    queryKey: ['version-details', versions.map((v) => v.id)],
    queryFn: () =>
      Promise.all(versions.map((v) => quotesApi.getById(v.id).then((r) => r.data))),
    enabled: versions.length > 0,
  });

  const invalidate = () => {
    qc.invalidateQueries({ queryKey: ['versions', qid] });
    qc.invalidateQueries({ queryKey: ['quotes'] });
  };

  const finalizeMutation = useMutation({
    mutationFn: (vId: number) => quotesApi.finalize(vId),
    onSuccess: (_, vId) => {
      invalidate();
      qc.invalidateQueries({ queryKey: ['version-details'] });
      toast.success(`V${versions.find((v) => v.id === vId)?.versionNumber} marked as Final`);
      setSelectedForFinal(null);
    },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const submitMutation = useMutation({
    mutationFn: (vId: number) => quotesApi.submit(vId),
    onSuccess: () => { invalidate(); toast.success('Submitted for approval'); },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const approveMutation = useMutation({
    mutationFn: ({ vId, action }: { vId: number; action: string }) =>
      quotesApi.approve(vId, { action, notes: approvalNotes }),
    onSuccess: (_, { action }) => {
      invalidate();
      toast.success(`Quote ${action}d`);
      setShowApprovalFor(null);
      setApprovalNotes('');
    },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const handleExport = async (v: Version) => {
    try {
      const res = await quotesApi.exportExcel(v.id);
      const url = URL.createObjectURL(new Blob([res.data]));
      const a = document.createElement('a');
      a.href = url;
      a.download = `${v.quoteId}-V${v.versionNumber}.xlsx`;
      a.click();
      toast.success('Export downloaded');
    } catch {
      toast.error('Export failed');
    }
  };

  if (isLoading) {
    return (
      <div className="flex items-center justify-center h-64" role="status" aria-busy="true">
        <div className="text-gray-400 text-sm">Loading versions…</div>
      </div>
    );
  }

  if (!versions.length) {
    return (
      <div className="p-6">
        <p className="text-gray-500">No versions found.</p>
      </div>
    );
  }

  const quoteName = versionDetails.data?.[0]?.quoteName ?? '—';
  const customerName = versionDetails.data?.[0]?.customer?.name ?? '—';
  const finalVersion = versions.find((v) => v.isFinal);

  return (
    <div className="p-6 max-w-7xl mx-auto">
      {/* Header */}
      <div className="mb-6">
        <button
          onClick={() => navigate(`/quotes/${qid}`)}
          className="text-sm text-blue-600 hover:underline mb-2 inline-flex items-center gap-1"
          aria-label="Back to quote detail"
        >
          ← Back to Quote
        </button>
        <div className="flex items-start justify-between">
          <div>
            <h1 className="text-2xl font-bold text-gray-900">{quoteName}</h1>
            <p className="text-gray-500 text-sm mt-0.5">
              Customer: <span className="font-medium text-gray-700">{customerName}</span>
              &nbsp;·&nbsp;
              <span className="font-medium text-gray-700">{versions.length} versions</span>
            </p>
          </div>
          {finalVersion && (
            <div className="flex items-center gap-2">
              <span className="text-xs text-gray-500">Final:</span>
              <span className="px-3 py-1 rounded-full text-sm font-semibold bg-purple-100 text-purple-700">
                ★ V{finalVersion.versionNumber}
              </span>
              <span className={`px-3 py-1 rounded-full text-sm font-medium ${STATUS_COLORS[finalVersion.status]}`}>
                {finalVersion.status}
              </span>
            </div>
          )}
        </div>
      </div>

      {/* Summary comparison table */}
      <div className="bg-white border border-gray-200 rounded-xl shadow-sm overflow-hidden mb-6">
        <div className="px-5 py-3 border-b border-gray-100 flex items-center justify-between">
          <h2 className="font-semibold text-gray-800 text-base">Side-by-Side Comparison</h2>
          <p className="text-xs text-gray-400">▲▼ differences relative to V1 (baseline)</p>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full text-sm" aria-label="Version comparison table">
            <thead className="bg-gray-50">
              <tr>
                <th className="text-left px-5 py-3 text-xs font-semibold text-gray-500 uppercase tracking-wide w-44">Metric</th>
                {versions.map((v) => (
                  <th
                    key={v.id}
                    className={`text-center px-4 py-3 text-xs font-semibold uppercase tracking-wide ${
                      v.id === qid ? 'bg-blue-50 text-blue-700' : 'text-gray-500'
                    }`}
                  >
                    <div className="flex flex-col items-center gap-1">
                      <span>
                        V{v.versionNumber}
                        {v.isFinal && <span className="ml-1 text-purple-500">★</span>}
                      </span>
                      <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${STATUS_COLORS[v.status]}`}>
                        {v.status}
                      </span>
                    </div>
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {/* Total Cost */}
              <tr className="border-t border-gray-100">
                <td className="px-5 py-3 text-gray-500 font-medium text-xs uppercase tracking-wide">Total Cost</td>
                {versions.map((v, i) => (
                  <td key={v.id} className={`px-4 py-3 text-center ${v.id === qid ? 'bg-blue-50' : ''}`}>
                    {i === 0 ? (
                      <span className="font-mono font-semibold text-gray-700">
                        ${v.totalCost.toLocaleString('en-AU', { minimumFractionDigits: 2 })}
                      </span>
                    ) : (
                      <DiffCell value={v.totalCost} baseline={baseline.totalCost} format="currency" />
                    )}
                  </td>
                ))}
              </tr>

              {/* Margin % */}
              <tr className="border-t border-gray-100 bg-gray-50/50">
                <td className="px-5 py-3 text-gray-500 font-medium text-xs uppercase tracking-wide">Margin %</td>
                {versions.map((v, i) => (
                  <td key={v.id} className={`px-4 py-3 text-center ${v.id === qid ? 'bg-blue-50' : ''}`}>
                    {i === 0 ? (
                      <span className="font-semibold text-blue-600">{v.marginPercent}%</span>
                    ) : (
                      <DiffCell value={v.marginPercent} baseline={baseline.marginPercent} format="percent" />
                    )}
                  </td>
                ))}
              </tr>

              {/* Margin Level */}
              <tr className="border-t border-gray-100">
                <td className="px-5 py-3 text-gray-500 font-medium text-xs uppercase tracking-wide">Margin Level</td>
                {versions.map((v) => (
                  <td key={v.id} className={`px-4 py-3 text-center ${v.id === qid ? 'bg-blue-50' : ''}`}>
                    <span className={`px-2 py-0.5 rounded text-xs font-semibold ${MARGIN_LEVEL_COLORS[v.marginLevel] ?? 'bg-gray-100 text-gray-600'}`}>
                      {v.marginLevel}
                    </span>
                  </td>
                ))}
              </tr>

              {/* Final Price — highlighted row */}
              <tr className="border-t-2 border-gray-200 bg-green-50/40">
                <td className="px-5 py-4 font-bold text-gray-800 text-sm">Final Price</td>
                {versions.map((v, i) => (
                  <td key={v.id} className={`px-4 py-4 text-center ${v.id === qid ? 'bg-blue-50' : ''}`}>
                    {i === 0 ? (
                      <span className="font-mono font-bold text-lg text-green-700">
                        ${v.finalPrice.toLocaleString('en-AU', { minimumFractionDigits: 2 })}
                      </span>
                    ) : (
                      <DiffCell value={v.finalPrice} baseline={baseline.finalPrice} format="currency" />
                    )}
                  </td>
                ))}
              </tr>

              {/* Is Final */}
              <tr className="border-t border-gray-100 bg-gray-50/50">
                <td className="px-5 py-3 text-gray-500 font-medium text-xs uppercase tracking-wide">Final Version</td>
                {versions.map((v) => (
                  <td key={v.id} className={`px-4 py-3 text-center ${v.id === qid ? 'bg-blue-50' : ''}`}>
                    {v.isFinal ? (
                      <span className="text-purple-600 font-bold text-base">★ Yes</span>
                    ) : (
                      <span className="text-gray-300">—</span>
                    )}
                  </td>
                ))}
              </tr>

              {/* Actions row */}
              <tr className="border-t border-gray-200">
                <td className="px-5 py-3 text-gray-500 font-medium text-xs uppercase tracking-wide">Actions</td>
                {versions.map((v) => (
                  <td key={v.id} className={`px-4 py-3 text-center align-top ${v.id === qid ? 'bg-blue-50' : ''}`}>
                    <div className="flex flex-col gap-2 items-center">

                      {/* View detail */}
                      <button
                        onClick={() => navigate(`/quotes/${v.id}`)}
                        className="text-blue-600 hover:text-blue-800 text-xs font-semibold hover:underline"
                      >
                        View Detail →
                      </button>

                      {/* Mark as Final */}
                      {v.status === 'Draft' && !v.isFinal && (
                        <button
                          onClick={() => setSelectedForFinal(v.id)}
                          className="w-full text-xs bg-purple-100 text-purple-700 hover:bg-purple-200 font-semibold px-2 py-1 rounded-md transition"
                        >
                          ★ Set as Final
                        </button>
                      )}

                      {/* Confirm set final */}
                      {selectedForFinal === v.id && (
                        <div className="bg-purple-50 border border-purple-200 rounded-lg p-2 text-xs w-full">
                          <p className="text-purple-700 font-semibold mb-1.5">Confirm as Final?</p>
                          <div className="flex gap-1">
                            <button
                              onClick={() => finalizeMutation.mutate(v.id)}
                              disabled={finalizeMutation.isPending}
                              className="flex-1 bg-purple-600 text-white rounded px-2 py-1 font-semibold hover:bg-purple-700 disabled:opacity-50"
                            >
                              Yes
                            </button>
                            <button
                              onClick={() => setSelectedForFinal(null)}
                              className="flex-1 bg-gray-100 text-gray-600 rounded px-2 py-1 font-semibold hover:bg-gray-200"
                            >
                              No
                            </button>
                          </div>
                        </div>
                      )}

                      {/* Submit for approval */}
                      {v.status === 'Draft' && v.isFinal && (
                        <button
                          onClick={() => submitMutation.mutate(v.id)}
                          disabled={submitMutation.isPending}
                          className="w-full text-xs bg-blue-600 text-white hover:bg-blue-700 font-semibold px-2 py-1 rounded-md transition disabled:opacity-50"
                        >
                          📤 Submit
                        </button>
                      )}

                      {/* Approve / Reject (Manager only, Submitted) */}
                      {isManager && v.status === 'Submitted' && (
                        <>
                          <button
                            onClick={() => setShowApprovalFor(showApprovalFor === v.id ? null : v.id)}
                            className="w-full text-xs bg-green-600 text-white hover:bg-green-700 font-semibold px-2 py-1 rounded-md transition"
                          >
                            ✓ Approve / Reject
                          </button>
                          {showApprovalFor === v.id && (
                            <div className="bg-gray-50 border border-gray-200 rounded-lg p-2 w-full">
                              <textarea
                                rows={2}
                                placeholder="Notes (optional)"
                                className="w-full border border-gray-300 rounded px-2 py-1 text-xs mb-1.5 focus:outline-none focus:ring-1 focus:ring-blue-400"
                                value={approvalNotes}
                                onChange={(e) => setApprovalNotes(e.target.value)}
                              />
                              <div className="flex gap-1">
                                <button
                                  onClick={() => approveMutation.mutate({ vId: v.id, action: 'Approve' })}
                                  className="flex-1 bg-green-600 text-white rounded px-2 py-1 text-xs font-semibold hover:bg-green-700"
                                >
                                  Approve
                                </button>
                                <button
                                  onClick={() => approveMutation.mutate({ vId: v.id, action: 'Reject' })}
                                  className="flex-1 bg-red-600 text-white rounded px-2 py-1 text-xs font-semibold hover:bg-red-700"
                                >
                                  Reject
                                </button>
                              </div>
                            </div>
                          )}
                        </>
                      )}

                      {/* Export (Approved only) */}
                      {(v.status === 'Approved' || v.status === 'Finalized') && (
                        <button
                          onClick={() => handleExport(v)}
                          className="w-full text-xs bg-purple-600 text-white hover:bg-purple-700 font-semibold px-2 py-1 rounded-md transition"
                        >
                          📥 Export Excel
                        </button>
                      )}
                    </div>
                  </td>
                ))}
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      {/* Per-version line item breakdown */}
      <div>
        <h2 className="font-semibold text-gray-800 text-base mb-3">Cost Component Breakdown per Version</h2>
        <div className="grid gap-4" style={{ gridTemplateColumns: `repeat(${Math.min(versions.length, 3)}, 1fr)` }}>
          {(versionDetails.data ?? []).map((detail: any, i: number) => {
            const v = versions[i];
            if (!detail || !v) return null;
            return (
              <div
                key={v.id}
                className={`bg-white border rounded-xl shadow-sm overflow-hidden ${
                  v.id === qid ? 'border-blue-300 ring-1 ring-blue-200' : 'border-gray-200'
                }`}
              >
                <div className={`px-4 py-3 border-b flex items-center justify-between ${v.id === qid ? 'bg-blue-50 border-blue-200' : 'bg-gray-50 border-gray-100'}`}>
                  <div className="flex items-center gap-2">
                    <span className="font-bold text-gray-900">V{v.versionNumber}</span>
                    {v.isFinal && <span className="text-purple-500 text-sm font-bold">★ Final</span>}
                    {v.id === qid && <span className="text-blue-500 text-xs font-semibold">(current)</span>}
                  </div>
                  <span className={`px-2 py-0.5 rounded-full text-xs font-semibold ${STATUS_COLORS[v.status]}`}>
                    {v.status}
                  </span>
                </div>
                <table className="w-full text-xs">
                  <thead>
                    <tr className="border-b border-gray-100">
                      <th className="text-left px-4 py-2 text-gray-400 font-medium">Type</th>
                      <th className="text-left px-4 py-2 text-gray-400 font-medium">Description</th>
                      <th className="text-right px-4 py-2 text-gray-400 font-medium">Cost</th>
                    </tr>
                  </thead>
                  <tbody>
                    {detail.lineItems?.map((li: any) => (
                      <tr key={li.id} className="border-b border-gray-50 hover:bg-gray-50">
                        <td className="px-4 py-2">
                          <span className={`px-1.5 py-0.5 rounded text-xs font-medium ${li.componentType === 'Equipment' ? 'bg-blue-100 text-blue-700' : 'bg-orange-100 text-orange-700'}`}>
                            {li.componentType}
                          </span>
                        </td>
                        <td className="px-4 py-2 text-gray-700">{li.description}</td>
                        <td className="px-4 py-2 text-right font-mono text-gray-800">${li.cost.toLocaleString()}</td>
                      </tr>
                    ))}
                    {!detail.lineItems?.length && (
                      <tr><td colSpan={3} className="px-4 py-4 text-center text-gray-300">No items</td></tr>
                    )}
                  </tbody>
                  <tfoot>
                    <tr className="border-t border-gray-200 bg-gray-50">
                      <td colSpan={2} className="px-4 py-2 text-right font-semibold text-gray-600 text-xs">Total Cost</td>
                      <td className="px-4 py-2 text-right font-mono font-bold text-gray-800">${v.totalCost.toLocaleString()}</td>
                    </tr>
                    <tr className="bg-gray-50">
                      <td colSpan={2} className="px-4 py-2 text-right text-gray-500 text-xs">
                        Margin <span className={`ml-1 px-1.5 py-0.5 rounded font-semibold ${MARGIN_LEVEL_COLORS[v.marginLevel] ?? ''}`}>{v.marginLevel}</span>
                      </td>
                      <td className="px-4 py-2 text-right font-semibold text-blue-600">{v.marginPercent}%</td>
                    </tr>
                    <tr className="bg-green-50 border-t border-green-100">
                      <td colSpan={2} className="px-4 py-2.5 text-right font-bold text-gray-800">Final Price</td>
                      <td className="px-4 py-2.5 text-right font-mono font-bold text-green-700 text-sm">${v.finalPrice.toLocaleString()}</td>
                    </tr>
                  </tfoot>
                </table>
              </div>
            );
          })}
        </div>
      </div>
    </div>
  );
}
