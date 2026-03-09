// src/components/quotes/CreateQuoteModal.tsx
import React, { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { quotesApi, customersApi } from '../../services/api';
import toast from 'react-hot-toast';

interface Props { onClose: () => void; onCreated: (id: number) => void; }

export default function CreateQuoteModal({ onClose, onCreated }: Props) {
  const qc = useQueryClient();
  const [tab, setTab] = useState<'new' | 'existing'>('new');
  const [quoteName, setQuoteName] = useState('');
  const [quoteDate, setQuoteDate] = useState(new Date().toISOString().split('T')[0]);
  const [customerSearch, setCustomerSearch] = useState('');
  const [customers, setCustomers] = useState<any[]>([]);
  const [selectedCustomer, setSelectedCustomer] = useState<any>(null);
  const [newCustomer, setNewCustomer] = useState({
    name: '', address: '', contactNo: '', isExisting: false, contractDetails: ''
  });

  const createMutation = useMutation({
    mutationFn: (data: any) => quotesApi.create(data),
    onSuccess: (res) => {
      qc.invalidateQueries({ queryKey: ['quotes'] });
      toast.success('Quote created!');
      onCreated(res.data.id);
    },
    onError: (e: any) => toast.error(e.response?.data?.message || 'Failed'),
  });

  const searchCustomers = async () => {
    if (!customerSearch.trim()) return;
    const { data } = await customersApi.search(customerSearch);
    setCustomers(data);
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!quoteName.trim()) return toast.error('Quote name is required');

    const payload: any = { quoteName, quoteDate: new Date(quoteDate).toISOString() };

    if (tab === 'existing') {
      if (!selectedCustomer) return toast.error('Select a customer');
      payload.customerId = selectedCustomer.id;
    } else {
      if (!newCustomer.name.trim()) return toast.error('Customer name is required');
      payload.newCustomer = newCustomer;
      payload.customerId = 0;
    }

    createMutation.mutate(payload);
  };

  return (
    <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 p-4" role="dialog" aria-modal="true" aria-labelledby="create-quote-title">
      <div className="bg-white rounded-2xl shadow-xl w-full max-w-lg">
        <div className="flex items-center justify-between px-6 py-4 border-b">
          <h2 id="create-quote-title" className="font-bold text-gray-900">Create New Quote</h2>
          <button onClick={onClose} className="text-gray-400 hover:text-gray-600" aria-label="Close dialog">✕</button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-4" aria-label="Create quote form">
          {/* Quote Info */}
          <div className="grid grid-cols-2 gap-3">
            <div className="col-span-2">
              <label htmlFor="quote-name" className="label">Quote Name / Reference</label>
              <input id="quote-name" className="input" value={quoteName} onChange={e => setQuoteName(e.target.value)}
                placeholder="e.g. Project Alpha - Infrastructure" required aria-required="true" />
            </div>
            <div>
              <label htmlFor="quote-date" className="label">Quote Date</label>
              <input id="quote-date" type="date" className="input" value={quoteDate}
                onChange={e => setQuoteDate(e.target.value)} required aria-required="true" />
            </div>
          </div>

          {/* Customer tabs */}
          <div>
            <label className="label">Customer</label>
            <div className="flex gap-2 mb-3" role="tablist" aria-label="Customer selection method">
              {(['new', 'existing'] as const).map(t => (
                <button key={t} type="button"
                  role="tab"
                  aria-selected={tab === t}
                  onClick={() => setTab(t)}
                  className={`px-3 py-1.5 rounded-lg text-sm font-medium ${tab === t ? 'bg-blue-600 text-white' : 'bg-gray-100 text-gray-600 hover:bg-gray-200'}`}
                >
                  {t === 'new' ? 'New Customer' : 'Existing Customer'}
                </button>
              ))}
            </div>

            {tab === 'new' ? (
              <div className="space-y-2">
                <input className="input" placeholder="Customer Name *"
                  value={newCustomer.name} onChange={e => setNewCustomer(p => ({ ...p, name: e.target.value }))} />
                <input className="input" placeholder="Address"
                  value={newCustomer.address} onChange={e => setNewCustomer(p => ({ ...p, address: e.target.value }))} />
                <input className="input" placeholder="Contact No"
                  value={newCustomer.contactNo} onChange={e => setNewCustomer(p => ({ ...p, contactNo: e.target.value }))} />
                <label className="flex items-center gap-2 text-sm cursor-pointer">
                  <input type="checkbox" checked={newCustomer.isExisting}
                    onChange={e => setNewCustomer(p => ({ ...p, isExisting: e.target.checked }))} />
                  Existing customer
                </label>
                {newCustomer.isExisting && (
                  <textarea className="input" rows={2} placeholder="Contract details"
                    value={newCustomer.contractDetails}
                    onChange={e => setNewCustomer(p => ({ ...p, contractDetails: e.target.value }))} />
                )}
              </div>
            ) : (
              <div>
                <div className="flex gap-2 mb-2">
                  <input className="input flex-1" placeholder="Search by name or contact"
                    value={customerSearch} onChange={e => setCustomerSearch(e.target.value)}
                    onKeyDown={e => e.key === 'Enter' && (e.preventDefault(), searchCustomers())} />
                  <button type="button" onClick={searchCustomers}
                    className="px-3 py-1.5 bg-gray-100 hover:bg-gray-200 rounded-lg text-sm">
                    Search
                  </button>
                </div>
                {customers.map((c: any) => (
                  <div key={c.id}
                    onClick={() => setSelectedCustomer(c)}
                    className={`p-2 rounded-lg cursor-pointer text-sm border mb-1 ${selectedCustomer?.id === c.id ? 'border-blue-500 bg-blue-50' : 'border-gray-200 hover:bg-gray-50'}`}
                  >
                    <p className="font-medium">{c.name}</p>
                    <p className="text-gray-500 text-xs">{c.address} · {c.contactNo}</p>
                  </div>
                ))}
                {customers.length === 0 && customerSearch && (
                  <p className="text-gray-400 text-sm">No customers found</p>
                )}
              </div>
            )}
          </div>

          <div className="flex gap-2 pt-2">
            <button type="button" onClick={onClose} className="flex-1 btn-secondary">Cancel</button>
            <button type="submit" disabled={createMutation.isPending} className="flex-1 btn-primary">
              {createMutation.isPending ? 'Creating…' : 'Create Quote'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
