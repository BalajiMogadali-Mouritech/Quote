// src/pages/MarginsPage.tsx
import React, { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import toast from 'react-hot-toast';
import { marginApi } from '../services/api';

export default function MarginsPage() {
  const qc = useQueryClient();
  const [form, setForm] = useState({ level: 'Global', groupId: '', userId: '', marginPercent: '' });

  const { data: margins = [] } = useQuery({
    queryKey: ['margins'],
    queryFn: () => marginApi.getAll().then(r => r.data),
  });

  const upsertMutation = useMutation({
    mutationFn: (data: any) => marginApi.upsert(data),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['margins'] }); toast.success('Margin saved'); setForm({ level: 'Global', groupId: '', userId: '', marginPercent: '' }); },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => marginApi.delete(id),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['margins'] }); toast.success('Deleted'); },
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!form.marginPercent) return toast.error('Margin % is required');
    const pct = parseFloat(form.marginPercent);
    if (pct < 0 || pct >= 100) return toast.error('Margin must be between 0 and 99.99');
    upsertMutation.mutate({
      level: form.level,
      groupId: form.level === 'Group' ? form.groupId || null : null,
      userId: form.level === 'Individual' ? (parseInt(form.userId) || null) : null,
      marginPercent: pct,
    });
  };

  const levelColors: Record<string, string> = {
    Global: 'bg-red-100 text-red-700',
    Group: 'bg-blue-100 text-blue-700',
    Individual: 'bg-green-100 text-green-700',
  };

  return (
    <div className="p-6 max-w-3xl">
      <div className="mb-6">
        <h1 className="text-2xl font-bold text-gray-900">Margin Configuration</h1>
        <p className="text-gray-500 text-sm">
          Hierarchy: <strong>Individual</strong> &gt; <strong>Group</strong> &gt; <strong>Global</strong>
        </p>
      </div>

      <div className="bg-blue-50 border border-blue-200 rounded-xl p-4 mb-6 text-sm text-blue-800" role="note" aria-label="Margin configuration logic">
        <strong>Margin Logic:</strong> If an individual margin exists → apply it. Else if a group margin exists → apply it. Otherwise → apply the global margin.
        <br />
        <strong>Formula:</strong> Final Price = Total Cost ÷ (1 − Margin%)
      </div>

      {/* Form */}
      <div className="bg-white rounded-xl border border-gray-100 shadow-sm p-5 mb-5">
        <h2 className="font-semibold mb-4">Add / Update Margin</h2>
        <form onSubmit={handleSubmit} className="grid grid-cols-2 gap-3" aria-label="Margin configuration form">
          <div>
            <label htmlFor="margin-level" className="label">Level</label>
            <select id="margin-level" className="input" value={form.level} onChange={e => setForm(p => ({ ...p, level: e.target.value }))}>
              <option>Global</option>
              <option>Group</option>
              <option>Individual</option>
            </select>
          </div>
          <div>
            <label htmlFor="margin-percent" className="label">Margin %</label>
            <input id="margin-percent" type="number" step="0.01" min="0" max="99.99" className="input"
              placeholder="e.g. 25" value={form.marginPercent}
              onChange={e => setForm(p => ({ ...p, marginPercent: e.target.value }))} required />
          </div>
          {form.level === 'Group' && (
            <div className="col-span-2">
              <label htmlFor="margin-group" className="label">Group ID</label>
              <input id="margin-group" className="input" placeholder="e.g. GRP-001" value={form.groupId}
                onChange={e => setForm(p => ({ ...p, groupId: e.target.value }))} />
            </div>
          )}
          {form.level === 'Individual' && (
            <div className="col-span-2">
              <label htmlFor="margin-user" className="label">User ID</label>
              <input id="margin-user" type="number" className="input" placeholder="User ID" value={form.userId}
                onChange={e => setForm(p => ({ ...p, userId: e.target.value }))} />
            </div>
          )}
          <div className="col-span-2">
            <button type="submit" className="btn-primary" disabled={upsertMutation.isPending}>
              Save Margin
            </button>
          </div>
        </form>
      </div>

      {/* Margin list */}
      <div className="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
        <table className="w-full text-sm" aria-label="Configured margins list">
          <thead className="bg-gray-50 border-b">
            <tr>
              {['Level', 'Group ID', 'User ID', 'Margin %', ''].map(h => (
                <th key={h} className="text-left px-4 py-3 text-gray-600 font-medium text-xs uppercase tracking-wide">{h}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {margins.map((m: any) => (
              <tr key={m.id} className="border-t hover:bg-gray-50">
                <td className="px-4 py-3">
                  <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${levelColors[m.level]}`}>{m.level}</span>
                </td>
                <td className="px-4 py-3 text-gray-600">{m.groupId || '—'}</td>
                <td className="px-4 py-3 text-gray-600">{m.userId || '—'}</td>
                <td className="px-4 py-3 font-bold text-blue-700">{m.marginPercent}%</td>
                <td className="px-4 py-3">
                  <button onClick={() => deleteMutation.mutate(m.id)} className="text-red-500 hover:text-red-700 text-xs">Delete</button>
                </td>
              </tr>
            ))}
            {margins.length === 0 && (
              <tr><td colSpan={5} className="px-4 py-8 text-center text-gray-400">No margin configs yet</td></tr>
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}
