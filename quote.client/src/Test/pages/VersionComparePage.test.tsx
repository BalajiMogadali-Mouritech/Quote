// src/Test/pages/VersionComparePage.test.tsx
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import VersionComparePage from '../../pages/VersionComparePage';
import { quotesApi } from '../../services/api';
import toast from 'react-hot-toast';

// ─── Mocks ────────────────────────────────────────────────────────────────────
vi.mock('../../services/api', () => ({
    quotesApi: {
        getVersions: vi.fn(),
        getById: vi.fn(),
        finalize: vi.fn(),
        submit: vi.fn(),
        approve: vi.fn(),
        exportExcel: vi.fn(),
    },
}));

vi.mock('react-hot-toast', () => ({
    default: { success: vi.fn(), error: vi.fn() },
}));

const mockNavigate = vi.fn();
const mockIsManager = vi.fn();

vi.mock('react-router-dom', () => ({
    useParams: () => ({ id: '10' }),
    useNavigate: () => mockNavigate,
}));

vi.mock('../../context/AuthContext', () => ({
    useAuth: () => ({ isManager: mockIsManager() }),
}));

// ─── Fixtures ─────────────────────────────────────────────────────────────────
const makeVersion = (overrides = {}) => ({
    id: 10,
    quoteId: 'QT-001',
    versionNumber: 1,
    totalCost: 1800,
    marginPercent: 25,
    marginLevel: 'Global',
    finalPrice: 2400,
    isFinal: false,
    status: 'Draft',
    ...overrides,
});

const makeDetail = (id: number, overrides = {}) => ({
    id,
    quoteName: 'Alpha Project',
    customer: { name: 'Acme Corp' },
    lineItems: [
        { id: 1, componentType: 'Equipment', description: 'Crane', cost: 1500 },
        { id: 2, componentType: 'Labour', description: 'Welder', cost: 300 },
    ],
    ...overrides,
});

// Two-version scenario (most tests use this)
const v1 = makeVersion({ id: 10, versionNumber: 1, totalCost: 1800, finalPrice: 2400 });
const v2 = makeVersion({ id: 11, versionNumber: 2, totalCost: 2000, finalPrice: 2667 });

const twoVersionsData = { versions: [v1, v2] };
const twoVersionDetails = [makeDetail(10), makeDetail(11)];

// ─── Helpers ──────────────────────────────────────────────────────────────────
const createWrapper = () => {
    const queryClient = new QueryClient({
        defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
    });
    return ({ children }: { children: React.ReactNode }) => (
        <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
    );
};

const renderPage = () => render(<VersionComparePage />, { wrapper: createWrapper() });

const setupTwoVersions = () => {
    vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: twoVersionsData });
    vi.mocked(quotesApi.getById)
        .mockResolvedValueOnce({ data: twoVersionDetails[0] })
        .mockResolvedValueOnce({ data: twoVersionDetails[1] });
};

// ─── Tests ────────────────────────────────────────────────────────────────────
describe('VersionComparePage', () => {

    beforeEach(() => {
        vi.clearAllMocks();
        mockIsManager.mockReturnValue(false);
    });

    // ── Loading & empty states ─────────────────────────────────────────────────
    describe('Loading and empty states', () => {
        it('shows loading text while versions are fetching', () => {
            vi.mocked(quotesApi.getVersions).mockReturnValue(new Promise(() => { }));
            renderPage();
            expect(screen.getByText('Loading versions…')).toBeInTheDocument();
        });

        it('shows "No versions found" when versions list is empty', async () => {
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [] } });
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('No versions found.')).toBeInTheDocument()
            );
        });
    });

    // ── Header rendering ───────────────────────────────────────────────────────
    describe('Header', () => {
        it('renders the quote name from version details', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('Alpha Project')).toBeInTheDocument()
            );
        });

        it('renders the customer name', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('Acme Corp')).toBeInTheDocument()
            );
        });

        it('renders the version count', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('2 versions')).toBeInTheDocument()
            );
        });

        it('renders Back to Quote navigation button', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('← Back to Quote')).toBeInTheDocument()
            );
        });

        it('navigates back to quote detail when Back to Quote is clicked', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('← Back to Quote'));
            await userEvent.click(screen.getByText('← Back to Quote'));
            expect(mockNavigate).toHaveBeenCalledWith('/quotes/10');
        });

        it('shows Final version badge when a version is marked final', async () => {
            const finalV1 = makeVersion({ id: 10, versionNumber: 1, isFinal: true });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [finalV1] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('★ V1')).toBeInTheDocument()
            );
        });

        it('does not show Final badge when no version is marked final', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByText('★ V1')).not.toBeInTheDocument();
        });
    });

    // ── Comparison table ───────────────────────────────────────────────────────
    describe('Side-by-Side Comparison table', () => {
        it('renders the comparison table heading', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('Side-by-Side Comparison')).toBeInTheDocument()
            );
        });

        it('renders baseline note text', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() =>
                expect(screen.getByText(/differences relative to V1/i)).toBeInTheDocument()
            );
        });

        it('renders a column header for each version', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.getAllByText(/^V\d+$/).length).toBeGreaterThanOrEqual(2);
        });

        

        it('renders status badges in version column headers', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            const draftBadges = screen.getAllByText('Draft');
            expect(draftBadges.length).toBeGreaterThanOrEqual(2);
        });

        it('highlights current version column with blue background', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            // Current version id is 10 → V1 column should have bg-blue-50 class on its th
            const v1Header = screen.getAllByText(/^V1$/)[0].closest('th');
            expect(v1Header?.className).toContain('bg-blue-50');
        });

        it('shows ★ in version header when version is final', async () => {
            const finalV1 = makeVersion({ id: 10, versionNumber: 1, isFinal: true });
            const normalV2 = makeVersion({ id: 11, versionNumber: 2 });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [finalV1, normalV2] } });
            vi.mocked(quotesApi.getById)
                .mockResolvedValueOnce({ data: makeDetail(10) })
                .mockResolvedValueOnce({ data: makeDetail(11) });
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.getAllByText('★').length).toBeGreaterThan(0);
        });
    });

    // ── DiffCell behaviour ─────────────────────────────────────────────────────
    describe('DiffCell — diff indicators', () => {
        

       

        it('does not show diff indicator for V1 (baseline)', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            // V1 total cost is shown without diff badge
            expect(screen.queryAllByText('▲').length + screen.queryAllByText('▼').length).toBeLessThan(4);
        });

        it('shows — for Final Version when version is not final', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Final Version'));
            expect(screen.getAllByText('—').length).toBeGreaterThan(0);
        });

        it('shows ★ Yes when version is final in Final Version row', async () => {
            const finalV2 = makeVersion({ id: 11, versionNumber: 2, isFinal: true });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [v1, finalV2] } });
            vi.mocked(quotesApi.getById)
                .mockResolvedValueOnce({ data: makeDetail(10) })
                .mockResolvedValueOnce({ data: makeDetail(11) });
            renderPage();
            await waitFor(() => expect(screen.getByText('★ Yes')).toBeInTheDocument());
        });
    });

    // ── Margin Level badge styling ─────────────────────────────────────────────
    describe('Margin Level badge styling', () => {
        it('Global margin level has red styling', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            const globalBadges = screen.getAllByText('Global');
            expect(globalBadges[0].className).toContain('text-red-600');
        });

        it('Group margin level has blue styling', async () => {
            const groupV1 = makeVersion({ id: 10, marginLevel: 'Group' });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [groupV1] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            const groupBadge = screen.getAllByText('Group')[0];
            expect(groupBadge.className).toContain('text-blue-600');
        });

        it('Individual margin level has green styling', async () => {
            const indV1 = makeVersion({ id: 10, marginLevel: 'Individual' });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [indV1] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            const indBadge = screen.getAllByText('Individual')[0];
            expect(indBadge.className).toContain('text-green-700');
        });
    });

    // ── View Detail navigation ─────────────────────────────────────────────────
    describe('View Detail navigation', () => {
        it('renders a View Detail → button for each version', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.getAllByText('View Detail →')).toHaveLength(2);
        });

        it('navigates to correct quote detail when View Detail is clicked', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            const viewButtons = screen.getAllByText('View Detail →');
            await userEvent.click(viewButtons[1]); // V2 → id 11
            expect(mockNavigate).toHaveBeenCalledWith('/quotes/11');
        });
    });

    // ── Set as Final (finalize) ────────────────────────────────────────────────
    describe('Set as Final', () => {
        it('shows ★ Set as Final button for Draft non-final versions', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.getAllByText('★ Set as Final').length).toBeGreaterThanOrEqual(1);
        });

        it('does not show ★ Set as Final for versions that are already final', async () => {
            const finalV1 = makeVersion({ id: 10, versionNumber: 1, isFinal: true });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [finalV1] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByText('★ Set as Final')).not.toBeInTheDocument();
        });

        it('does not show ★ Set as Final for non-Draft versions', async () => {
            const submittedV = makeVersion({ id: 10, status: 'Submitted' });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [submittedV] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByText('★ Set as Final')).not.toBeInTheDocument();
        });

       
        
    });

    // ── Submit for Approval ────────────────────────────────────────────────────
    describe('Submit for Approval', () => {
        it('shows 📤 Submit button for Draft + isFinal versions', async () => {
            const finalV = makeVersion({ id: 10, isFinal: true });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [finalV] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /📤 Submit/i })).toBeInTheDocument()
            );
        });

        it('does not show Submit button for non-final Draft versions', async () => {
            setupTwoVersions(); // both non-final
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /📤 Submit/i })).not.toBeInTheDocument();
        });

        it('calls quotesApi.submit with correct version id', async () => {
            vi.mocked(quotesApi.submit).mockResolvedValue({ data: {} });
            const finalV = makeVersion({ id: 10, isFinal: true });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [finalV] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /📤 Submit/i }));
            await userEvent.click(screen.getByRole('button', { name: /📤 Submit/i }));
            await waitFor(() => expect(quotesApi.submit).toHaveBeenCalledWith(10));
        });

        it('shows success toast after submit', async () => {
            vi.mocked(quotesApi.submit).mockResolvedValue({ data: {} });
            const finalV = makeVersion({ id: 10, isFinal: true });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [finalV] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /📤 Submit/i }));
            await userEvent.click(screen.getByRole('button', { name: /📤 Submit/i }));
            await waitFor(() =>
                expect(toast.success).toHaveBeenCalledWith('Submitted for approval')
            );
        });

        it('shows error toast when submit fails', async () => {
            vi.mocked(quotesApi.submit).mockRejectedValue({
                response: { data: { message: 'Submit error' } },
            });
            const finalV = makeVersion({ id: 10, isFinal: true });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [finalV] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /📤 Submit/i }));
            await userEvent.click(screen.getByRole('button', { name: /📤 Submit/i }));
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Submit error'));
        });
    });

    // ── Approve / Reject ───────────────────────────────────────────────────────
    describe('Approve / Reject (Manager)', () => {
        const submittedVersion = makeVersion({ id: 10, status: 'Submitted' });

        beforeEach(() => {
            mockIsManager.mockReturnValue(true);
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [submittedVersion] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
        });

        it('shows ✓ Approve / Reject button for manager on Submitted version', async () => {
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /✓ Approve \/ Reject/i })).toBeInTheDocument()
            );
        });

        it('does not show Approve / Reject button for non-managers', async () => {
            mockIsManager.mockReturnValue(false);
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /✓ Approve \/ Reject/i })).not.toBeInTheDocument();
        });

        it('does not show Approve / Reject button for non-Submitted versions', async () => {
            const draftV = makeVersion({ id: 10, status: 'Draft' });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [draftV] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /✓ Approve \/ Reject/i })).not.toBeInTheDocument();
        });

        it('shows Approve and Reject buttons after clicking ✓ Approve / Reject', async () => {
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            expect(screen.getByRole('button', { name: 'Approve' })).toBeInTheDocument();
            expect(screen.getByRole('button', { name: 'Reject' })).toBeInTheDocument();
        });

        it('toggles approval panel closed on second click', async () => {
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            expect(screen.queryByRole('button', { name: 'Approve' })).not.toBeInTheDocument();
        });

        it('calls quotesApi.approve with Approve action and version id', async () => {
            vi.mocked(quotesApi.approve).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: 'Approve' }));
            await waitFor(() =>
                expect(quotesApi.approve).toHaveBeenCalledWith(10, { action: 'Approve', notes: '' })
            );
        });

        it('calls quotesApi.approve with Reject action and version id', async () => {
            vi.mocked(quotesApi.approve).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: 'Reject' }));
            await waitFor(() =>
                expect(quotesApi.approve).toHaveBeenCalledWith(10, { action: 'Reject', notes: '' })
            );
        });

        it('includes typed approval notes in the payload', async () => {
            vi.mocked(quotesApi.approve).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.type(screen.getByPlaceholderText('Notes (optional)'), 'LGTM');
            await userEvent.click(screen.getByRole('button', { name: 'Approve' }));
            await waitFor(() =>
                expect(quotesApi.approve).toHaveBeenCalledWith(10, { action: 'Approve', notes: 'LGTM' })
            );
        });

        it('shows success toast after approve with action name', async () => {
            vi.mocked(quotesApi.approve).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: 'Approve' }));
            await waitFor(() => expect(toast.success).toHaveBeenCalledWith('Quote Approved'));
        });

        

        it('shows error toast when approve fails', async () => {
            vi.mocked(quotesApi.approve).mockRejectedValue({
                response: { data: { message: 'Approval denied' } },
            });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: 'Approve' }));
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Approval denied'));
        });

        it('closes approval panel and clears notes after successful action', async () => {
            vi.mocked(quotesApi.approve).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.click(screen.getByRole('button', { name: /✓ Approve \/ Reject/i }));
            await userEvent.type(screen.getByPlaceholderText('Notes (optional)'), 'OK');
            await userEvent.click(screen.getByRole('button', { name: 'Approve' }));
            await waitFor(() =>
                expect(screen.queryByRole('button', { name: 'Approve' })).not.toBeInTheDocument()
            );
        });
    });

    // ── Export to Excel ────────────────────────────────────────────────────────
    describe('Export to Excel', () => {
        it('shows 📥 Export Excel button for Approved versions', async () => {
            const approvedV = makeVersion({ id: 10, status: 'Approved' });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [approvedV] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /📥 Export Excel/i })).toBeInTheDocument()
            );
        });

        it('shows 📥 Export Excel button for Finalized versions', async () => {
            const finalizedV = makeVersion({ id: 10, status: 'Finalized' });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [finalizedV] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() =>
                expect(screen.getByRole('button', { name: /📥 Export Excel/i })).toBeInTheDocument()
            );
        });

        it('does not show Export button for Draft versions', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.queryByRole('button', { name: /📥 Export Excel/i })).not.toBeInTheDocument();
        });

       

        

        it('shows error toast when export fails', async () => {
            vi.mocked(quotesApi.exportExcel).mockRejectedValue(new Error('Network error'));
            const approvedV = makeVersion({ id: 10, status: 'Approved' });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [approvedV] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() => screen.getByRole('button', { name: /📥 Export Excel/i }));
            await userEvent.click(screen.getByRole('button', { name: /📥 Export Excel/i }));
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Export failed'));
        });
    });

    // ── Cost Component Breakdown ───────────────────────────────────────────────
    describe('Cost Component Breakdown', () => {
        it('renders the breakdown section heading', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('Cost Component Breakdown per Version')).toBeInTheDocument()
            );
        });

        it('renders a breakdown card for each version', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            // Each card has a V1 / V2 label in the card header
            const vLabels = screen.getAllByText(/^V\d+$/);
            expect(vLabels.length).toBeGreaterThanOrEqual(2);
        });

        it('renders line item rows in breakdown card', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getAllByText('Crane').length > 0);
            expect(screen.getAllByText('Crane').length).toBeGreaterThan(0);
        });

        it('renders Equipment and Labour type badges in breakdown', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getAllByText('Equipment').length > 0);
            expect(screen.getAllByText('Equipment').length).toBeGreaterThan(0);
            expect(screen.getAllByText('Labour').length).toBeGreaterThan(0);
        });

        it('shows "No items" when version has no line items', async () => {
            const emptyDetail = makeDetail(10, { lineItems: [] });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [v1] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: emptyDetail });
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('No items')).toBeInTheDocument()
            );
        });

        it('marks current version card with (current) label', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => expect(screen.getByText('(current)')).toBeInTheDocument());
        });

        it('shows ★ Final label in breakdown card for final version', async () => {
            const finalV = makeVersion({ id: 10, isFinal: true });
            vi.mocked(quotesApi.getVersions).mockResolvedValue({ data: { versions: [finalV] } });
            vi.mocked(quotesApi.getById).mockResolvedValue({ data: makeDetail(10) });
            renderPage();
            await waitFor(() =>
                expect(screen.getAllByText('★ Final').length).toBeGreaterThan(0)
            );
        });

        it('renders Total Cost footer row in breakdown card', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.getAllByText('Total Cost').length).toBeGreaterThan(0);
        });

        it('renders Final Price footer row in breakdown card', async () => {
            setupTwoVersions();
            renderPage();
            await waitFor(() => screen.getByText('Alpha Project'));
            expect(screen.getAllByText('Final Price').length).toBeGreaterThan(0);
        });
    });
});