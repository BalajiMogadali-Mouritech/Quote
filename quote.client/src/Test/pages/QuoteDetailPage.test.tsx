// src/Test/pages/QuoteDetailPage.test.tsx
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import QuoteDetailPage from '../../pages/QuoteDetailPage';
import { quotesApi, componentsApi } from '../../services/api';
import toast from 'react-hot-toast';

// ─── Mocks ────────────────────────────────────────────────────────────────────
vi.mock('../../services/api', () => ({
    quotesApi: {
        getById: vi.fn(),
        getVersions: vi.fn(),
        addLineItem: vi.fn(),
        removeLineItem: vi.fn(),
        createVersion: vi.fn(),
        finalize: vi.fn(),
        submit: vi.fn(),
        approve: vi.fn(),
        exportExcel: vi.fn(),
    },
    componentsApi: {
        getAll: vi.fn(),
    },
}));

vi.mock('react-hot-toast', () => ({
    default: { success: vi.fn(), error: vi.fn() },
}));

const mockNavigate = vi.fn();
vi.mock('react-router-dom', () => ({
    useParams: () => ({ id: '10' }),
    useNavigate: () => mockNavigate,
}));

const mockIsManager = vi.fn();
const mockUser = vi.fn();
vi.mock('../../context/AuthContext', () => ({
    useAuth: () => ({ user: mockUser(), isManager: mockIsManager() }),
}));

// ─── Data fixtures ────────────────────────────────────────────────────────────
const makeDraftQuote = (overrides = {}) => ({
    id: 10,
    quoteId: 'QT-001',
    quoteName: 'Alpha Project',
    versionNumber: 1,
    isFinal: false,
    status: 'Draft',
    totalCost: 1800,
    marginPercent: 25,
    marginLevel: 'Global',
    finalPrice: 2400,
    quoteDate: '2024-05-01T00:00:00Z',
    createdAt: '2024-05-01T00:00:00Z',
    createdByName: 'Alice Admin',
    approvedByName: null,
    approvalNotes: null,
    customer: {
        name: 'Acme Corp',
        contactNo: '555-0001',
        address: '123 Main St',
        isExisting: false,
        contractDetails: null,
    },
    lineItems: [
        { id: 1, componentType: 'Equipment', description: 'Crane', cost: 1500 },
        { id: 2, componentType: 'Labour', description: 'Welder', cost: 300 },
    ],
    ...overrides,
});

const mockVersions = {
    versions: [
        { id: 10, versionNumber: 1, isFinal: false, status: 'Draft', totalCost: 1800, marginPercent: 25, marginLevel: 'Global', finalPrice: 2400 },
        { id: 11, versionNumber: 2, isFinal: false, status: 'Draft', totalCost: 2000, marginPercent: 25, marginLevel: 'Global', finalPrice: 2667 },
    ],
};

const mockComponents = [
    { id: 1, componentType: 'Equipment', name: 'Drill', defaultCost: 200, isActive: true },
    { id: 2, componentType: 'Labour', name: 'Painter', defaultCost: 80, isActive: true },
    { id: 3, componentType: 'Equipment', name: 'Old Saw', defaultCost: 50, isActive: false },
];

// ─── Helpers ──────────────────────────────────────────────────────────────────
const createWrapper = () => {
    const queryClient = new QueryClient({
        defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
    });
    return ({ children }: { children: React.ReactNode }) => (
        <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
    );
};

const renderPage = () => render(<QuoteDetailPage />, { wrapper: createWrapper() });

// ─── Tests ────────────────────────────────────────────────────────────────────
describe('QuoteDetailPage', () => {

    beforeEach(() => {
        vi.clearAllMocks();
        mockIsManager.mockReturnValue(false);
        mockUser.mockReturnValue({ userId: 1, role: 'Admin', name: 'Alice Admin' });
        vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote() });
        vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [mockVersions.versions[0]] } });
        vi.mocked(componentsApi.getAll).mockResolvedValue({ data: mockComponents });
    });

    // ── Loading & error states ─────────────────────────────────────────────────
    describe('Loading and error states', () => {
        it('shows loading spinner while quote is fetching', () => {
            vi.mocked(quotesApi.getById).mockReturnValue(new Promise(() => { }));
            renderPage();
            expect(screen.getByText('Loading quote…')).toBeInTheDocument();
        });

        it('shows "Quote not found" when quote is null', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: null });
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('Quote not found')).toBeInTheDocument()
            );
        });

        it('shows Back to Quotes button when quote is not found', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: null });
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /Back to Quotes/i })).toBeInTheDocument()
            );
        });

        it('navigates to /quotes when back button is clicked on not-found screen', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: null });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Back to Quotes/i }));
            await userEvent.click(screen.getByRole('button', { name: /Back to Quotes/i }));
            expect(mockNavigate).toHaveBeenCalledWith('/quotes');
        });
    });

    // ── Rendering ──────────────────────────────────────────────────────────────
    describe('Rendering', () => {
        it('renders the quote name as heading', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('Alpha Project')).toBeInTheDocument());
        });

        it('renders quote ID and version number', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText(/QT-001 · Version 1/)).toBeInTheDocument());
        });

        it('shows ★ Final label when isFinal is true', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ isFinal: true }) });
            renderPage();
            await waitFor(() => expect(screen.getByText('★ Final')).toBeInTheDocument());
        });

        it('does not show ★ Final when isFinal is false', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByText('★ Final')).not.toBeInTheDocument();
        });

        it('renders Back to Quotes navigation link', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.getByText('Back to Quotes')).toBeInTheDocument();
        });

        it('navigates to /quotes when Back to Quotes is clicked', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Back to Quotes'));
            await userEvent.click(screen.getByText('Back to Quotes'));
            expect(mockNavigate).toHaveBeenCalledWith('/quotes');
        });
    });

    // ── Customer details ───────────────────────────────────────────────────────
    describe('Customer details', () => {
        it('renders customer name', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('Acme Corp')).toBeInTheDocument());
        });

        it('renders customer contact number', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('555-0001')).toBeInTheDocument());
        });

        it('renders customer address', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('123 Main St')).toBeInTheDocument());
        });

        it('shows "Existing Customer" badge when isExisting is true', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({
                data: makeDraftQuote({ customer: { name: 'Acme', contactNo: '555', address: 'Addr', isExisting: true, contractDetails: 'Some contract' } }),
            });
            renderPage();
            await waitFor(() => expect(screen.getByText('Existing Customer')).toBeInTheDocument());
        });

        it('shows contract details when isExisting and contractDetails present', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({
                data: makeDraftQuote({ customer: { name: 'Acme', contactNo: '555', address: 'Addr', isExisting: true, contractDetails: 'Annual retainer' } }),
            });
            renderPage();
            await waitFor(() => expect(screen.getByText('Annual retainer')).toBeInTheDocument());
        });

        it('does not show Existing Customer badge when isExisting is false', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Acme Corp'));
            expect(screen.queryByText('Existing Customer')).not.toBeInTheDocument();
        });
    });

    // ── Line items & cost bar ──────────────────────────────────────────────────
    describe('Line items', () => {
        it('renders all line item rows', async () => {
            renderPage();
            await waitFor(() => {
                expect(screen.getByText('Crane')).toBeInTheDocument();
                expect(screen.getByText('Welder')).toBeInTheDocument();
            });
        });

        it('renders item count in header', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('(2 items)')).toBeInTheDocument());
        });

        it('shows empty state when no line items', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ lineItems: [] }) });
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('No cost components yet')).toBeInTheDocument()
            );
        });

        it('renders subtotal row when items exist', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('Subtotal')).toBeInTheDocument());
        });

       
    });

    // ── Pricing summary ────────────────────────────────────────────────────────
    describe('Pricing summary', () => {
        it('renders Total Cost in sidebar', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('Total Cost')).toBeInTheDocument());
        });

        it('renders Final Price in sidebar', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('Final Price')).toBeInTheDocument());
        });

        it('renders margin percent value', async () => {
            renderPage();
            await waitFor(() => {
                const pcts = screen.getAllByText('25%');
                expect(pcts.length).toBeGreaterThan(0);
            });
        });

        it('renders margin formula note', async () => {
            renderPage();
            await waitFor(() =>
                expect(screen.getByText(/Formula: Cost ÷ \(1 − Margin%\)/)).toBeInTheDocument()
            );
        });

        it('renders marginLevel label', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('Global')).toBeInTheDocument());
        });
    });

    // ── Quote meta sidebar ─────────────────────────────────────────────────────
    describe('Quote meta', () => {
        it('renders created by name', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('Alice Admin')).toBeInTheDocument());
        });

        it('renders quote date', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('2024-05-01')).toBeInTheDocument());
        });

        it('renders created at formatted date', async () => {
            renderPage();
            await waitFor(() =>
                expect(screen.getByText(new Date('2024-05-01T00:00:00Z').toLocaleDateString())).toBeInTheDocument()
            );
        });
    });

    // ── canEdit — Add Item button visibility ───────────────────────────────────
    describe('canEdit permission', () => {
        it('shows + Add Item button for Admin on Draft quote', async () => {
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /\+ Add Item/i })).toBeInTheDocument()
            );
        });

        it('hides + Add Item button when quote is Submitted', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ status: 'Submitted' }) });
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /\+ Add Item/i })).not.toBeInTheDocument();
        });

        it('hides remove (✕) buttons when quote is not Draft', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ status: 'Approved' }) });
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            // ✕ remove buttons should not exist
            expect(screen.queryAllByRole('button', { name: '✕' }).length).toBe(0);
        });

        it('shows + Add First Item button in empty state when canEdit', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ lineItems: [] }) });
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /\+ Add First Item/i })).toBeInTheDocument()
            );
        });
    });

    // ── Add line item form ─────────────────────────────────────────────────────
    describe('Add line item form', () => {
        it('shows add item form when + Add Item is clicked', async () => {
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /\+ Add Item/i }));
            await userEvent.click(screen.getByRole('button', { name: /\+ Add Item/i }));
            expect(screen.getByPlaceholderText(/Describe the component/i)).toBeInTheDocument();
        });

        

        it('shows only active components in master list dropdown', async () => {
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /\+ Add Item/i }));
            await userEvent.click(screen.getByRole('button', { name: /\+ Add Item/i }));
            expect(screen.getByText(/Drill/)).toBeInTheDocument();
            expect(screen.getByText(/Painter/)).toBeInTheDocument();
            expect(screen.queryByText(/Old Saw/)).not.toBeInTheDocument();
        });

        it('auto-fills description and cost when a master component is selected', async () => {
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /\+ Add Item/i }));
            await userEvent.click(screen.getByRole('button', { name: /\+ Add Item/i }));

            const selects = screen.getAllByRole('combobox');
            // First select is master component list
            await userEvent.selectOptions(selects[0], '1');

            expect(screen.getByDisplayValue('Drill')).toBeInTheDocument();
            expect(screen.getByDisplayValue('200')).toBeInTheDocument();
        });

        it('shows error toast when description is empty on submit', async () => {
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /\+ Add Item/i }));
            await userEvent.click(screen.getByRole('button', { name: /\+ Add Item/i }));
            fireEvent.submit(screen.getByRole('button', { name: /Add Item/i }).closest('form')!);
            expect(toast.error).toHaveBeenCalledWith('Fill in all fields');
        });

        it('shows error toast when cost is empty on submit', async () => {
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /\+ Add Item/i }));
            await userEvent.click(screen.getByRole('button', { name: /\+ Add Item/i }));
            await userEvent.type(screen.getByPlaceholderText(/Describe the component/i), 'Some item');
            // Leave cost empty
            fireEvent.submit(screen.getByRole('button', { name: /Add Item/i }).closest('form')!);
            expect(toast.error).toHaveBeenCalledWith('Fill in all fields');
        });

        it('calls quotesApi.addLineItem with correct payload', async () => {
            vi.mocked(quotesApi.addLineItem).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /\+ Add Item/i }));
            await userEvent.click(screen.getByRole('button', { name: /\+ Add Item/i }));

            await userEvent.type(screen.getByPlaceholderText(/Describe the component/i), 'New Pump');
            await userEvent.type(screen.getByPlaceholderText('0.00'), '350');

            fireEvent.submit(screen.getByRole('button', { name: /Add Item/i }).closest('form')!);

            await waitFor(() =>
                expect(quotesApi.addLineItem).toHaveBeenCalledWith(10,
                    expect.objectContaining({ description: 'New Pump', cost: 350 })
                )
            );
        });

        it('shows success toast and hides form after add', async () => {
            vi.mocked(quotesApi.addLineItem).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /\+ Add Item/i }));
            await userEvent.click(screen.getByRole('button', { name: /\+ Add Item/i }));

            await userEvent.type(screen.getByPlaceholderText(/Describe the component/i), 'New Pump');
            await userEvent.type(screen.getByPlaceholderText('0.00'), '350');
            fireEvent.submit(screen.getByRole('button', { name: /Add Item/i }).closest('form')!);

            await waitFor(() => {
                expect(toast.success).toHaveBeenCalledWith('Line item added');
                expect(screen.queryByPlaceholderText(/Describe the component/i)).not.toBeInTheDocument();
            });
        });

        it('shows error toast when addLineItem fails', async () => {
            vi.mocked(quotesApi.addLineItem).mockRejectedValue({
                response: { data: { message: 'Add failed' } },
            });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /\+ Add Item/i }));
            await userEvent.click(screen.getByRole('button', { name: /\+ Add Item/i }));
            await userEvent.type(screen.getByPlaceholderText(/Describe the component/i), 'X');
            await userEvent.type(screen.getByPlaceholderText('0.00'), '100');
            fireEvent.submit(screen.getByRole('button', { name: /Add Item/i }).closest('form')!);
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Add failed'));
        });
    });

    // ── Remove line item ───────────────────────────────────────────────────────
    describe('Remove line item', () => {
        it('calls quotesApi.removeLineItem with correct ids when ✕ is clicked', async () => {
            vi.mocked(quotesApi.removeLineItem).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            const removeButtons = screen.getAllByRole('button', { name: '✕' });
            await userEvent.click(removeButtons[0]);
            await waitFor(() =>
                expect(quotesApi.removeLineItem).toHaveBeenCalledWith(10, 1)
            );
        });

        it('shows success toast after removing item', async () => {
            vi.mocked(quotesApi.removeLineItem).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByRole('button', { name: '✕' })[0]);
            await waitFor(() => expect(toast.success).toHaveBeenCalledWith('Item removed'));
        });
    });

    // ── Action buttons — Draft status ──────────────────────────────────────────
    describe('Action buttons — Draft', () => {
        it('shows Create New Version button on Draft quote', async () => {
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /Create New Version/i })).toBeInTheDocument()
            );
        });

        it('shows Mark as Final Version button when not final', async () => {
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /Mark as Final Version/i })).toBeInTheDocument()
            );
        });

        it('hides Mark as Final when isFinal is true', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ isFinal: true }) });
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /Mark as Final Version/i })).not.toBeInTheDocument();
        });

        it('shows Submit for Approval when Draft, isFinal, and has line items', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ isFinal: true }) });
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /Submit for Approval/i })).toBeInTheDocument()
            );
        });

        it('does not show Submit when not final', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /Submit for Approval/i })).not.toBeInTheDocument();
        });

        it('does not show Submit when line items are empty', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ isFinal: true, lineItems: [] }) });
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /Submit for Approval/i })).not.toBeInTheDocument();
        });
    });

    // ── Create Version mutation ────────────────────────────────────────────────
    describe('Create Version', () => {
        it('calls quotesApi.createVersion and navigates to new quote', async () => {
            vi.mocked(quotesApi.createVersion).mockResolvedValue({ data: { id: 11 } });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Create New Version/i }));
            await userEvent.click(screen.getByRole('button', { name: /Create New Version/i }));
            await waitFor(() => {
                expect(quotesApi.createVersion).toHaveBeenCalledWith(10);
                expect(mockNavigate).toHaveBeenCalledWith('/quotes/11');
                expect(toast.success).toHaveBeenCalledWith('New version created');
            });
        });

        it('disables button while version creation is pending', async () => {
            vi.mocked(quotesApi.createVersion).mockReturnValue(new Promise(() => { }));
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Create New Version/i }));
            await userEvent.click(screen.getByRole('button', { name: /Create New Version/i }));
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /Creating/i })).toBeDisabled()
            );
        });
    });

    // ── Finalize mutation ──────────────────────────────────────────────────────
    describe('Finalize', () => {
        it('calls quotesApi.finalize and shows success toast', async () => {
            vi.mocked(quotesApi.finalize).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Mark as Final Version/i }));
            await userEvent.click(screen.getByRole('button', { name: /Mark as Final Version/i }));
            await waitFor(() => {
                expect(quotesApi.finalize).toHaveBeenCalledWith(10);
                expect(toast.success).toHaveBeenCalledWith('Marked as final version');
            });
        });

        it('shows error toast when finalize fails', async () => {
            vi.mocked(quotesApi.finalize).mockRejectedValue({
                response: { data: { message: 'Finalize failed' } },
            });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Mark as Final Version/i }));
            await userEvent.click(screen.getByRole('button', { name: /Mark as Final Version/i }));
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Finalize failed'));
        });
    });

    // ── Submit mutation ────────────────────────────────────────────────────────
    describe('Submit for Approval', () => {
        it('calls quotesApi.submit and shows success toast', async () => {
            vi.mocked(quotesApi.submit).mockResolvedValue({ data: {} });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ isFinal: true }) });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Submit for Approval/i }));
            await userEvent.click(screen.getByRole('button', { name: /Submit for Approval/i }));
            await waitFor(() => {
                expect(quotesApi.submit).toHaveBeenCalledWith(10);
                expect(toast.success).toHaveBeenCalledWith('Submitted for approval');
            });
        });

        it('shows error toast when submit fails', async () => {
            vi.mocked(quotesApi.submit).mockRejectedValue({
                response: { data: { message: 'Submit failed' } },
            });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ isFinal: true }) });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Submit for Approval/i }));
            await userEvent.click(screen.getByRole('button', { name: /Submit for Approval/i }));
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Submit failed'));
        });
    });

    // ── Approve / Reject (Manager) ─────────────────────────────────────────────
    describe('Approve / Reject', () => {
        beforeEach(() => {
            mockIsManager.mockReturnValue(true);
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ status: 'Submitted' }) });
        });

        it('shows Review & Decide button for managers on Submitted quote', async () => {
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /Review & Decide/i })).toBeInTheDocument()
            );
        });

        it('does not show Review & Decide for non-managers', async () => {
            mockIsManager.mockReturnValue(false);
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /Review & Decide/i })).not.toBeInTheDocument();
        });

        it('shows Approve and Reject buttons after clicking Review & Decide', async () => {
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.click(screen.getByRole('button', { name: /Review & Decide/i }));
            expect(screen.getByRole('button', { name: /✓ Approve/i })).toBeInTheDocument();
            expect(screen.getByRole('button', { name: /✕ Reject/i })).toBeInTheDocument();
        });

        it('calls quotesApi.approve with Approve action', async () => {
            vi.mocked(quotesApi.approve).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.click(screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve/i }));
            await waitFor(() =>
                expect(quotesApi.approve).toHaveBeenCalledWith(10, { action: 'Approve', notes: '' })
            );
        });

        it('calls quotesApi.approve with Reject action', async () => {
            vi.mocked(quotesApi.approve).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.click(screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.click(screen.getByRole('button', { name: /✕ Reject/i }));
            await waitFor(() =>
                expect(quotesApi.approve).toHaveBeenCalledWith(10, { action: 'Reject', notes: '' })
            );
        });

        it('includes notes in approve payload', async () => {
            vi.mocked(quotesApi.approve).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.click(screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.type(screen.getByPlaceholderText(/Notes \(optional\)/i), 'Looks good');
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve/i }));
            await waitFor(() =>
                expect(quotesApi.approve).toHaveBeenCalledWith(10, { action: 'Approve', notes: 'Looks good' })
            );
        });

        it('shows success toast after approve', async () => {
            vi.mocked(quotesApi.approve).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.click(screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve/i }));
            await waitFor(() => expect(toast.success).toHaveBeenCalledWith('Quote Approved'));
        });

        

        it('shows error toast when approve fails', async () => {
            vi.mocked(quotesApi.approve).mockRejectedValue({
                response: { data: { message: 'Approval error' } },
            });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.click(screen.getByRole('button', { name: /Review & Decide/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve/i }));
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Approval error'));
        });
    });

    // ── Export ─────────────────────────────────────────────────────────────────
    describe('Export to Excel', () => {
        it('shows Export to Excel button when status is Approved', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ status: 'Approved' }) });
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /Export to Excel/i })).toBeInTheDocument()
            );
        });

        it('shows Export to Excel button when status is Finalized', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ status: 'Finalized' }) });
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /Export to Excel/i })).toBeInTheDocument()
            );
        });

        it('does not show Export button on Draft quote', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /Export to Excel/i })).not.toBeInTheDocument();
        });

        

        it('shows error toast when export fails', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDraftQuote({ status: 'Approved' }) });
            vi.mocked(quotesApi.exportExcel).mockRejectedValue(new Error('Export failed'));
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Export to Excel/i }));
            await userEvent.click(screen.getByRole('button', { name: /Export to Excel/i }));
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Export failed'));
        });
    });

    // ── Version history ────────────────────────────────────────────────────────
    describe('Version history', () => {
        it('shows Compare Versions button when multiple versions exist', async () => {
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: mockVersions });
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /Compare Versions/i })).toBeInTheDocument()
            );
        });

        it('hides Compare Versions button when only one version exists', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /Compare Versions/i })).not.toBeInTheDocument();
        });

        it('renders version history table when multiple versions exist', async () => {
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: mockVersions });
            renderPage();
            await waitFor(() => expect(screen.getByText('Version History')).toBeInTheDocument());
        });

        it('navigates to compare page when Compare Versions is clicked', async () => {
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: mockVersions });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /Compare Versions/i }));
            await userEvent.click(screen.getAllByRole('button', { name: /Compare Versions/i })[0]);
            expect(mockNavigate).toHaveBeenCalledWith('/quotes/10/compare');
        });

        it('navigates to a different version when version row is clicked', async () => {
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: mockVersions });
            renderPage();
            await waitFor(() => screen.getByText('Version History'));
            // Click V2 row (id: 11, not current)
            await userEvent.click(screen.getByText('View →'));
            expect(mockNavigate).toHaveBeenCalledWith('/quotes/11');
        });

        it('marks current version row with (current) label', async () => {
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: mockVersions });
            renderPage();
            await waitFor(() => expect(screen.getByText('(current)')).toBeInTheDocument());
        });
    });

    // ── Approval info display ──────────────────────────────────────────────────
    describe('Approval info', () => {
        it('shows approvedByName when present', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({
                data: makeDraftQuote({
                    status: 'Approved',
                    approvedByName: 'Bob Manager',
                    approvalNotes: 'All good',
                }),
            });
            renderPage();
            await waitFor(() => expect(screen.getByText('Bob Manager')).toBeInTheDocument());
        });

        it('shows approvalNotes when present', async () => {
            vi.mocked(quotesApi.getById).mockResolvedValue({
                data: makeDraftQuote({
                    status: 'Approved',
                    approvedByName: 'Bob Manager',
                    approvalNotes: 'All good',
                }),
            });
            renderPage();
            await waitFor(() => expect(screen.getByText(/"All good"/)).toBeInTheDocument());
        });

        it('does not show approval section when approvedByName is null', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByText('Bob Manager')).not.toBeInTheDocument();
        });
    });
});