// src/pages/UsersPage.tsx
import React, { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import toast from 'react-hot-toast';
import { usersApi } from '../services/api';
import { useAuth } from '../context/AuthContext';

const ROLES = ['SalesRep', 'SalesManager', 'Admin'];

export default function UsersPage() {
  const qc = useQueryClient();
  const { user: me } = useAuth();
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<any>(null);
  const [form, setForm] = useState({ name: '', email: '', password: '', role: 'SalesRep', groupId: '', isActive: true });

  const { data: users = [], isLoading } = useQuery({
    queryKey: ['users'],
    queryFn: () => usersApi.getAll().then(r => r.data),
  });

  const createMutation = useMutation({
    mutationFn: (data: any) => usersApi.create(data),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['users'] }); toast.success('User created'); setShowForm(false); resetForm(); },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, data }: { id: number; data: any }) => usersApi.update(id, data),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['users'] }); toast.success('User updated'); setEditing(null); setShowForm(false); resetForm(); },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const toggleMutation = useMutation({
    mutationFn: (id: number) => usersApi.toggleActive(id),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['users'] }); toast.success('Updated'); },
  });

  const resetForm = () => setForm({ name: '', email: '', password: '', role: 'SalesRep', groupId: '', isActive: true });

  const handleEdit = (u: any) => {
    setEditing(u);
    setForm({ name: u.name, email: u.email, password: '', role: u.role, groupId: u.groupId || '', isActive: u.isActive });
    setShowForm(true);
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (editing) {
      updateMutation.mutate({ id: editing.id, data: { name: form.name, role: form.role, groupId: form.groupId || null, isActive: form.isActive } });
    } else {
      if (!form.password) return toast.error('Password is required');
      createMutation.mutate(form);
    }
  };

  const roleColors: Record<string, string> = {
    Admin: 'bg-red-100 text-red-700',
    SalesManager: 'bg-blue-100 text-blue-700',
    SalesRep: 'bg-gray-100 text-gray-700',
  };

  return (
    <div className="p-6">
      <div className="flex items-center justify-between mb-6">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">User Management</h1>
          <p className="text-gray-500 text-sm">Manage user accounts and roles</p>
        </div>
        <button onClick={() => { resetForm(); setEditing(null); setShowForm(true); }} className="btn-primary" aria-label="Create new user">
          + Create User
        </button>
      </div>

      {showForm && (
        <div className="bg-white rounded-xl border border-gray-100 shadow-sm p-5 mb-5">
          <h2 className="font-semibold mb-4">{editing ? 'Edit User' : 'New User'}</h2>
          <form onSubmit={handleSubmit} className="grid grid-cols-2 gap-3" aria-label={editing ? 'Edit user form' : 'New user form'}>
            <div>
              <label htmlFor="user-name" className="label">Full Name</label>
              <input id="user-name" className="input" value={form.name} onChange={e => setForm(p => ({ ...p, name: e.target.value }))} required aria-required="true" />
            </div>
            {!editing && (
              <>
                <div>
                  <label htmlFor="user-email" className="label">Email</label>
                  <input id="user-email" type="email" className="input" value={form.email} onChange={e => setForm(p => ({ ...p, email: e.target.value }))} required aria-required="true" />
                </div>
                <div>
                  <label htmlFor="user-password" className="label">Password</label>
                  <input id="user-password" type="password" className="input" value={form.password} onChange={e => setForm(p => ({ ...p, password: e.target.value }))} required aria-required="true" autoComplete="new-password" />
                </div>
              </>
            )}
            <div>
              <label htmlFor="user-role" className="label">Role</label>
              <select id="user-role" className="input" value={form.role} onChange={e => setForm(p => ({ ...p, role: e.target.value }))}>
                {ROLES.map(r => <option key={r}>{r}</option>)}
              </select>
            </div>
            <div>
              <label htmlFor="user-group" className="label">Group ID (optional)</label>
              <input id="user-group" className="input" placeholder="e.g. GRP-001" value={form.groupId} onChange={e => setForm(p => ({ ...p, groupId: e.target.value }))} />
            </div>
            {editing && (
              <div>
                <label className="flex items-center gap-2 text-sm cursor-pointer mt-4">
                  <input type="checkbox" checked={form.isActive} onChange={e => setForm(p => ({ ...p, isActive: e.target.checked }))} />
                  Active
                </label>
              </div>
            )}
            <div className="col-span-2 flex gap-2">
              <button type="button" onClick={() => { setShowForm(false); setEditing(null); }} className="btn-secondary">Cancel</button>
              <button type="submit" className="btn-primary" disabled={createMutation.isPending || updateMutation.isPending}>
                {editing ? 'Update' : 'Create User'}
              </button>
            </div>
          </form>
        </div>
      )}

      <div className="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
        <table className="w-full text-sm" aria-label="User accounts list">
          <thead className="bg-gray-50 border-b">
            <tr>
              {['Name', 'Email', 'Role', 'Group', 'Status', 'Created', ''].map(h => (
                <th key={h} className="text-left px-4 py-3 text-gray-600 font-medium text-xs uppercase tracking-wide">{h}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {isLoading ? (
              <tr><td colSpan={7} className="px-4 py-8 text-center text-gray-400">Loading…</td></tr>
            ) : users.map((u: any) => (
              <tr key={u.id} className="border-t hover:bg-gray-50">
                <td className="px-4 py-3 font-medium">{u.name} {u.id === me?.userId && <span className="text-xs text-gray-400">(you)</span>}</td>
                <td className="px-4 py-3 text-gray-600">{u.email}</td>
                <td className="px-4 py-3">
                  <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${roleColors[u.role]}`}>{u.role}</span>
                </td>
                <td className="px-4 py-3 text-gray-500">{u.groupId || '—'}</td>
                <td className="px-4 py-3">
                  <span className={`px-2 py-0.5 rounded-full text-xs ${u.isActive ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700'}`}>
                    {u.isActive ? 'Active' : 'Inactive'}
                  </span>
                </td>
                <td className="px-4 py-3 text-gray-400 text-xs">{new Date(u.createdAt).toLocaleDateString()}</td>
                <td className="px-4 py-3 flex gap-2">
                  <button onClick={() => handleEdit(u)} className="text-blue-600 hover:underline text-xs">Edit</button>
                  {u.id !== me?.userId && (
                    <button onClick={() => toggleMutation.mutate(u.id)}
                      className={`text-xs ${u.isActive ? 'text-red-500 hover:text-red-700' : 'text-green-600 hover:text-green-800'}`}>
                      {u.isActive ? 'Deactivate' : 'Activate'}
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
