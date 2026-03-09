// src/App.tsx
import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { Toaster } from 'react-hot-toast';
import { AuthProvider, useAuth } from './context/AuthContext';
import { AccessibilityProvider } from './context/AccessibilityContext';
import Layout from './components/layout/Layout';
import LoginPage from './pages/LoginPage';
import DashboardPage from './pages/DashboardPage';
import QuotesPage from './pages/QuotesPage';
import QuoteDetailPage from './pages/QuoteDetailPage';
import VersionComparePage from './pages/VersionComparePage';
import ComponentsPage from './pages/ComponentsPage';
import UsersPage from './pages/UsersPage';
import MarginsPage from './pages/MarginsPage';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: { retry: 1, staleTime: 30_000 },
  },
});

function ProtectedRoute({ children, roles }: { children: React.ReactNode; roles?: string[] }) {
  const { user } = useAuth();
  if (!user) return <Navigate to="/login" replace />;
  if (roles && !roles.includes(user.role)) return <Navigate to="/dashboard" replace />;
  return <>{children}</>;
}

function AppRoutes() {
  const { user } = useAuth();

  return (
    <Routes>
      <Route path="/login" element={user ? <Navigate to="/dashboard" /> : <LoginPage />} />
      <Route path="/" element={<Navigate to={user ? "/dashboard" : "/login"} />} />

      <Route path="/dashboard" element={
        <ProtectedRoute><Layout><DashboardPage /></Layout></ProtectedRoute>
      } />
      <Route path="/quotes" element={
        <ProtectedRoute><Layout><QuotesPage /></Layout></ProtectedRoute>
      } />
      <Route path="/quotes/:id" element={
        <ProtectedRoute><Layout><QuoteDetailPage /></Layout></ProtectedRoute>
      } />
      <Route path="/quotes/:id/compare" element={
        <ProtectedRoute><Layout><VersionComparePage /></Layout></ProtectedRoute>
      } />
      <Route path="/components" element={
        <ProtectedRoute roles={['SalesManager', 'Admin']}><Layout><ComponentsPage /></Layout></ProtectedRoute>
      } />
      <Route path="/users" element={
        <ProtectedRoute roles={['Admin']}><Layout><UsersPage /></Layout></ProtectedRoute>
      } />
      <Route path="/margins" element={
        <ProtectedRoute roles={['Admin']}><Layout><MarginsPage /></Layout></ProtectedRoute>
      } />
    </Routes>
  );
}

export default function App() {
  return (
    <AccessibilityProvider>
      <QueryClientProvider client={queryClient}>
        <BrowserRouter>
          <AuthProvider>
            <Toaster
              position="top-right"
              toastOptions={{
                ariaProps: { role: 'status', 'aria-live': 'polite' },
              }}
            />
            <AppRoutes />
          </AuthProvider>
        </BrowserRouter>
      </QueryClientProvider>
    </AccessibilityProvider>
  );
}
