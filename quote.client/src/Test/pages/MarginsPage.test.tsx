// src/Test/pages/MarginsPage.test.tsx
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import MarginsPage from '../../pages/MarginsPage';
import { marginApi } from '../../services/api';
import toast from 'react-hot-toast';

// ─── Mocks ────────────────────────────────────────────────────────────────────
vi.mock('../../services/api', () => ({
    marginApi: {
        getAll: vi.fn(),
        upsert: vi.fn(),
        delete: vi.fn(),
    },
}));

vi.mock('react-hot-toast', () => ({
    default: { success: vi.fn(), error: vi.fn() },
}));

// ─── Fixtures ─────────────────────────────────────────────────────────────────
const mockMargins = [
    { id: 1, level: 'Global', groupId: null, userId: null, marginPercent: 20 },
    { id: 2, level: 'Group', groupId: 'GRP-01', userId: null, marginPercent: 15 },
    { id: 3, level: 'Individual', groupId: null, userId: 7, marginPercent: 10 },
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

const renderPage = () => render(<MarginsPage />, { wrapper: createWrapper() });

// Margin % is type="number" → role="spinbutton"
// When Individual level is also visible, two spinbuttons exist → always use [0]
const getMarginInput = () => screen.getAllByRole('spinbutton')[0];
const getLevelSelect = () => screen.getByRole('combobox');
const getSaveButton = () => screen.getByRole('button', { name: /Save Margin/i });

// Bypass HTML5 `required` on the number input
const submitForm = () => fireEvent.submit(getSaveButton().closest('form')!);

// ─── Tests ────────────────────────────────────────────────────────────────────
describe('MarginsPage', () => {

    beforeEach(() => {
        vi.clearAllMocks();
        vi.mocked(marginApi.getAll).mockResolvedValue({ data: mockMargins });
    });

    // ── Rendering ──────────────────────────────────────────────────────────────
    describe('Rendering', () => {
        it('renders page title', () => {
            renderPage();
            expect(screen.getByText('Margin Configuration')).toBeInTheDocument();
        });

        it('renders hierarchy subtitle with Individual, Group, Global', () => {
            renderPage();
            expect(screen.getByText(/Hierarchy/i)).toBeInTheDocument();
            expect(screen.getAllByText('Individual').length).toBeGreaterThan(0);
            expect(screen.getAllByText('Group').length).toBeGreaterThan(0);
            expect(screen.getAllByText('Global').length).toBeGreaterThan(0);
        });

        it('renders the margin logic info box', () => {
            renderPage();
            expect(screen.getByText(/Margin Logic/i)).toBeInTheDocument();
        });

        it('renders the pricing formula', () => {
            renderPage();
            expect(screen.getByText(/Final Price = Total Cost/i)).toBeInTheDocument();
        });

        it('renders the Add / Update Margin form heading', () => {
            renderPage();
            expect(screen.getByText('Add / Update Margin')).toBeInTheDocument();
        });

        it('Level select defaults to Global', () => {
            renderPage();
            expect(getLevelSelect()).toHaveValue('Global');
        });

        it('has Global, Group and Individual options in Level select', () => {
            renderPage();
            expect(screen.getByRole('option', { name: 'Global' })).toBeInTheDocument();
            expect(screen.getByRole('option', { name: 'Group' })).toBeInTheDocument();
            expect(screen.getByRole('option', { name: 'Individual' })).toBeInTheDocument();
        });

        it('renders Margin % input with correct placeholder', () => {
            renderPage();
            expect(screen.getByPlaceholderText('e.g. 25')).toBeInTheDocument();
        });

        it('renders Save Margin button', () => {
            renderPage();
            expect(getSaveButton()).toBeInTheDocument();
        });

        
    });

    // ── Margin list ────────────────────────────────────────────────────────────
    describe('Margin list', () => {
        it('renders a row for each margin', async () => {
            renderPage();
            await waitFor(() => {
                expect(screen.getByText('20%')).toBeInTheDocument();
                expect(screen.getByText('15%')).toBeInTheDocument();
                expect(screen.getByText('10%')).toBeInTheDocument();
            });
        });

        it('renders — when groupId is null', async () => {
            renderPage();
            await waitFor(() => screen.getByText('20%'));
            const dashes = screen.getAllByText('—');
            expect(dashes.length).toBeGreaterThanOrEqual(2);
        });

        it('renders groupId value when present', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('GRP-01')).toBeInTheDocument());
        });

        it('renders userId value when present', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('7')).toBeInTheDocument());
        });

        it('renders a Delete button for each row', async () => {
            renderPage();
            await waitFor(() => screen.getByText('20%'));
            expect(screen.getAllByRole('button', { name: 'Delete' })).toHaveLength(3);
        });

        it('shows empty state message when no margins exist', async () => {
            vi.mocked(marginApi.getAll).mockResolvedValue({ data: [] });
            renderPage();
            await waitFor(() =>
                expect(screen.getByText('No margin configs yet')).toBeInTheDocument()
            );
        });
    });

    

    // ── Conditional form fields ────────────────────────────────────────────────
    describe('Conditional form fields', () => {
        it('does not show Group ID or User ID input by default (Global)', () => {
            renderPage();
            expect(screen.queryByPlaceholderText('e.g. GRP-001')).not.toBeInTheDocument();
            expect(screen.queryByPlaceholderText('User ID')).not.toBeInTheDocument();
        });

        it('shows Group ID input when level switches to Group', async () => {
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Group');
            expect(screen.getByPlaceholderText('e.g. GRP-001')).toBeInTheDocument();
        });

        it('does not show User ID input when level is Group', async () => {
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Group');
            expect(screen.queryByPlaceholderText('User ID')).not.toBeInTheDocument();
        });

        it('shows User ID input when level switches to Individual', async () => {
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Individual');
            expect(screen.getByPlaceholderText('User ID')).toBeInTheDocument();
        });

        it('does not show Group ID input when level is Individual', async () => {
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Individual');
            expect(screen.queryByPlaceholderText('e.g. GRP-001')).not.toBeInTheDocument();
        });

        it('hides both conditional fields when switching back to Global from Group', async () => {
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Group');
            await userEvent.selectOptions(getLevelSelect(), 'Global');
            expect(screen.queryByPlaceholderText('e.g. GRP-001')).not.toBeInTheDocument();
            expect(screen.queryByPlaceholderText('User ID')).not.toBeInTheDocument();
        });

        it('hides both conditional fields when switching from Individual to Global', async () => {
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Individual');
            await userEvent.selectOptions(getLevelSelect(), 'Global');
            expect(screen.queryByPlaceholderText('e.g. GRP-001')).not.toBeInTheDocument();
            expect(screen.queryByPlaceholderText('User ID')).not.toBeInTheDocument();
        });

        it('can type into Group ID input when visible', async () => {
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Group');
            await userEvent.type(screen.getByPlaceholderText('e.g. GRP-001'), 'GRP-ABC');
            expect(screen.getByPlaceholderText('e.g. GRP-001')).toHaveValue('GRP-ABC');
        });

        it('can type into User ID input when visible', async () => {
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Individual');
            const userIdInput = screen.getAllByRole('spinbutton')[1];
            await userEvent.type(userIdInput, '42');
            expect(userIdInput).toHaveValue(42);
        });
    });

    // ── Form validation ────────────────────────────────────────────────────────
    describe('Form validation', () => {
        it('shows error toast when Margin % is empty on submit', () => {
            renderPage();
            submitForm();
            expect(toast.error).toHaveBeenCalledWith('Margin % is required');
        });

        it('does not call upsert when Margin % is empty', () => {
            renderPage();
            submitForm();
            expect(marginApi.upsert).not.toHaveBeenCalled();
        });

        it('shows error when margin is negative', async () => {
            renderPage();
            await userEvent.type(getMarginInput(), '-1');
            submitForm();
            expect(toast.error).toHaveBeenCalledWith('Margin must be between 0 and 99.99');
        });

        it('shows error when margin equals exactly 100', async () => {
            renderPage();
            await userEvent.type(getMarginInput(), '100');
            submitForm();
            expect(toast.error).toHaveBeenCalledWith('Margin must be between 0 and 99.99');
        });

        it('shows error when margin is above 100', async () => {
            renderPage();
            await userEvent.type(getMarginInput(), '200');
            submitForm();
            expect(toast.error).toHaveBeenCalledWith('Margin must be between 0 and 99.99');
        });

        it('does not show range error for margin value of 0 (lower boundary)', async () => {
            vi.mocked(marginApi.upsert).mockResolvedValue({ data: {} });
            renderPage();
            await userEvent.type(getMarginInput(), '0');
            submitForm();
            expect(toast.error).not.toHaveBeenCalledWith('Margin must be between 0 and 99.99');
        });

        it('accepts 99.99 as a valid upper boundary', async () => {
            vi.mocked(marginApi.upsert).mockResolvedValue({ data: {} });
            renderPage();
            await userEvent.type(getMarginInput(), '99.99');
            submitForm();
            await waitFor(() => expect(marginApi.upsert).toHaveBeenCalled());
        });
    });

    // ── Save / Upsert mutation ─────────────────────────────────────────────────
    describe('Save Margin (upsert)', () => {
        it('calls marginApi.upsert with correct Global payload', async () => {
            vi.mocked(marginApi.upsert).mockResolvedValue({ data: {} });
            renderPage();
            await userEvent.type(getMarginInput(), '25');
            submitForm();
            await waitFor(() =>
                expect(marginApi.upsert).toHaveBeenCalledWith({
                    level: 'Global',
                    groupId: null,
                    userId: null,
                    marginPercent: 25,
                })
            );
        });

        it('calls marginApi.upsert with Group payload including groupId', async () => {
            vi.mocked(marginApi.upsert).mockResolvedValue({ data: {} });
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Group');
            await userEvent.type(getMarginInput(), '15');
            await userEvent.type(screen.getByPlaceholderText('e.g. GRP-001'), 'GRP-999');
            submitForm();
            await waitFor(() =>
                expect(marginApi.upsert).toHaveBeenCalledWith({
                    level: 'Group',
                    groupId: 'GRP-999',
                    userId: null,
                    marginPercent: 15,
                })
            );
        });

        it('sends null groupId when Group level has empty Group ID field', async () => {
            vi.mocked(marginApi.upsert).mockResolvedValue({ data: {} });
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Group');
            await userEvent.type(getMarginInput(), '15');
            submitForm();
            await waitFor(() =>
                expect(marginApi.upsert).toHaveBeenCalledWith(
                    expect.objectContaining({ groupId: null })
                )
            );
        });

        it('calls marginApi.upsert with Individual payload including userId as integer', async () => {
            vi.mocked(marginApi.upsert).mockResolvedValue({ data: {} });
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Individual');
            await userEvent.type(getMarginInput(), '10');
            await userEvent.type(screen.getAllByRole('spinbutton')[1], '42');
            submitForm();
            await waitFor(() =>
                expect(marginApi.upsert).toHaveBeenCalledWith({
                    level: 'Individual',
                    groupId: null,
                    userId: 42,
                    marginPercent: 10,
                })
            );
        });

        it('sends null userId when Individual level has empty User ID field', async () => {
            vi.mocked(marginApi.upsert).mockResolvedValue({ data: {} });
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Individual');
            await userEvent.type(getMarginInput(), '10');
            submitForm();
            await waitFor(() =>
                expect(marginApi.upsert).toHaveBeenCalledWith(
                    expect.objectContaining({ userId: null })
                )
            );
        });

        it('shows success toast after successful save', async () => {
            vi.mocked(marginApi.upsert).mockResolvedValue({ data: {} });
            renderPage();
            await userEvent.type(getMarginInput(), '25');
            submitForm();
            await waitFor(() =>
                expect(toast.success).toHaveBeenCalledWith('Margin saved')
            );
        });

        it('resets form to defaults after successful save', async () => {
            vi.mocked(marginApi.upsert).mockResolvedValue({ data: {} });
            renderPage();
            await userEvent.selectOptions(getLevelSelect(), 'Group');
            await userEvent.type(getMarginInput(), '30');
            submitForm();
            await waitFor(() => {
                expect(getLevelSelect()).toHaveValue('Global');
                expect(getMarginInput()).toHaveValue(null);
            });
        });

        it('shows API error message toast when upsert fails', async () => {
            vi.mocked(marginApi.upsert).mockRejectedValue({
                response: { data: { message: 'Duplicate entry' } },
            });
            renderPage();
            await userEvent.type(getMarginInput(), '25');
            submitForm();
            await waitFor(() =>
                expect(toast.error).toHaveBeenCalledWith('Duplicate entry')
            );
        });

        it('shows fallback "Failed" toast when upsert fails without message', async () => {
            vi.mocked(marginApi.upsert).mockRejectedValue({});
            renderPage();
            await userEvent.type(getMarginInput(), '25');
            submitForm();
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Failed'));
        });

        it('disables Save Margin button while upsert is pending', async () => {
            vi.mocked(marginApi.upsert).mockReturnValue(new Promise(() => { }));
            renderPage();
            await userEvent.type(getMarginInput(), '25');
            submitForm();
            await waitFor(() => expect(getSaveButton()).toBeDisabled());
        });
    });

    // ── Delete mutation ────────────────────────────────────────────────────────
    describe('Delete margin', () => {
        it('calls marginApi.delete with correct id for first row', async () => {
            vi.mocked(marginApi.delete).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('20%'));
            await userEvent.click(screen.getAllByRole('button', { name: 'Delete' })[0]);
            await waitFor(() => expect(marginApi.delete).toHaveBeenCalledWith(1));
        });

        it('calls marginApi.delete with correct id for second row', async () => {
            vi.mocked(marginApi.delete).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('15%'));
            await userEvent.click(screen.getAllByRole('button', { name: 'Delete' })[1]);
            await waitFor(() => expect(marginApi.delete).toHaveBeenCalledWith(2));
        });

        it('calls marginApi.delete with correct id for third row', async () => {
            vi.mocked(marginApi.delete).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('10%'));
            await userEvent.click(screen.getAllByRole('button', { name: 'Delete' })[2]);
            await waitFor(() => expect(marginApi.delete).toHaveBeenCalledWith(3));
        });

        it('shows success toast after delete', async () => {
            vi.mocked(marginApi.delete).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('20%'));
            await userEvent.click(screen.getAllByRole('button', { name: 'Delete' })[0]);
            await waitFor(() => expect(toast.success).toHaveBeenCalledWith('Deleted'));
        });

        it('only calls delete once per click', async () => {
            vi.mocked(marginApi.delete).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('20%'));
            await userEvent.click(screen.getAllByRole('button', { name: 'Delete' })[0]);
            await waitFor(() => expect(marginApi.delete).toHaveBeenCalledTimes(1));
        });
    });
});