// src/pages/LoginPage.tsx
import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import toast from 'react-hot-toast';
import { useAuth } from '../context/AuthContext';

const DEMO_ACCOUNTS = [
  { role: 'Admin',    email: 'admin@quoting.com',   password: 'Admin@123',   color: 'bg-violet-600' },
  { role: 'Manager',  email: 'manager@quoting.com', password: 'Manager@123', color: 'bg-blue-600'   },
  { role: 'Sales Rep',email: 'sales@quoting.com',   password: 'Sales@123',   color: 'bg-teal-600'   },
];

export default function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [email, setEmail]       = useState('');
  const [password, setPassword] = useState('');
  const [loading, setLoading]   = useState(false);
  const [showPw, setShowPw]     = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    try {
      await login(email, password);
      toast.success('Welcome back!');
      navigate('/dashboard');
    } catch (err: any) {
      toast.error(err.response?.data?.message || 'Invalid email or password');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-slate-50 flex items-center justify-center p-4" role="main" aria-label="Sign in page">
      <div className="w-full max-w-[840px] bg-white rounded-2xl shadow-lg border border-slate-100 overflow-hidden flex">

        {/* ── Left column: branding strip ── */}
        <div className="hidden md:flex flex-col w-[340px] flex-shrink-0 bg-slate-900 p-10 justify-between">
          {/* Logo */}
          <div>
            <div className="flex items-center gap-2.5 mb-10">
              <div className="w-8 h-8 rounded-lg bg-blue-600 flex items-center justify-center">
                <svg className="w-4 h-4 text-white" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
                  <path strokeLinecap="round" strokeLinejoin="round" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
                </svg>
              </div>
              <span className="text-white font-semibold text-base tracking-tight">QuoteFlow</span>
            </div>

            <h2 className="text-white text-xl font-semibold leading-snug mb-3">
              Manage quotes from draft to approval
            </h2>
            <p className="text-slate-400 text-sm leading-relaxed">
              A single workspace for your sales team to build, price, version, and approve customer quotes.
            </p>
          </div>

          {/* Quick stats strip */}
          <div className="space-y-3">
            {[
              { label: 'Quote versioning', detail: 'Track every revision' },
              { label: 'Approval workflow', detail: 'Built-in review & sign-off' },
              { label: 'Margin engine',     detail: 'Individual, group & global' },
              { label: 'Excel export',      detail: 'One click, ready to send' },
            ].map(item => (
              <div key={item.label} className="flex items-start gap-2.5">
                <svg className="w-4 h-4 text-blue-400 mt-0.5 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
                  <path strokeLinecap="round" strokeLinejoin="round" d="M4.5 12.75l6 6 9-13.5" />
                </svg>
                <div>
                  <p className="text-white text-xs font-medium">{item.label}</p>
                  <p className="text-slate-500 text-xs">{item.detail}</p>
                </div>
              </div>
            ))}
          </div>

          {/* Footer */}
          <p className="text-slate-600 text-xs mt-8">
            © {new Date().getFullYear()} QuoteFlow · Internal tool
          </p>
        </div>

        {/* ── Right column: sign-in form ── */}
        <div className="flex-1 p-8 sm:p-10 flex flex-col justify-center">
          {/* Mobile logo */}
          <div className="md:hidden flex items-center gap-2 mb-8">
            <div className="w-7 h-7 rounded-md bg-blue-600 flex items-center justify-center">
              <svg className="w-4 h-4 text-white" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
                <path strokeLinecap="round" strokeLinejoin="round" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
              </svg>
            </div>
            <span className="text-slate-900 font-semibold">QuoteFlow</span>
          </div>

          <div className="mb-7">
            <h1 className="text-xl font-semibold text-slate-900">Sign in to your account</h1>
            <p className="text-slate-500 text-sm mt-1">Enter your credentials below to continue</p>
          </div>

          <form onSubmit={handleSubmit} className="space-y-4" aria-label="Sign in form">
            <div>
              <label htmlFor="login-email" className="block text-sm font-medium text-slate-700 mb-1.5">
                Email address
              </label>
              <input
                id="login-email"
                type="email"
                value={email}
                onChange={e => setEmail(e.target.value)}
                className="w-full border border-slate-300 rounded-lg px-3.5 py-2.5 text-sm text-slate-900
                           placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-blue-500
                           focus:border-transparent bg-white transition"
                placeholder="you@company.com"
                required
                autoFocus
                autoComplete="email"
                aria-required="true"
              />
            </div>

            <div>
              <div className="flex items-center justify-between mb-1.5">
                <label htmlFor="login-password" className="block text-sm font-medium text-slate-700">Password</label>
              </div>
              <div className="relative">
                <input
                  id="login-password"
                  type={showPw ? 'text' : 'password'}
                  value={password}
                  onChange={e => setPassword(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg px-3.5 py-2.5 text-sm text-slate-900
                             placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-blue-500
                             focus:border-transparent bg-white transition pr-10"
                  placeholder="••••••••"
                  required
                  autoComplete="current-password"
                  aria-required="true"
                />
                <button
                  type="button"
                  onClick={() => setShowPw(v => !v)}
                  tabIndex={-1}
                  aria-label={showPw ? 'Hide password' : 'Show password'}
                  className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600"
                >
                  {showPw ? (
                    <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                      <path strokeLinecap="round" strokeLinejoin="round" d="M3.98 8.223A10.477 10.477 0 001.934 12C3.226 16.338 7.244 19.5 12 19.5c.993 0 1.953-.138 2.863-.395M6.228 6.228A10.45 10.45 0 0112 4.5c4.756 0 8.773 3.162 10.065 7.498a10.523 10.523 0 01-4.293 5.774M6.228 6.228L3 3m3.228 3.228l3.65 3.65m7.894 7.894L21 21m-3.228-3.228l-3.65-3.65m0 0a3 3 0 10-4.243-4.243m4.242 4.242L9.88 9.88" />
                    </svg>
                  ) : (
                    <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                      <path strokeLinecap="round" strokeLinejoin="round" d="M2.036 12.322a1.012 1.012 0 010-.639C3.423 7.51 7.36 4.5 12 4.5c4.638 0 8.573 3.007 9.963 7.178.07.207.07.431 0 .639C20.577 16.49 16.64 19.5 12 19.5c-4.638 0-8.573-3.007-9.963-7.178z" />
                      <path strokeLinecap="round" strokeLinejoin="round" d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
                    </svg>
                  )}
                </button>
              </div>
            </div>

            <button
              type="submit"
              disabled={loading}
              aria-busy={loading}
              className="w-full bg-blue-600 hover:bg-blue-700 disabled:opacity-60 text-white text-sm font-semibold
                         rounded-lg py-2.5 transition-colors flex items-center justify-center gap-2 mt-1"
            >
              {loading ? (
                <>
                  <svg className="w-4 h-4 animate-spin" fill="none" viewBox="0 0 24 24">
                    <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                    <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
                  </svg>
                  Signing in…
                </>
              ) : 'Sign in'}
            </button>
          </form>

          {/* Demo accounts */}
          <div className="mt-7">
            <p className="text-xs text-slate-400 font-medium mb-3 uppercase tracking-wide">
              Test accounts — click to fill
            </p>
            <div className="border border-slate-200 rounded-xl overflow-hidden divide-y divide-slate-100" role="list" aria-label="Demo accounts">
              {DEMO_ACCOUNTS.map(acc => (
                <button
                  key={acc.role}
                  type="button"
                  role="listitem"
                  onClick={() => { setEmail(acc.email); setPassword(acc.password); }}
                  aria-label={`Fill ${acc.role} credentials: ${acc.email}`}
                  className="w-full flex items-center gap-3 px-4 py-3 hover:bg-slate-50 transition-colors text-left"
                >
                  <span className={`w-6 h-6 rounded-full ${acc.color} flex items-center justify-center text-white text-[10px] font-bold flex-shrink-0`}>
                    {acc.role[0]}
                  </span>
                  <div className="flex-1 min-w-0">
                    <span className="text-xs font-semibold text-slate-700">{acc.role}</span>
                    <span className="text-xs text-slate-400 ml-2">{acc.email}</span>
                  </div>
                  <svg className="w-3.5 h-3.5 text-slate-300 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M8.25 4.5l7.5 7.5-7.5 7.5" />
                  </svg>
                </button>
              ))}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
