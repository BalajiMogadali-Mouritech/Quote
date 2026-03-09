// src/components/layout/Layout.tsx
import React, { useState } from 'react';
import { NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import toast from 'react-hot-toast';
import { useQuery } from '@tanstack/react-query';
import { quotesApi } from '../../services/api';
import AccessibilityPanel from '../AccessibilityPanel';

// ── Icons ─────────────────────────────────────────────────────────────────────
const Icon = {
  dashboard: (
    <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}>
      <path strokeLinecap="round" strokeLinejoin="round" d="M3 13.125C3 12.504 3.504 12 4.125 12h2.25c.621 0 1.125.504 1.125 1.125v6.75C7.5 20.496 6.996 21 6.375 21h-2.25A1.125 1.125 0 013 19.875v-6.75zM9.75 8.625c0-.621.504-1.125 1.125-1.125h2.25c.621 0 1.125.504 1.125 1.125v11.25c0 .621-.504 1.125-1.125 1.125h-2.25a1.125 1.125 0 01-1.125-1.125V8.625zM16.5 4.125c0-.621.504-1.125 1.125-1.125h2.25C20.496 3 21 3.504 21 4.125v15.75c0 .621-.504 1.125-1.125 1.125h-2.25a1.125 1.125 0 01-1.125-1.125V4.125z" />
    </svg>
  ),
  quotes: (
    <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}>
      <path strokeLinecap="round" strokeLinejoin="round" d="M19.5 14.25v-2.625a3.375 3.375 0 00-3.375-3.375h-1.5A1.125 1.125 0 0113.5 7.125v-1.5a3.375 3.375 0 00-3.375-3.375H8.25m0 12.75h7.5m-7.5 3H12M10.5 2.25H5.625c-.621 0-1.125.504-1.125 1.125v17.25c0 .621.504 1.125 1.125 1.125h12.75c.621 0 1.125-.504 1.125-1.125V11.25a9 9 0 00-9-9z" />
    </svg>
  ),
  components: (
    <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}>
      <path strokeLinecap="round" strokeLinejoin="round" d="M6.429 9.75L2.25 12l4.179 2.25m0-4.5l5.571 3 5.571-3m-11.142 0L2.25 7.5 12 2.25l9.75 5.25-4.179 2.25m0 0L21.75 12l-4.179 2.25m0 0l4.179 2.25L12 21.75 2.25 16.5l4.179-2.25m11.142 0l-5.571 3-5.571-3" />
    </svg>
  ),
  users: (
    <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}>
      <path strokeLinecap="round" strokeLinejoin="round" d="M15 19.128a9.38 9.38 0 002.625.372 9.337 9.337 0 004.121-.952 4.125 4.125 0 00-7.533-2.493M15 19.128v-.003c0-1.113-.285-2.16-.786-3.07M15 19.128v.106A12.318 12.318 0 018.624 21c-2.331 0-4.512-.645-6.374-1.766l-.001-.109a6.375 6.375 0 0111.964-3.07M12 6.375a3.375 3.375 0 11-6.75 0 3.375 3.375 0 016.75 0zm8.25 2.25a2.625 2.625 0 11-5.25 0 2.625 2.625 0 015.25 0z" />
    </svg>
  ),
  margins: (
    <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}>
      <path strokeLinecap="round" strokeLinejoin="round" d="M2.25 18.75a60.07 60.07 0 0115.797 2.101c.727.198 1.453-.342 1.453-1.096V18.75M3.75 4.5v.75A.75.75 0 013 6h-.75m0 0v-.375c0-.621.504-1.125 1.125-1.125H20.25M2.25 6v9m18-10.5v.75c0 .414.336.75.75.75h.75m-1.5-1.5h.375c.621 0 1.125.504 1.125 1.125v9.75c0 .621-.504 1.125-1.125 1.125h-.375m1.5-1.5H21a.75.75 0 00-.75.75v.75m0 0H3.75m0 0h-.375a1.125 1.125 0 01-1.125-1.125V15m1.5 1.5v-.75A.75.75 0 003 15h-.75M15 10.5a3 3 0 11-6 0 3 3 0 016 0zm3 0h.008v.008H18V10.5zm-12 0h.008v.008H6V10.5z" />
    </svg>
  ),
  chevronRight: (
    <svg className="w-4 h-4 transition-transform" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
      <path strokeLinecap="round" strokeLinejoin="round" d="M8.25 4.5l7.5 7.5-7.5 7.5" />
    </svg>
  ),
  logout: (
    <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8}>
      <path strokeLinecap="round" strokeLinejoin="round" d="M15.75 9V5.25A2.25 2.25 0 0013.5 3h-6a2.25 2.25 0 00-2.25 2.25v13.5A2.25 2.25 0 007.5 21h6a2.25 2.25 0 002.25-2.25V15m3 0l3-3m0 0l-3-3m3 3H9" />
    </svg>
  ),
};

// ── NavItem ───────────────────────────────────────────────────────────────────
interface NavItemProps {
  to: string;
  label: string;
  icon: React.ReactNode;
  badge?: number;
  collapsed?: boolean;
}

const NavItem = ({ to, label, icon, badge, collapsed }: NavItemProps) => (
  <NavLink
    to={to}
    title={collapsed ? label : undefined}
    aria-label={badge !== undefined && badge > 0 ? `${label} (${badge} pending)` : label}
    className={({ isActive }) =>
      `nav-item ${isActive ? 'nav-item-active' : 'nav-item-inactive'} ${collapsed ? 'justify-center px-2' : ''}`
    }
  >
    <span className="flex-shrink-0 relative" aria-hidden="true">
      {icon}
      {badge !== undefined && badge > 0 && (
        <span className="absolute -top-1.5 -right-1.5 w-4 h-4 rounded-full bg-red-500 text-white text-[9px] font-bold flex items-center justify-center">
          {badge > 9 ? '9+' : badge}
        </span>
      )}
    </span>
    {!collapsed && <span className="flex-1 truncate">{label}</span>}
    {!collapsed && badge !== undefined && badge > 0 && (
      <span className="ml-auto bg-red-500 text-white text-xs font-bold px-1.5 py-0.5 rounded-full min-w-[20px] text-center" aria-hidden="true">
        {badge}
      </span>
    )}
  </NavLink>
);

// ── Section label ─────────────────────────────────────────────────────────────
const SectionLabel = ({ children, collapsed }: { children: string; collapsed?: boolean }) =>
  collapsed ? (
    <div className="border-t border-slate-700/50 my-2" />
  ) : (
    <p className="text-[10px] uppercase tracking-widest font-semibold text-slate-500 px-3 mt-5 mb-1.5">
      {children}
    </p>
  );

// ── Layout ────────────────────────────────────────────────────────────────────
export default function Layout({ children }: { children: React.ReactNode }) {
  const { user, logout, isAdmin, isManager } = useAuth();
  const navigate = useNavigate();
  const [collapsed, setCollapsed] = useState(false);

  // Fetch pending approvals count for badge
  const { data: quotes = [] } = useQuery({
    queryKey: ['quotes'],
    queryFn: () => quotesApi.getAll().then(r => r.data),
    refetchInterval: 60_000,
  });
  const pendingCount = isManager
    ? (quotes as any[]).filter((q: any) => q.status === 'Submitted').length
    : 0;

  const handleLogout = () => {
    logout();
    toast.success('Signed out successfully');
    navigate('/login');
  };

  const initials = user?.name
    .split(' ')
    .map((n: string) => n[0])
    .join('')
    .slice(0, 2)
    .toUpperCase() ?? '?';

  const roleColor: Record<string, string> = {
    Admin: 'bg-purple-500',
    SalesManager: 'bg-blue-500',
    SalesRep: 'bg-emerald-500',
  };

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      {/* Skip navigation for screen reader / keyboard users */}
      <a href="#main-content" className="skip-nav">
        Skip to main content
      </a>

      {/* ── Sidebar ── */}
      <aside
        role="navigation"
        aria-label="Main navigation"
        className={`flex flex-col bg-slate-900 transition-all duration-300 flex-shrink-0 ${
          collapsed ? 'w-16' : 'w-64'
        }`}
      >
        {/* Logo / Brand */}
        <div
          className={`flex items-center border-b border-slate-700/50 h-16 flex-shrink-0 ${
            collapsed ? 'justify-center px-2' : 'px-5 gap-3'
          }`}
        >
          <div className="w-8 h-8 rounded-xl bg-blue-600 flex items-center justify-center flex-shrink-0">
            <svg className="w-5 h-5 text-white" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
              <path strokeLinecap="round" strokeLinejoin="round" d="M3.75 3h16.5M3.75 9h16.5m-16.5 6H12m0 0l3-3m-3 3l3 3" />
            </svg>
          </div>
          {!collapsed && (
            <div className="overflow-hidden">
              <p className="text-white font-bold text-sm leading-tight">QuoteFlow</p>
              <p className="text-slate-400 text-[11px]">Professional Edition</p>
            </div>
          )}
        </div>

        {/* Navigation */}
        <nav aria-label="Primary" className={`flex-1 overflow-y-auto py-4 space-y-0.5 ${collapsed ? 'px-2' : 'px-3'}`}>
          {!collapsed && <SectionLabel>Main</SectionLabel>}
          <NavItem to="/dashboard" label="Dashboard" icon={Icon.dashboard} collapsed={collapsed} />
          <NavItem
            to="/quotes"
            label="Quotes"
            icon={Icon.quotes}
            badge={pendingCount}
            collapsed={collapsed}
          />

          {isManager && (
            <>
              {!collapsed && <SectionLabel>Catalog</SectionLabel>}
              <NavItem to="/components" label="Components" icon={Icon.components} collapsed={collapsed} />
            </>
          )}

          {isAdmin && (
            <>
              {!collapsed && <SectionLabel collapsed={collapsed}>Admin</SectionLabel>}
              <NavItem to="/users" label="Users" icon={Icon.users} collapsed={collapsed} />
              <NavItem to="/margins" label="Margin Config" icon={Icon.margins} collapsed={collapsed} />
            </>
          )}
        </nav>

        {/* Accessibility settings */}
        <div className="border-t border-slate-700/50">
          <AccessibilityPanel collapsed={collapsed} />
        </div>

        {/* Bottom: User + collapse toggle */}
        <div className="flex-shrink-0 border-t border-slate-700/50">
          {/* User info */}
          <div className={`p-3 flex items-center gap-3 ${collapsed ? 'justify-center' : ''}`}>
            <div
              className={`w-8 h-8 rounded-full flex items-center justify-center text-white text-xs font-bold flex-shrink-0 ${
                roleColor[user?.role ?? ''] ?? 'bg-slate-600'
              }`}
              role="img"
              aria-label={`${user?.name}, role: ${user?.role}`}
            >
              {initials}
            </div>
            {!collapsed && (
              <div className="flex-1 overflow-hidden min-w-0">
                <p className="text-white text-xs font-semibold truncate">{user?.name}</p>
                <p className="text-slate-400 text-[11px] truncate">{user?.role}</p>
              </div>
            )}
          </div>

          {/* Actions row */}
          <div className={`px-3 pb-3 flex ${collapsed ? 'justify-center' : 'justify-between'} gap-2`}>
            {/* Logout */}
            <button
              onClick={handleLogout}
              title="Sign out"
              className="flex items-center gap-2 text-slate-400 hover:text-red-400 transition-colors text-xs font-medium py-1.5 px-2 rounded-lg hover:bg-slate-800"
            >
              <span aria-hidden="true">{Icon.logout}</span>
              {!collapsed && <span>Sign out</span>}
            </button>

            {/* Collapse toggle */}
            {!collapsed && (
              <button
                onClick={() => setCollapsed(true)}
                title="Collapse sidebar"
                className="text-slate-400 hover:text-white transition-colors py-1.5 px-2 rounded-lg hover:bg-slate-800 text-xs"
              >
                ←
              </button>
            )}
          </div>

          {/* Expand button when collapsed */}
          {collapsed && (
            <div className="px-2 pb-3">
              <button
                onClick={() => setCollapsed(false)}
                title="Expand sidebar"
                className="w-full flex justify-center text-slate-400 hover:text-white transition-colors py-1.5 rounded-lg hover:bg-slate-800"
              >
                →
              </button>
            </div>
          )}
        </div>
      </aside>

      {/* ── Main content ── */}
      <main id="main-content" className="flex-1 overflow-auto flex flex-col min-w-0" role="main" aria-label="Page content">
        {/* Top bar */}
        <header className="h-16 bg-white border-b border-slate-100 flex items-center justify-between px-6 flex-shrink-0 shadow-sm" role="banner">
          <div className="flex items-center gap-3">
            <div className="text-slate-400 text-sm">
              Welcome back, <span className="font-semibold text-slate-700">{user?.name}</span>
            </div>
            {pendingCount > 0 && isManager && (
              <span className="bg-amber-50 text-amber-700 border border-amber-200 text-xs font-semibold px-2.5 py-1 rounded-full animate-pulse" role="status" aria-live="polite">
                {pendingCount} pending approval{pendingCount > 1 ? 's' : ''}
              </span>
            )}
          </div>
          <div className="flex items-center gap-2">
            <div className={`text-xs font-semibold px-2.5 py-1 rounded-full text-white ${roleColor[user?.role ?? ''] ?? 'bg-slate-500'}`}>
              {user?.role}
            </div>
          </div>
        </header>

        {/* Page content */}
        <div className="flex-1 overflow-auto">
          {children}
        </div>
      </main>
    </div>
  );
}
