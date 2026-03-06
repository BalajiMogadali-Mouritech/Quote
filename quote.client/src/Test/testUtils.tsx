// Central test utility — every test file imports from here instead of
// directly from @testing-library/react.
//
// Wraps components with:
//   • QueryClientProvider  (React Query — fresh client per test, no retries)
//   • MemoryRouter         (react-router-dom — supports initialEntries for route testing)
//   • Toaster              (react-hot-toast — prevents "missing context" warnings)

import React from 'react';
import { render, RenderOptions } from '@testing-library/react';
import { MemoryRouter, MemoryRouterProps } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { Toaster } from 'react-hot-toast';

// ── Fresh QueryClient per test ────────────────────────────────────────────────
// retry: false  → don't retry failed queries (tests should fail fast)
// gcTime: 0     → clear cache between tests immediately
const createTestQueryClient = () =>
  new QueryClient({
    defaultOptions: {
      queries:   { retry: false, gcTime: 0 },
      mutations: { retry: false },
    },
  });

// ── Provider wrapper ──────────────────────────────────────────────────────────
interface WrapperProps {
  children: React.ReactNode;
  routerProps?: MemoryRouterProps;
}

function AllProviders({ children, routerProps }: WrapperProps) {
  const queryClient = createTestQueryClient();
  return (
    <QueryClientProvider client={queryClient}>
      <MemoryRouter {...routerProps}>
        <Toaster />
        {children}
      </MemoryRouter>
    </QueryClientProvider>
  );
}

// ── Custom render ─────────────────────────────────────────────────────────────
// Accepts an optional `routerProps` (e.g. { initialEntries: ['/quotes/1'] })
// so route-param-dependent pages can be tested via <Routes> + <Route>.
type CustomRenderOptions = Omit<RenderOptions, 'wrapper'> & {
  routerProps?: MemoryRouterProps;
};

function customRender(ui: React.ReactElement, options?: CustomRenderOptions) {
  const { routerProps, ...renderOptions } = options ?? {};
  return render(ui, {
    wrapper: ({ children }) => (
      <AllProviders routerProps={routerProps}>{children}</AllProviders>
    ),
    ...renderOptions,
  });
}

// ── Re-export everything from RTL so tests only need one import ───────────────
export * from '@testing-library/react';
export { customRender as render };
