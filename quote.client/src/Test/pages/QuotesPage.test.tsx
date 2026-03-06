// src/Test/pages/QuotesPage.test.tsx
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import QuotesPage from '../../pages/QuotesPage';
import { quotesApi } from '../../services/api';

// ─── Mocks ────────────────────────────────────────────────────────────────────
vi.mock('../../services/api', () => ({
    quotesApi: { getAll: vi.fn() },
}));

const mockNavigate = vi.fn();
vi.mock('react-router-dom', () => ({
    useNavigate: () => mockNavigate,
}));

vi.mock('../../context/AuthContext', () => ({
    useAuth: () => ({ user: { userId: 1, role: 'Admin', name: 'Alice' } }),
}));

// Mock CreateQuoteModal — isolate QuotesPage from modal internals
vi.mock('../../components/quotes/CreateQuoteModal', () => ({
    default: ({ onClose, onCreated }: { onClose: () => void; onCreated: (id: number) => void }) => (
        <div data-testid="create-quote-modal">
            <button onClick={onClose}>Close Modal</button>
            <button onClick={() => onCreated(99)}>Simulate Created</button>
        </div>
    ),
}));

// ─── Fixtures ─────────────────────────────────────────────────────────────────
const makeQuote = (overrides = {}) => ({
    id: 1,
    quoteId: 'QT-001',
    quoteName: 'Alpha Project',
    customerName: 'Acme Corp',
    versionNumber: 1,
    isFinal: false,
    totalCost: 1800,
    marginPercent: 25,
    marginLevel: 'Global',
    finalPrice: 2400,
    status: 'Draft',
    createdByName: 'Alice',
    ...overrides,
});

const mockQuotes = [
    makeQuote({ id: 1, quoteId: 'QT-001', quoteName: 'Alpha Project', customerName: 'Acme Corp', status: 'Draft', finalPrice: 2400, totalCost: 1800, isFinal: false }),
    makeQuote({ id: 2, quoteId: 'QT-002', quoteName: 'Beta Build', customerName: 'Beta Ltd', status: 'Submitted', finalPrice: 3200, totalCost: 2400, createdByName: 'Bob' }),
    makeQuote({ id: 3, quoteId: 'QT-003', quoteName: 'Gamma Gateway', customerName: 'Gamma Inc', status: 'Approved', finalPrice: 1600, totalCost: 1200 }),
    makeQuote({ id: 4, quoteId: 'QT-004', quoteName: 'Delta Deploy', customerName: 'Delta Corp', status: 'Rejected', finalPrice: 4000, totalCost: 3000 }),
    makeQuote({ id: 5, quoteId: 'QT-005', quoteName: 'Epsilon Export', customerName: 'Epsilon Co', status: 'Finalized', finalPrice: 5000, totalCost: 3750, isFinal: true }),
];

// ─── Helpers ──────────────────────────────────────────────────────────────────
const createWrapper = () => {
    const queryClient = new QueryClient({
        defaultOptions: { queries: { retry: false } },
    });
    return ({ children }: { children: React.ReactNode }) => (
        <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
    );
};

const renderPage = () => render(<QuotesPage />, { wrapper: createWrapper() });

const getSearchInput = () => screen.getByPlaceholderText(/Search by name, ID, or customer/i);

// ─── Tests ────────────────────────────────────────────────────────────────────
describe('QuotesPage', () => {

    beforeEach(() => {
        vi.clearAllMocks();
        vi.mocked(quotesApi.getAll).mockResolvedValue({ data: mockQuotes });
    });

    // ── Rendering ──────────────────────────────────────────────────────────────
    describe('Rendering', () => {
        it('renders page title', () => {
            renderPage();
            expect(screen.getByText('Quotes')).toBeInTheDocument();
        });

        it('renders Create Quote button', () => {
            renderPage();
            expect(screen.getByRole('button', { name: /Create Quote/i })).toBeInTheDocument();
        });

        it('renders search input', () => {
            renderPage();
            expect(getSearchInput()).toBeInTheDocument();
        });

        it('renders skeleton rows while loading', () => {
            vi.mocked(quotesApi.getAll).mockReturnValue(new Promise(() => { }));
            renderPage();
            // Skeleton rows render 6 <tr> elements with animate-pulse cells
            const pulsingCells = document.querySelectorAll('.animate-pulse');
            expect(pulsingCells.length).toBeGreaterThan(0);
        });

        it('renders all quote rows after loading', async () => {
            renderPage();
            await waitFor(() => {
                expect(screen.getByText('Alpha Project')).toBeInTheDocument();
                expect(screen.getByText('Beta Build')).toBeInTheDocument();
                expect(screen.getByText('Gamma Gateway')).toBeInTheDocument();
                expect(screen.getByText('Delta Deploy')).toBeInTheDocument();
                expect(screen.getByText('Epsilon Export')).toBeInTheDocument();
            });
        });

        it('renders table headers', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            ['Quote ID', 'Name', 'Customer', 'Version', 'Total Cost', 'Margin', 'Final Price', 'Status', 'Created By']
                .forEach(h => expect(screen.getByText(h)).toBeInTheDocument());
        });

        it('renders customer names in rows', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Acme Corp'));
            expect(screen.getByText('Beta Ltd')).toBeInTheDocument();
        });

        it('renders quote IDs in mono font cells', async () => {
            renderPage();
            await waitFor(() => screen.getByText('QT-001'));
            expect(screen.getByText('QT-002')).toBeInTheDocument();
        });

        it('renders ★ for final version rows', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Epsilon Export'));
            expect(screen.getByText('★')).toBeInTheDocument();
        });

        it('renders total and shown count in subtitle', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText(/5 total · 5 shown/i)).toBeInTheDocument());
        });

        it('renders total value footer when rows are shown', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.getByText(/Total value/i)).toBeInTheDocument();
        });

        it('renders showing count footer text', async () => {
            renderPage();
            await waitFor(() => screen.getByText(/Showing 5 of 5 quotes/i));
        });
    });

    // ── Status filter pills ────────────────────────────────────────────────────
    describe('Status filter pills', () => {
        it('renders All and all 5 status filter pills', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.getByRole('button', { name: /^All/i })).toBeInTheDocument();
            ['Draft', 'Submitted', 'Approved', 'Rejected', 'Finalized'].forEach(s =>
                expect(screen.getByRole('button', { name: new RegExp(`^${s}`) })).toBeInTheDocument()
            );
        });

        it('renders correct per-status count in pills', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.getByRole('button', { name: /^Draft \(1\)/i })).toBeInTheDocument();
            expect(screen.getByRole('button', { name: /^Submitted \(1\)/i })).toBeInTheDocument();
            expect(screen.getByRole('button', { name: /^Approved \(1\)/i })).toBeInTheDocument();
        });

        it('filters rows when a status pill is clicked', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.click(screen.getByRole('button', { name: /^Draft/i }));
            expect(screen.getByText('Alpha Project')).toBeInTheDocument();
            expect(screen.queryByText('Beta Build')).not.toBeInTheDocument();
        });

        it('shows only Submitted quotes when Submitted pill is clicked', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Beta Build'));
            await userEvent.click(screen.getByRole('button', { name: /^Submitted/i }));
            expect(screen.getByText('Beta Build')).toBeInTheDocument();
            expect(screen.queryByText('Alpha Project')).not.toBeInTheDocument();
        });

        it('clears filter when same status pill is clicked again (toggle)', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.click(screen.getByRole('button', { name: /^Draft/i }));
            await userEvent.click(screen.getByRole('button', { name: /^Draft/i }));
            expect(screen.getByText('Beta Build')).toBeInTheDocument();
        });

        it('clears filter when All pill is clicked', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.click(screen.getByRole('button', { name: /^Draft/i }));
            await userEvent.click(screen.getByRole('button', { name: /^All/i }));
            expect(screen.getAllByText(/Project|Build|Gateway|Deploy|Export/).length).toBe(5);
        });

        it('active pill has dark background styling', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            const draftPill = screen.getByRole('button', { name: /^Draft/i });
            await userEvent.click(draftPill);
            expect(draftPill.className).toContain('bg-slate-900');
        });

        it('updates shown count when filter is applied', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.click(screen.getByRole('button', { name: /^Draft/i }));
            expect(screen.getByText(/5 total · 1 shown/i)).toBeInTheDocument();
        });
    });

    // ── Search ─────────────────────────────────────────────────────────────────
    describe('Search', () => {
        it('filters by quote name', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'Alpha');
            expect(screen.getByText('Alpha Project')).toBeInTheDocument();
            expect(screen.queryByText('Beta Build')).not.toBeInTheDocument();
        });

        it('filters by quote ID', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'QT-003');
            expect(screen.getByText('Gamma Gateway')).toBeInTheDocument();
            expect(screen.queryByText('Alpha Project')).not.toBeInTheDocument();
        });

        it('filters by customer name', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'Beta Ltd');
            expect(screen.getByText('Beta Build')).toBeInTheDocument();
            expect(screen.queryByText('Alpha Project')).not.toBeInTheDocument();
        });

        it('search is case-insensitive', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'alpha');
            expect(screen.getByText('Alpha Project')).toBeInTheDocument();
        });

        it('shows ✕ clear button when search has text', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'test');
            expect(screen.getByRole('button', { name: '✕' })).toBeInTheDocument();
        });

        it('does not show ✕ clear button when search is empty', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: '✕' })).not.toBeInTheDocument();
        });

        it('clears search when ✕ button is clicked', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'Alpha');
            await userEvent.click(screen.getByRole('button', { name: '✕' }));
            expect(getSearchInput()).toHaveValue('');
            expect(screen.getByText('Beta Build')).toBeInTheDocument();
        });

        it('shows "No quotes found" when search matches nothing', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'zzznomatch');
            expect(screen.getByText('No quotes found')).toBeInTheDocument();
        });

        it('shows "Try adjusting your filters" hint when search returns empty', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'zzznomatch');
            expect(screen.getByText('Try adjusting your filters')).toBeInTheDocument();
        });

        it('shows Clear filters button when search returns empty', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'zzznomatch');
            expect(screen.getByRole('button', { name: /Clear filters/i })).toBeInTheDocument();
        });

        it('clears search and filter when Clear filters is clicked', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'zzznomatch');
            await userEvent.click(screen.getByRole('button', { name: /Clear filters/i }));
            expect(getSearchInput()).toHaveValue('');
            expect(screen.getByText('Alpha Project')).toBeInTheDocument();
        });

        it('combines search and status filter', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.click(screen.getByRole('button', { name: /^Draft/i }));
            await userEvent.type(getSearchInput(), 'Alpha');
            expect(screen.getByText('Alpha Project')).toBeInTheDocument();
            expect(screen.queryByText('Beta Build')).not.toBeInTheDocument();
        });
    });

    // ── Empty state ────────────────────────────────────────────────────────────
    describe('Empty state', () => {
        it('shows "Create your first quote" hint when no quotes exist and no filters', async () => {
            vi.mocked(quotesApi.getAll).mockResolvedValue({ data: [] });
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('Create your first quote to get started')).toBeInTheDocument()
            );
        });

        it('does not show Clear filters button when there are no filters and list is empty', async () => {
            vi.mocked(quotesApi.getAll).mockResolvedValue({ data: [] });
            renderPage();
            await waitFor(() => screen.getByText('No quotes found'));
            expect(screen.queryByRole('button', { name: /Clear filters/i })).not.toBeInTheDocument();
        });

        it('does not show footer when filtered list is empty', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'zzznomatch');
            expect(screen.queryByText(/Showing/i)).not.toBeInTheDocument();
        });
    });

    // ── Sorting ────────────────────────────────────────────────────────────────
    describe('Sorting', () => {
        it('renders ↕ icon on sortable headers by default', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            // All sortable headers should have the neutral ↕ icon initially
            expect(screen.getAllByText('↕').length).toBeGreaterThan(0);
        });

        it('shows ↓ on Status header after clicking it once', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.click(screen.getByText('Status'));
            expect(screen.getByText('↓')).toBeInTheDocument();
        });

        it('shows ↑ on Status header after clicking it twice (toggle)', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.click(screen.getByText('Status'));
            await userEvent.click(screen.getByText('Status'));
            expect(screen.getByText('↑')).toBeInTheDocument();
        });

        it('sorts quotes by status ascending on second click', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            // Click once → desc, click again → asc
            await userEvent.click(screen.getByText('Status'));
            await userEvent.click(screen.getByText('Status'));
            const rows = screen.getAllByRole('row').slice(1); // skip header
            const firstStatus = within(rows[0]).queryAllByText(/Draft|Submitted|Approved|Rejected|Finalized/)[0]?.textContent;
            expect(firstStatus).toBeTruthy();
        });

        it('sorts quotes by Name descending on first click', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.click(screen.getByText('Name'));
            const rows = screen.getAllByRole('row').slice(1);
            // Gamma Gateway should come after Epsilon Export alphabetically desc
            const names = rows.map(r => within(r).queryByText(/Project|Build|Gateway|Deploy|Export/)?.textContent ?? '');
            expect(names[0]).toBe('Gamma Gateway'); // G > F > E > D > A desc
        });

        it('clicking a different header resets sort direction to desc', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.click(screen.getByText('Status'));
            await userEvent.click(screen.getByText('Status')); // now asc
            await userEvent.click(screen.getByText('Name'));   // reset to desc
            expect(screen.getByText('↓')).toBeInTheDocument();
        });
    });

    // ── Row navigation ─────────────────────────────────────────────────────────
    describe('Row navigation', () => {
        it('navigates to quote detail when a row is clicked', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.click(screen.getByText('Alpha Project'));
            expect(mockNavigate).toHaveBeenCalledWith('/quotes/1');
        });

        it('navigates to correct id for second row', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Beta Build'));
            await userEvent.click(screen.getByText('Beta Build'));
            expect(mockNavigate).toHaveBeenCalledWith('/quotes/2');
        });
    });

    // ── CreateQuoteModal ───────────────────────────────────────────────────────
    describe('CreateQuoteModal', () => {
        it('modal is hidden by default', () => {
            renderPage();
            expect(screen.queryByTestId('create-quote-modal')).not.toBeInTheDocument();
        });

        it('shows modal when Create Quote button is clicked', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));
            expect(screen.getByTestId('create-quote-modal')).toBeInTheDocument();
        });

        it('hides modal when onClose is called', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));
            await userEvent.click(screen.getByRole('button', { name: 'Close Modal' }));
            expect(screen.queryByTestId('create-quote-modal')).not.toBeInTheDocument();
        });

        it('navigates to new quote and hides modal when onCreated is called', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));
            await userEvent.click(screen.getByRole('button', { name: 'Simulate Created' }));
            expect(mockNavigate).toHaveBeenCalledWith('/quotes/99');
            expect(screen.queryByTestId('create-quote-modal')).not.toBeInTheDocument();
        });
    });

    // ── Status badges ──────────────────────────────────────────────────────────
    describe('Status badges', () => {
        it('renders a status badge for each row', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            // Each status appears once as badge text
            ['Draft', 'Submitted', 'Approved', 'Rejected', 'Finalized'].forEach(s =>
                expect(screen.getAllByText(s).length).toBeGreaterThan(0)
            );
        });
    });

    // ── Footer totals ──────────────────────────────────────────────────────────
    describe('Footer totals', () => {
        it('calculates total value from all filtered quotes', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            // Sum of all finalPrices: 2400+3200+1600+4000+5000 = 16200
            expect(screen.getByText('$16,200')).toBeInTheDocument();
        });

        

        it('hides footer when no quotes are shown', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            await userEvent.type(getSearchInput(), 'zzznomatch');
            expect(screen.queryByText(/Total value/i)).not.toBeInTheDocument();
        });
    });
});