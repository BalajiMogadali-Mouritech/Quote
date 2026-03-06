// src/Test/pages/ComponentsPage.test.tsx
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import ComponentsPage from '../../pages/ComponentsPage';
import { componentsApi } from '../../services/api';
import toast from 'react-hot-toast';

// ─── Mocks ────────────────────────────────────────────────────────────────────
vi.mock('../../services/api', () => ({
    componentsApi: {
        getAll: vi.fn(),
        create: vi.fn(),
        update: vi.fn(),
    },
}));

vi.mock('react-hot-toast', () => ({
    default: { success: vi.fn(), error: vi.fn() },
}));

const mockCanManageProducts = vi.fn();

vi.mock('../../context/AuthContext', () => ({
    useAuth: () => ({ canManageProducts: mockCanManageProducts() }),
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

const renderPage = () => render(<ComponentsPage />, { wrapper: createWrapper() });

const mockComponents = [
    { id: 1, componentType: 'Equipment', name: 'Crane', description: 'Heavy crane', defaultCost: 1500, isActive: true },
    { id: 2, componentType: 'Labour', name: 'Welder', description: 'Weld work', defaultCost: 80, isActive: true },
    { id: 3, componentType: 'Equipment', name: 'Drill', description: 'Power drill', defaultCost: 200, isActive: false },
];

// ─── Tests ────────────────────────────────────────────────────────────────────
describe('ComponentsPage', () => {

    beforeEach(() => {
        vi.clearAllMocks();
        mockCanManageProducts.mockReturnValue(true);
        vi.mocked(componentsApi.getAll).mockResolvedValue({ data: mockComponents });
    });

    // ── Rendering ──────────────────────────────────────────────────────────────
    describe('Rendering', () => {
        it('renders page title and subtitle', async () => {
            renderPage();
            expect(screen.getByText('Master Components')).toBeInTheDocument();
            expect(screen.getByText(/Manage the master list/i)).toBeInTheDocument();
        });

        it('shows loading state initially', () => {
            vi.mocked(componentsApi.getAll).mockReturnValue(new Promise(() => { }));
            renderPage();
            expect(screen.getByText('Loading…')).toBeInTheDocument();
        });

        it('renders table headers correctly', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            ['Type', 'Name', 'Description', 'Default Cost', 'Status'].forEach(header => {
                expect(screen.getByText(header)).toBeInTheDocument();
            });
        });

        it('renders all component rows after loading', async () => {
            renderPage();
            await waitFor(() => {
                expect(screen.getByText('Crane')).toBeInTheDocument();
                expect(screen.getByText('Welder')).toBeInTheDocument();
                expect(screen.getByText('Drill')).toBeInTheDocument();
            });
        });

        it('renders component type badges with correct text', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            const equipmentBadges = screen.getAllByText('Equipment');
            const labourBadges = screen.getAllByText('Labour');
            expect(equipmentBadges.length).toBeGreaterThan(0);
            expect(labourBadges.length).toBeGreaterThan(0);
        });

        it('renders Active/Inactive status badges correctly', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            const activeBadges = screen.getAllByText('Active');
            expect(activeBadges).toHaveLength(2);
            expect(screen.getByText('Inactive')).toBeInTheDocument();
        });

        it('renders default cost formatted with $ sign', async () => {
            renderPage();
            await waitFor(() => screen.getByText('$1,500'));
            expect(screen.getByText('$1,500')).toBeInTheDocument();
            expect(screen.getByText('$80')).toBeInTheDocument();
        });
    });

    // ── Permissions ────────────────────────────────────────────────────────────
    describe('Permission-based rendering', () => {
        it('shows Add Component button when canManageProducts is true', async () => {
            renderPage();
            expect(screen.getByRole('button', { name: /Add Component/i })).toBeInTheDocument();
        });

        it('hides Add Component button when canManageProducts is false', async () => {
            mockCanManageProducts.mockReturnValue(false);
            renderPage();
            expect(screen.queryByRole('button', { name: /Add Component/i })).not.toBeInTheDocument();
        });

        it('shows Edit buttons when canManageProducts is true', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            const editButtons = screen.getAllByText('Edit');
            expect(editButtons).toHaveLength(mockComponents.length);
        });

        it('hides Edit buttons and action column when canManageProducts is false', async () => {
            mockCanManageProducts.mockReturnValue(false);
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            expect(screen.queryByText('Edit')).not.toBeInTheDocument();
        });
    });

    // ── Add Component form visibility ──────────────────────────────────────────
    describe('Add Component form', () => {
        it('form is hidden by default', () => {
            renderPage();
            expect(screen.queryByText('New Component')).not.toBeInTheDocument();
        });

        it('shows form with "New Component" title when Add Component is clicked', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /Add Component/i }));
            expect(screen.getByText('New Component')).toBeInTheDocument();
        });

        it('hides form when Cancel is clicked', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /Add Component/i }));
            await userEvent.click(screen.getByRole('button', { name: /Cancel/i }));
            expect(screen.queryByText('New Component')).not.toBeInTheDocument();
        });
        

        it('Type dropdown has Equipment and Labour options', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /Add Component/i }));
            const select = screen.getByRole('combobox');
            expect(select).toBeInTheDocument();
            expect(screen.getByRole('option', { name: 'Equipment' })).toBeInTheDocument();
            expect(screen.getByRole('option', { name: 'Labour' })).toBeInTheDocument();
        });

        it('does not show Active checkbox in add mode', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /Add Component/i }));
            expect(screen.queryByLabelText(/Active/i)).not.toBeInTheDocument();
        });

        it('resets form fields when Add Component is clicked after editing', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            // Open edit
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByDisplayValue('Crane')).toBeInTheDocument();
            // Close and re-open fresh form
            await userEvent.click(screen.getByRole('button', { name: /Cancel/i }));
            await userEvent.click(screen.getByRole('button', { name: /Add Component/i }));
            expect(screen.queryByDisplayValue('Crane')).not.toBeInTheDocument();
        });
    });

    // ── Edit Component form ────────────────────────────────────────────────────
    describe('Edit Component form', () => {
        it('opens form with "Edit Component" title when Edit is clicked', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByText('Edit Component')).toBeInTheDocument();
        });

        it('pre-fills form with selected component data', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByDisplayValue('Crane')).toBeInTheDocument();
            expect(screen.getByDisplayValue('Heavy crane')).toBeInTheDocument();
            expect(screen.getByDisplayValue('1500')).toBeInTheDocument();
        });

        it('shows Active checkbox only in edit mode', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByLabelText(/Active/i)).toBeInTheDocument();
        });

        it('Active checkbox is checked for active component', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByText('Edit')[0]); // Crane is active
            expect(screen.getByLabelText(/Active/i)).toBeChecked();
        });

        it('shows Update button instead of Create in edit mode', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByRole('button', { name: 'Update' })).toBeInTheDocument();
            expect(screen.queryByRole('button', { name: 'Create' })).not.toBeInTheDocument();
        });
    });

    

    // ── Update mutation ────────────────────────────────────────────────────────
    describe('Update Component', () => {
        it('calls componentsApi.update with correct id and data', async () => {
            vi.mocked(componentsApi.update).mockResolvedValue({ data: {} });
            renderPage();

            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByText('Edit')[0]);

            const nameInput = screen.getByDisplayValue('Crane');
            await userEvent.clear(nameInput);
            await userEvent.type(nameInput, 'Big Crane');

            fireEvent.submit(screen.getByRole('button', { name: 'Update' }).closest('form')!);

            await waitFor(() =>
                expect(componentsApi.update).toHaveBeenCalledWith(
                    1,
                    expect.objectContaining({ name: 'Big Crane' })
                )
            );
        });

        it('shows success toast and hides form after update', async () => {
            vi.mocked(componentsApi.update).mockResolvedValue({ data: {} });
            renderPage();

            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByText('Edit')[0]);

            fireEvent.submit(screen.getByRole('button', { name: 'Update' }).closest('form')!);

            await waitFor(() => {
                expect(toast.success).toHaveBeenCalledWith('Updated');
                expect(screen.queryByText('Edit Component')).not.toBeInTheDocument();
            });
        });

        it('shows error toast when update fails', async () => {
            vi.mocked(componentsApi.update).mockRejectedValue({
                response: { data: { message: 'Update failed' } },
            });
            renderPage();

            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByText('Edit')[0]);

            fireEvent.submit(screen.getByRole('button', { name: 'Update' }).closest('form')!);

            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Update failed'));
        });

        it('can toggle isActive checkbox during edit', async () => {
            vi.mocked(componentsApi.update).mockResolvedValue({ data: {} });
            renderPage();

            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByText('Edit')[0]);

            const activeCheckbox = screen.getByLabelText(/Active/i);
            expect(activeCheckbox).toBeChecked();
            await userEvent.click(activeCheckbox);
            expect(activeCheckbox).not.toBeChecked();
        });

        it('parses defaultCost as float on update submit', async () => {
            vi.mocked(componentsApi.update).mockResolvedValue({ data: {} });
            renderPage();

            await waitFor(() => screen.getByText('Crane'));
            await userEvent.click(screen.getAllByText('Edit')[0]);

            const costInput = screen.getByDisplayValue('1500');
            await userEvent.clear(costInput);
            await userEvent.type(costInput, '99.99');

            fireEvent.submit(screen.getByRole('button', { name: 'Update' }).closest('form')!);

            await waitFor(() =>
                expect(componentsApi.update).toHaveBeenCalledWith(
                    1,
                    expect.objectContaining({ defaultCost: 99.99 })
                )
            );
        });
    });

    // ── Badge styles ───────────────────────────────────────────────────────────
    describe('Badge styling', () => {
        it('Equipment badge has blue styling', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            const badge = screen.getAllByText('Equipment')[0];
            expect(badge.className).toContain('bg-blue-100');
            expect(badge.className).toContain('text-blue-700');
        });

        it('Labour badge has orange styling', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Welder'));
            const badge = screen.getAllByText('Labour')[0];
            expect(badge.className).toContain('bg-orange-100');
            expect(badge.className).toContain('text-orange-700');
        });

        it('Active status badge has green styling', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Crane'));
            const badge = screen.getAllByText('Active')[0];
            expect(badge.className).toContain('bg-green-100');
            expect(badge.className).toContain('text-green-700');
        });

        it('Inactive status badge has red styling', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Inactive'));
            const badge = screen.getByText('Inactive');
            expect(badge.className).toContain('bg-red-100');
            expect(badge.className).toContain('text-red-700');
        });
    });
});