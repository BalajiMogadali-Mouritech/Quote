// src/Test/pages/DashboardPage.test.tsx
import React from 'react';
import { render, screen, waitFor, fireEvent } from '../testUtils';
import { vi } from 'vitest';
import DashboardPage from '@/pages/DashboardPage';

const mockNavigate = vi.fn();

vi.mock('react-router-dom', async () => {
  const actual = await vi.importActual('react-router-dom');
  return { ...actual, useNavigate: () => mockNavigate };
});

// ── Mutable auth — reassign per describe block ────────────────────────────────
let mockAuthState = {
  user: { id: 3, name: 'Rachel Rep', role: 'SalesRep' },
  isSalesRep: true,
  isManager: false,
  isAdmin: false,
};

vi.mock('@/context/AuthContext', () => ({
  AuthProvider: ({ children }: { children: React.ReactNode }) => <>{children}</>,
  // Arrow function reads mockAuthState at call time, not at mock-definition time
  useAuth: () => ({ ...mockAuthState }),
}));

// ── Mutable API fn ref ────────────────────────────────────────────────────────
const mockGetAll = vi.fn();

vi.mock('@/services/api', () => ({
  default: {
    get: vi.fn().mockResolvedValue({ data: [] }),
    interceptors: { request: { use: vi.fn() }, response: { use: vi.fn() } },
  },
  quotesApi: {
    getAll: (...args: any[]) => mockGetAll(...args),
  },
}));

// ── Shared mock data ──────────────────────────────────────────────────────────
const mockQuotes = [
  {
    id: 1, quoteId: 'QT-2024-0001', quoteName: 'Apex Corp Deal',
    status: 'Draft', customerName: 'Apex Corp', createdByName: 'Rachel Rep',
    totalCost: 10000, finalPrice: 13333, marginPercent: 25,
    versionNumber: 1, isFinal: false, createdAt: '2024-01-15T00:00:00Z',
  },
  {
    id: 2, quoteId: 'QT-2024-0002', quoteName: 'Beta Ltd Project',
    status: 'Submitted', customerName: 'Beta Ltd', createdByName: 'Mike Manager',
    totalCost: 28500, finalPrice: 34756, marginPercent: 18,
    versionNumber: 2, isFinal: true, createdAt: '2024-01-20T00:00:00Z',
  },
  {
    id: 3, quoteId: 'QT-2024-0003', quoteName: 'Gamma Services',
    status: 'Approved', customerName: 'Gamma Co', createdByName: 'Rachel Rep',
    totalCost: 5000, finalPrice: 6250, marginPercent: 20,
    versionNumber: 1, isFinal: true, createdAt: '2024-01-25T00:00:00Z',
  },
  {
    id: 4, quoteId: 'QT-2024-0004', quoteName: 'Delta Rejected',
    status: 'Rejected', customerName: 'Delta Inc', createdByName: 'Rachel Rep',
    totalCost: 3000, finalPrice: 3750, marginPercent: 20,
    versionNumber: 1, isFinal: false, createdAt: '2024-01-28T00:00:00Z',
  },
];

beforeEach(() => {
  mockNavigate.mockClear();
  // Default: SalesRep with full data
  mockAuthState = {
    user: { id: 3, name: 'Rachel Rep', role: 'SalesRep' },
    isSalesRep: true,
    isManager: false,
    isAdmin: false,
  };
  mockGetAll.mockResolvedValue({ data: mockQuotes });
});

// ─────────────────────────────────────────────────────────────────────────────
// SALES REP DASHBOARD
// ─────────────────────────────────────────────────────────────────────────────

describe('DashboardPage — SalesRep view', () => {
  it('renders without crashing', () => {
    render(<DashboardPage />);
    expect(document.body).toBeTruthy();
  });

  it('shows "My Quotes" heading for SalesRep', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByRole('heading', { name: /my quotes/i })).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows New Quote button', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByRole('button', { name: /new quote/i })).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows Total Quotes stat card', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByText('Total Quotes')).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows In Draft stat card', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByText('In Draft')).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows Awaiting Approval stat card', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByText('Awaiting Approval')).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows Approved stat card', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByText('Approved')).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows "Recent Activity" section', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByText('Recent Activity')).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows quote data in recent table after load', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      // quoteId may appear in multiple sections (recent + drafts)
      const els = screen.getAllByText('QT-2024-0001');
      expect(els.length).toBeGreaterThan(0);
    }, { timeout: 3000 });
  });

  it('shows quote names from API data', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      // Quote name may appear in multiple table sections
      const els = screen.getAllByText('Apex Corp Deal');
      expect(els.length).toBeGreaterThan(0);
    }, { timeout: 3000 });
  });

  it('shows status badge Draft', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      const badges = screen.getAllByText('Draft');
      expect(badges.length).toBeGreaterThan(0);
    }, { timeout: 3000 });
  });

  it('New Quote button navigates to /quotes', async () => {
    render(<DashboardPage />);
    const btn = await screen.findByRole('button', { name: /new quote/i }, { timeout: 3000 });
    fireEvent.click(btn);
    expect(mockNavigate).toHaveBeenCalledWith('/quotes');
  });

  it('View all → navigates to /quotes', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      const links = screen.getAllByText(/view all/i);
      fireEvent.click(links[0]);
      expect(mockNavigate).toHaveBeenCalledWith('/quotes');
    }, { timeout: 3000 });
  });
});

// ─────────────────────────────────────────────────────────────────────────────
// MANAGER DASHBOARD
// ─────────────────────────────────────────────────────────────────────────────

describe('DashboardPage — Manager view', () => {
  beforeEach(() => {
    mockAuthState = {
      user: { id: 2, name: 'Mike Manager', role: 'SalesManager' },
      isSalesRep: false,
      isManager: true,
      isAdmin: false,
    };
    mockGetAll.mockResolvedValue({ data: mockQuotes });
  });

  it('shows "Sales Overview" heading for Manager', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByRole('heading', { name: /sales overview/i })).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows Pending Approvals section for submitted quotes', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByText(/pending approval/i)).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows All Quotes button', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByRole('button', { name: /all quotes/i })).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows Revenue by Customer chart section', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByText(/revenue by customer/i)).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows Status Mix chart section', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByText(/status mix/i)).toBeInTheDocument();
    }, { timeout: 3000 });
  });
});

// ─────────────────────────────────────────────────────────────────────────────
// EMPTY STATE
// ─────────────────────────────────────────────────────────────────────────────

describe('DashboardPage — Empty state', () => {
  beforeEach(() => {
    mockGetAll.mockResolvedValue({ data: [] });
  });

  it('shows "No quotes yet" empty state when data is empty', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByText(/no quotes yet/i)).toBeInTheDocument();
    }, { timeout: 3000 });
  });

  it('shows Create Quote button in empty state', async () => {
    render(<DashboardPage />);
    await waitFor(() => {
      expect(screen.getByRole('button', { name: /create quote/i })).toBeInTheDocument();
    }, { timeout: 3000 });
  });
});
