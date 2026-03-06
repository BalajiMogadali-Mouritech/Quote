// src/components/quotes/CreateQuoteModal.test.tsx
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import CreateQuoteModal from '@/components/quotes/CreateQuoteModal'; 
import { quotesApi, customersApi } from '../../services/api';
import toast from 'react-hot-toast';

// ─── Mocks ────────────────────────────────────────────────────────────────────
vi.mock('../../services/api', () => ({
    quotesApi: { create: vi.fn() },
    customersApi: { search: vi.fn() },
}));

vi.mock('react-hot-toast', () => ({
    default: {
        success: vi.fn(),
        error: vi.fn(),
    },
}));

// ─── Helpers ──────────────────────────────────────────────────────────────────
const createWrapper = () => {
    const queryClient = new QueryClient({
        defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
    });
    return ({ children }: { children: React.ReactNode }) => (
        <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
    );
};

const defaultProps = {
    onClose: vi.fn(),
    onCreated: vi.fn(),
};

const renderModal = (props = defaultProps) => {
    return render(<CreateQuoteModal {...props} />, { wrapper: createWrapper() });
};

const mockCustomers = [
    { id: 1, name: 'Acme Corp', address: '123 Main St', contactNo: '555-0001' },
    { id: 2, name: 'Beta Ltd', address: '456 Oak Ave', contactNo: '555-0002' },
];

// ─── Tests ────────────────────────────────────────────────────────────────────
describe('CreateQuoteModal', () => {

    beforeEach(() => {
        vi.clearAllMocks();
    });

    // ── Rendering ──────────────────────────────────────────────────────────────
    describe('Rendering', () => {
        it('renders the modal with correct title', () => {
            renderModal();
            expect(screen.getByText('Create New Quote')).toBeInTheDocument();
        });

        it('renders Quote Name and Quote Date fields', () => {
            renderModal();
            expect(screen.getByPlaceholderText(/Project Alpha/i)).toBeInTheDocument();
            expect(screen.getByDisplayValue(new Date().toISOString().split('T')[0])).toBeInTheDocument();
        });

        it('renders New Customer and Existing Customer tab buttons', () => {
            renderModal();
            expect(screen.getByText('New Customer')).toBeInTheDocument();
            expect(screen.getByText('Existing Customer')).toBeInTheDocument();
        });

        it('defaults to New Customer tab', () => {
            renderModal();
            expect(screen.getByPlaceholderText('Customer Name *')).toBeInTheDocument();
        });

        it('renders Cancel and Create Quote buttons', () => {
            renderModal();
            expect(screen.getByRole('button', { name: /Cancel/i })).toBeInTheDocument();
            expect(screen.getByRole('button', { name: /Create Quote/i })).toBeInTheDocument();
        });
    });

    // ── Close / Cancel ─────────────────────────────────────────────────────────
    describe('Close behaviour', () => {
        it('calls onClose when ✕ button is clicked', async () => {
            renderModal();
            await userEvent.click(screen.getByText('✕'));
            expect(defaultProps.onClose).toHaveBeenCalledOnce();
        });

        it('calls onClose when Cancel button is clicked', async () => {
            renderModal();
            await userEvent.click(screen.getByRole('button', { name: /Cancel/i }));
            expect(defaultProps.onClose).toHaveBeenCalledOnce();
        });
    });

    // ── Tab switching ──────────────────────────────────────────────────────────
    describe('Tab switching', () => {
        it('switches to Existing Customer tab and shows search input', async () => {
            renderModal();
            await userEvent.click(screen.getByText('Existing Customer'));
            expect(screen.getByPlaceholderText(/Search by name or contact/i)).toBeInTheDocument();
        });

        it('switches back to New Customer tab from Existing', async () => {
            renderModal();
            await userEvent.click(screen.getByText('Existing Customer'));
            await userEvent.click(screen.getByText('New Customer'));
            expect(screen.getByPlaceholderText('Customer Name *')).toBeInTheDocument();
        });

        it('active tab has blue styling', async () => {
            renderModal();
            const newTab = screen.getByText('New Customer');
            expect(newTab.className).toContain('bg-blue-600');

            await userEvent.click(screen.getByText('Existing Customer'));
            const existingTab = screen.getByText('Existing Customer');
            expect(existingTab.className).toContain('bg-blue-600');
        });
    });

    // ── New Customer form ──────────────────────────────────────────────────────
    describe('New Customer tab', () => {
        it('renders all new customer input fields', () => {
            renderModal();
            expect(screen.getByPlaceholderText('Customer Name *')).toBeInTheDocument();
            expect(screen.getByPlaceholderText('Address')).toBeInTheDocument();
            expect(screen.getByPlaceholderText('Contact No')).toBeInTheDocument();
        });

        it('updates customer name on input', async () => {
            renderModal();
            const nameInput = screen.getByPlaceholderText('Customer Name *');
            await userEvent.type(nameInput, 'New Client');
            expect(nameInput).toHaveValue('New Client');
        });

        it('hides contract details textarea by default', () => {
            renderModal();
            expect(screen.queryByPlaceholderText('Contract details')).not.toBeInTheDocument();
        });

        it('shows contract details textarea when "Existing customer" checkbox is checked', async () => {
            renderModal();
            const checkbox = screen.getByRole('checkbox');
            await userEvent.click(checkbox);
            expect(screen.getByPlaceholderText('Contract details')).toBeInTheDocument();
        });

        it('hides contract details textarea when checkbox is unchecked again', async () => {
            renderModal();
            const checkbox = screen.getByRole('checkbox');
            await userEvent.click(checkbox);
            await userEvent.click(checkbox);
            expect(screen.queryByPlaceholderText('Contract details')).not.toBeInTheDocument();
        });
    });

    // ── Existing Customer search ───────────────────────────────────────────────
    describe('Existing Customer search', () => {
        beforeEach(async () => {
            vi.mocked(customersApi.search).mockResolvedValue({ data: mockCustomers });
            renderModal();
            await userEvent.click(screen.getByText('Existing Customer'));
        });

        it('calls customersApi.search when Search button is clicked', async () => {
            const searchInput = screen.getByPlaceholderText(/Search by name or contact/i);
            await userEvent.type(searchInput, 'Acme');
            await userEvent.click(screen.getByRole('button', { name: /Search/i }));
            expect(customersApi.search).toHaveBeenCalledWith('Acme');
        });

        it('calls customersApi.search when Enter key is pressed', async () => {
            const searchInput = screen.getByPlaceholderText(/Search by name or contact/i);
            await userEvent.type(searchInput, 'Beta');
            fireEvent.keyDown(searchInput, { key: 'Enter', code: 'Enter' });
            await waitFor(() => expect(customersApi.search).toHaveBeenCalledWith('Beta'));
        });

        it('does not call search when search input is empty', async () => {
            await userEvent.click(screen.getByRole('button', { name: /Search/i }));
            expect(customersApi.search).not.toHaveBeenCalled();
        });

        it('renders customer results after search', async () => {
            const searchInput = screen.getByPlaceholderText(/Search by name or contact/i);
            await userEvent.type(searchInput, 'Acme');
            await userEvent.click(screen.getByRole('button', { name: /Search/i }));
            await waitFor(() => {
                expect(screen.getByText('Acme Corp')).toBeInTheDocument();
                expect(screen.getByText('Beta Ltd')).toBeInTheDocument();
            });
        });

        it('highlights selected customer', async () => {
            const searchInput = screen.getByPlaceholderText(/Search by name or contact/i);
            await userEvent.type(searchInput, 'Acme');
            await userEvent.click(screen.getByRole('button', { name: /Search/i }));
            await waitFor(() => screen.getByText('Acme Corp'));
            await userEvent.click(screen.getByText('Acme Corp'));
            const card = screen.getByText('Acme Corp').closest('div');
            expect(card?.className).toContain('border-blue-500');
        });

        it('shows no results message when search returns empty', async () => {
            vi.mocked(customersApi.search).mockResolvedValue({ data: [] });
            const searchInput = screen.getByPlaceholderText(/Search by name or contact/i);
            await userEvent.type(searchInput, 'xyz');
            await userEvent.click(screen.getByRole('button', { name: /Search/i }));
            await waitFor(() =>
                expect(screen.getByText('No customers found')).toBeInTheDocument()
            );
        });
    });

    // ── Form Validation ────────────────────────────────────────────────────────
    describe('Form validation', () => {
        //it('shows error toast when quote name is empty on submit', async () => {
        //    renderModal();
        //    await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));
        //    expect(toast.error).toHaveBeenCalledWith('Quote name is required');
        //});

        it('shows error toast when New Customer name is empty', async () => {
            renderModal();
            await userEvent.type(screen.getByPlaceholderText(/Project Alpha/i), 'Q-001');
            await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));
            expect(toast.error).toHaveBeenCalledWith('Customer name is required');
        });

        it('shows error when Existing Customer tab is active but no customer selected', async () => {
            renderModal();
            await userEvent.type(screen.getByPlaceholderText(/Project Alpha/i), 'Q-001');
            await userEvent.click(screen.getByText('Existing Customer'));
            await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));
            expect(toast.error).toHaveBeenCalledWith('Select a customer');
        });
    });

    // ── Successful submission ──────────────────────────────────────────────────
    describe('Successful submission', () => {
        it('submits with new customer payload and calls onCreated', async () => {
            vi.mocked(quotesApi.create).mockResolvedValue({ data: { id: 42 } });
            renderModal();

            await userEvent.type(screen.getByPlaceholderText(/Project Alpha/i), 'Q-001');
            await userEvent.type(screen.getByPlaceholderText('Customer Name *'), 'New Client');
            await userEvent.type(screen.getByPlaceholderText('Address'), '99 Pine St');
            await userEvent.type(screen.getByPlaceholderText('Contact No'), '555-9999');

            await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));

            await waitFor(() => {
                expect(quotesApi.create).toHaveBeenCalledWith(
                    expect.objectContaining({
                        quoteName: 'Q-001',
                        customerId: 0,
                        newCustomer: expect.objectContaining({
                            name: 'New Client',
                            address: '99 Pine St',
                            contactNo: '555-9999',
                        }),
                    })
                );
                expect(toast.success).toHaveBeenCalledWith('Quote created!');
                expect(defaultProps.onCreated).toHaveBeenCalledWith(42);
            });
        });

        it('submits with existing customer payload', async () => {
            vi.mocked(customersApi.search).mockResolvedValue({ data: mockCustomers });
            vi.mocked(quotesApi.create).mockResolvedValue({ data: { id: 99 } });
            renderModal();

            await userEvent.type(screen.getByPlaceholderText(/Project Alpha/i), 'Q-002');
            await userEvent.click(screen.getByText('Existing Customer'));

            const searchInput = screen.getByPlaceholderText(/Search by name or contact/i);
            await userEvent.type(searchInput, 'Acme');
            await userEvent.click(screen.getByRole('button', { name: /Search/i }));
            await waitFor(() => screen.getByText('Acme Corp'));
            await userEvent.click(screen.getByText('Acme Corp'));

            await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));

            await waitFor(() => {
                expect(quotesApi.create).toHaveBeenCalledWith(
                    expect.objectContaining({ quoteName: 'Q-002', customerId: 1 })
                );
                expect(defaultProps.onCreated).toHaveBeenCalledWith(99);
            });
        });
    });

    // ── Error handling ─────────────────────────────────────────────────────────
    describe('API error handling', () => {
        it('shows error toast when API call fails', async () => {
            vi.mocked(quotesApi.create).mockRejectedValue({
                response: { data: { message: 'Server error' } },
            });
            renderModal();

            await userEvent.type(screen.getByPlaceholderText(/Project Alpha/i), 'Q-001');
            await userEvent.type(screen.getByPlaceholderText('Customer Name *'), 'Client');
            await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));

            await waitFor(() =>
                expect(toast.error).toHaveBeenCalledWith('Server error')
            );
        });

        it('shows fallback error message when no API error message', async () => {
            vi.mocked(quotesApi.create).mockRejectedValue({});
            renderModal();

            await userEvent.type(screen.getByPlaceholderText(/Project Alpha/i), 'Q-001');
            await userEvent.type(screen.getByPlaceholderText('Customer Name *'), 'Client');
            await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));

            await waitFor(() =>
                expect(toast.error).toHaveBeenCalledWith('Failed')
            );
        });
    });

    // ── Loading state ──────────────────────────────────────────────────────────
    describe('Loading state', () => {
        it('shows "Creating…" text while mutation is pending', async () => {
            // Never resolves — keeps isPending true
            vi.mocked(quotesApi.create).mockReturnValue(new Promise(() => { }));
            renderModal();

            await userEvent.type(screen.getByPlaceholderText(/Project Alpha/i), 'Q-001');
            await userEvent.type(screen.getByPlaceholderText('Customer Name *'), 'Client');
            await userEvent.click(screen.getByRole('button', { name: /Create Quote/i }));

            await waitFor(() =>
                expect(screen.getByRole('button', { name: /Creating/i })).toBeDisabled()
            );
        });
    });
});