// src/pages/ComponentsPage.tsx
import React, { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import toast from 'react-hot-toast';
import { componentsApi } from '../services/api';
import { useAuth } from '../context/AuthContext';

export default function ComponentsPage() {
  const qc = useQueryClient();
  const { canManageProducts } = useAuth();
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<any>(null);
  const [form, setForm] = useState({ componentType: 'Equipment', name: '', description: '', defaultCost: '', isActive: true });

  const { data: components = [], isLoading } = useQuery({
    queryKey: ['mastercomponents'],
    queryFn: () => componentsApi.getAll().then(r => r.data),
  });

  const createMutation = useMutation({
    mutationFn: (data: any) => componentsApi.create(data),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['mastercomponents'] }); toast.success('Component created'); setShowForm(false); resetForm(); },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, data }: { id: number; data: any }) => componentsApi.update(id, data),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['mastercomponents'] }); toast.success('Updated'); setEditing(null); resetForm(); },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const resetForm = () => setForm({ componentType: 'Equipment', name: '', description: '', defaultCost: '', isActive: true });

  const handleEdit = (c: any) => {
    setEditing(c);
    setForm({ componentType: c.componentType, name: c.name, description: c.description, defaultCost: c.defaultCost.toString(), isActive: c.isActive });
    setShowForm(true);
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const data = { ...form, defaultCost: parseFloat(form.defaultCost) };
    if (editing) updateMutation.mutate({ id: editing.id, data });
    else createMutation.mutate(data);
  };

  return (
    <div className="p-6">
      <div className="flex items-center justify-between mb-6">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Master Components</h1>
          <p className="text-gray-500 text-sm">Manage the master list of cost components</p>
        </div>
        {canManageProducts && (
          <button onClick={() => { resetForm(); setEditing(null); setShowForm(true); }} className="btn-primary" aria-label="Add new component">
            + Add Component
          </button>
        )}
      </div>

      {showForm && canManageProducts && (
        <div className="bg-white rounded-xl border border-gray-100 shadow-sm p-5 mb-5">
          <h2 className="font-semibold mb-4">{editing ? 'Edit Component' : 'New Component'}</h2>
          <form onSubmit={handleSubmit} className="grid grid-cols-2 gap-3" aria-label={editing ? 'Edit component form' : 'New component form'}>
            <div>
              <label htmlFor="comp-type" className="label">Type</label>
              <select id="comp-type" className="input" value={form.componentType} onChange={e => setForm(p => ({ ...p, componentType: e.target.value }))}>
                <option>Equipment</option>
                <option>Labour</option>
              </select>
            </div>
            <div>
              <label htmlFor="comp-name" className="label">Name</label>
              <input id="comp-name" className="input" value={form.name} onChange={e => setForm(p => ({ ...p, name: e.target.value }))} required aria-required="true" />
            </div>
            <div>
              <label htmlFor="comp-desc" className="label">Description</label>
              <input id="comp-desc" className="input" value={form.description} onChange={e => setForm(p => ({ ...p, description: e.target.value }))} />
            </div>
            <div>
              <label htmlFor="comp-cost" className="label">Default Cost ($)</label>
              <input id="comp-cost" type="number" step="0.01" className="input" value={form.defaultCost} onChange={e => setForm(p => ({ ...p, defaultCost: e.target.value }))} required aria-required="true" />
            </div>
            {editing && (
              <div className="col-span-2">
                <label className="flex items-center gap-2 text-sm cursor-pointer">
                  <input type="checkbox" checked={form.isActive} onChange={e => setForm(p => ({ ...p, isActive: e.target.checked }))} />
                  Active
                </label>
              </div>
            )}
            <div className="col-span-2 flex gap-2">
              <button type="button" onClick={() => { setShowForm(false); setEditing(null); }} className="btn-secondary">Cancel</button>
              <button type="submit" className="btn-primary" disabled={createMutation.isPending || updateMutation.isPending}>
                {editing ? 'Update' : 'Create'}
              </button>
            </div>
          </form>
        </div>
      )}

      <div className="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
        <table className="w-full text-sm" aria-label="Master components list">
          <thead className="bg-gray-50 border-b">
            <tr>
              {['Type', 'Name', 'Description', 'Default Cost', 'Status', ...(canManageProducts ? [''] : [])].map(h => (
                <th key={h} className="text-left px-4 py-3 text-gray-600 font-medium text-xs uppercase tracking-wide">{h}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {isLoading ? (
              <tr><td colSpan={6} className="px-4 py-8 text-center text-gray-400">Loading…</td></tr>
            ) : components.map((c: any) => (
              <tr key={c.id} className="border-t hover:bg-gray-50">
                <td className="px-4 py-3">
                  <span className={`px-2 py-0.5 rounded text-xs font-medium ${c.componentType === 'Equipment' ? 'bg-blue-100 text-blue-700' : 'bg-orange-100 text-orange-700'}`}>
                    {c.componentType}
                  </span>
                </td>
                <td className="px-4 py-3 font-medium">{c.name}</td>
                <td className="px-4 py-3 text-gray-500">{c.description}</td>
                <td className="px-4 py-3 font-mono">${c.defaultCost.toLocaleString()}</td>
                <td className="px-4 py-3">
                  <span className={`px-2 py-0.5 rounded-full text-xs ${c.isActive ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700'}`}>
                    {c.isActive ? 'Active' : 'Inactive'}
                  </span>
                </td>
                {canManageProducts && (
                  <td className="px-4 py-3">
                    <button onClick={() => handleEdit(c)} className="text-blue-600 hover:underline text-xs">Edit</button>
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
