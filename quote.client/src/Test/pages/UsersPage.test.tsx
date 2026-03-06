// src/Test/pages/UsersPage.test.tsx
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import UsersPage from '../../pages/UsersPage';
import { usersApi } from '../../services/api';
import toast from 'react-hot-toast';

// ─── Mocks ────────────────────────────────────────────────────────────────────
vi.mock('../../services/api', () => ({
    usersApi: {
        getAll: vi.fn(),
        create: vi.fn(),
        update: vi.fn(),
        toggleActive: vi.fn(),
    },
}));

vi.mock('react-hot-toast', () => ({
    default: { success: vi.fn(), error: vi.fn() },
}));

const mockMe = vi.fn();
vi.mock('../../context/AuthContext', () => ({
    useAuth: () => ({ user: mockMe() }),
}));

// ─── Fixtures ─────────────────────────────────────────────────────────────────
const makeUser = (overrides = {}) => ({
    id: 1,
    name: 'Alice Admin',
    email: 'alice@co.com',
    role: 'Admin',
    groupId: null,
    isActive: true,
    createdAt: '2024-01-10T00:00:00Z',
    ...overrides,
});

const mockUsers = [
    makeUser({ id: 1, name: 'Alice Admin', email: 'alice@co.com', role: 'Admin', groupId: null, isActive: true }),
    makeUser({ id: 2, name: 'Bob Manager', email: 'bob@co.com', role: 'SalesManager', groupId: 'GRP-01', isActive: true }),
    makeUser({ id: 3, name: 'Carol Rep', email: 'carol@co.com', role: 'SalesRep', groupId: null, isActive: false }),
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

const renderPage = () => render(<UsersPage />, { wrapper: createWrapper() });

// Bypass HTML5 `required` — Full Name input has required attr
const submitForm = (btnName: string) =>
    fireEvent.submit(screen.getByRole('button', { name: btnName }).closest('form')!);

// ─── Tests ────────────────────────────────────────────────────────────────────
describe('UsersPage', () => {

    beforeEach(() => {
        vi.clearAllMocks();
        mockMe.mockReturnValue({ userId: 1 }); // Alice is logged in
        vi.mocked(usersApi.getAll).mockResolvedValue({ data: mockUsers });
    });

    // ── Rendering ──────────────────────────────────────────────────────────────
    describe('Rendering', () => {
        it('renders page title', () => {
            renderPage();
            expect(screen.getByText('User Management')).toBeInTheDocument();
        });

        it('renders subtitle', () => {
            renderPage();
            expect(screen.getByText(/Manage user accounts and roles/i)).toBeInTheDocument();
        });

        it('renders + Create User button', () => {
            renderPage();
            expect(screen.getByRole('button', { name: /\+ Create User/i })).toBeInTheDocument();
        });

        it('shows Loading… while data is fetching', () => {
            vi.mocked(usersApi.getAll).mockReturnValue(new Promise(() => { }));
            renderPage();
            expect(screen.getByText('Loading…')).toBeInTheDocument();
        });

        it('renders all user rows after loading', async () => {
            renderPage();
            await waitFor(() => {
                expect(screen.getByText('Alice Admin')).toBeInTheDocument();
                expect(screen.getByText('Bob Manager')).toBeInTheDocument();
                expect(screen.getByText('Carol Rep')).toBeInTheDocument();
            });
        });

        it('renders table headers', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            ['Name', 'Email', 'Role', 'Group', 'Status', 'Created'].forEach(h =>
                expect(screen.getByText(h)).toBeInTheDocument()
            );
        });

        it('renders user email addresses', async () => {
            renderPage();
            await waitFor(() => screen.getByText('alice@co.com'));
            expect(screen.getByText('bob@co.com')).toBeInTheDocument();
            expect(screen.getByText('carol@co.com')).toBeInTheDocument();
        });

        it('renders groupId when present', async () => {
            renderPage();
            await waitFor(() => expect(screen.getByText('GRP-01')).toBeInTheDocument());
        });

        it('renders — when groupId is null', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            expect(screen.getAllByText('—').length).toBeGreaterThanOrEqual(2);
        });

        it('renders Active and Inactive status badges', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            expect(screen.getAllByText('Active')).toHaveLength(2);
            expect(screen.getByText('Inactive')).toBeInTheDocument();
        });

       

        it('form is hidden by default', () => {
            renderPage();
            expect(screen.queryByText('New User')).not.toBeInTheDocument();
        });
    });

    // ── (you) label ────────────────────────────────────────────────────────────
    describe('"(you)" label', () => {
        it('shows (you) next to the logged-in user row', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            expect(screen.getByText('(you)')).toBeInTheDocument();
        });

        it('shows exactly one (you) label', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            expect(screen.queryAllByText('(you)')).toHaveLength(1);
        });

        it('shows no (you) when current user is null', async () => {
            mockMe.mockReturnValue(null);
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            expect(screen.queryByText('(you)')).not.toBeInTheDocument();
        });
    });

    // ── Role badge styling ─────────────────────────────────────────────────────
    describe('Role badge styling', () => {
        it('Admin badge has red styling', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            const badge = screen.getByText('Admin');
            expect(badge.className).toContain('bg-red-100');
            expect(badge.className).toContain('text-red-700');
        });

        it('SalesManager badge has blue styling', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Bob Manager'));
            const badge = screen.getByText('SalesManager');
            expect(badge.className).toContain('bg-blue-100');
            expect(badge.className).toContain('text-blue-700');
        });

        it('SalesRep badge has gray styling', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Carol Rep'));
            const badge = screen.getByText('SalesRep');
            expect(badge.className).toContain('bg-gray-100');
            expect(badge.className).toContain('text-gray-700');
        });
    });

    // ── Status badge styling ───────────────────────────────────────────────────
    describe('Status badge styling', () => {
        it('Active badge has green styling', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            const badge = screen.getAllByText('Active')[0];
            expect(badge.className).toContain('bg-green-100');
            expect(badge.className).toContain('text-green-700');
        });

        it('Inactive badge has red styling', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Carol Rep'));
            const badge = screen.getByText('Inactive');
            expect(badge.className).toContain('bg-red-100');
            expect(badge.className).toContain('text-red-700');
        });
    });

    // ── Deactivate / Activate toggle ───────────────────────────────────────────
    describe('Deactivate / Activate toggle', () => {
        it('shows Deactivate for active non-current users', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Bob Manager'));
            expect(screen.getByText('Deactivate')).toBeInTheDocument();
        });

        it('shows Activate for inactive users', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Carol Rep'));
            expect(screen.getByText('Activate')).toBeInTheDocument();
        });

        it('does not show toggle button for current user (Alice)', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            const deactivateCount = screen.queryAllByText('Deactivate').length;
            const activateCount = screen.queryAllByText('Activate').length;
            expect(deactivateCount + activateCount).toBe(2);
        });

        it('calls usersApi.toggleActive with Bob id when Deactivate is clicked', async () => {
            vi.mocked(usersApi.toggleActive).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('Deactivate'));
            await userEvent.click(screen.getByText('Deactivate'));
            await waitFor(() => expect(usersApi.toggleActive).toHaveBeenCalledWith(2));
        });

        it('calls usersApi.toggleActive with Carol id when Activate is clicked', async () => {
            vi.mocked(usersApi.toggleActive).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('Activate'));
            await userEvent.click(screen.getByText('Activate'));
            await waitFor(() => expect(usersApi.toggleActive).toHaveBeenCalledWith(3));
        });

        it('shows success toast after toggle', async () => {
            vi.mocked(usersApi.toggleActive).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('Deactivate'));
            await userEvent.click(screen.getByText('Deactivate'));
            await waitFor(() => expect(toast.success).toHaveBeenCalledWith('Updated'));
        });
    });

    // ── Create User form ───────────────────────────────────────────────────────
    describe('Create User form', () => {
        it('shows form with "New User" heading when + Create User is clicked', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /\+ Create User/i }));
            expect(screen.getByText('New User')).toBeInTheDocument();
        });

       

        it('does not show Active checkbox in create mode', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /\+ Create User/i }));
            expect(screen.queryByRole('checkbox')).not.toBeInTheDocument();
        });

        it('Role select has all three role options', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /\+ Create User/i }));
            ['SalesRep', 'SalesManager', 'Admin'].forEach(r =>
                expect(screen.getByRole('option', { name: r })).toBeInTheDocument()
            );
        });

        it('Role select defaults to SalesRep', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /\+ Create User/i }));
            expect(screen.getByRole('combobox')).toHaveValue('SalesRep');
        });

        it('hides form when Cancel is clicked', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /\+ Create User/i }));
            await userEvent.click(screen.getByRole('button', { name: /Cancel/i }));
            expect(screen.queryByText('New User')).not.toBeInTheDocument();
        });

        it('shows error toast when password is empty on submit', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /\+ Create User/i }));
            const textboxes = screen.getAllByRole('textbox');
            await userEvent.type(textboxes[0], 'New Person');
            await userEvent.type(textboxes[1], 'new@co.com');
            submitForm('Create User');
            expect(toast.error).toHaveBeenCalledWith('Password is required');
        });

        it('does not call usersApi.create when password is empty', async () => {
            renderPage();
            await userEvent.click(screen.getByRole('button', { name: /\+ Create User/i }));
            submitForm('Create User');
            expect(usersApi.create).not.toHaveBeenCalled();
        });

        it('resets form to defaults when + Create User is clicked after editing', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByDisplayValue('Alice Admin')).toBeInTheDocument();
            await userEvent.click(screen.getByRole('button', { name: /Cancel/i }));
            await userEvent.click(screen.getByRole('button', { name: /\+ Create User/i }));
            expect(screen.queryByDisplayValue('Alice Admin')).not.toBeInTheDocument();
        });
    });

    // ── Create mutation ────────────────────────────────────────────────────────
    describe('Create mutation', () => {
        const openAndFill = async () => {
            await userEvent.click(screen.getByRole('button', { name: /\+ Create User/i }));
            const textboxes = screen.getAllByRole('textbox');
            await userEvent.type(textboxes[0], 'New Person');
            await userEvent.type(textboxes[1], 'new@co.com');
            const pwInput = document.querySelector('input[type="password"]') as HTMLInputElement;
            await userEvent.type(pwInput, 'Pass@123');
        };

        it('calls usersApi.create with correct payload', async () => {
            vi.mocked(usersApi.create).mockResolvedValue({ data: { id: 10 } });
            renderPage();
            await openAndFill();
            submitForm('Create User');
            await waitFor(() =>
                expect(usersApi.create).toHaveBeenCalledWith(
                    expect.objectContaining({
                        name: 'New Person',
                        email: 'new@co.com',
                        password: 'Pass@123',
                        role: 'SalesRep',
                        isActive: true,
                    })
                )
            );
        });

        it('shows success toast and hides form after create', async () => {
            vi.mocked(usersApi.create).mockResolvedValue({ data: { id: 10 } });
            renderPage();
            await openAndFill();
            submitForm('Create User');
            await waitFor(() => {
                expect(toast.success).toHaveBeenCalledWith('User created');
                expect(screen.queryByText('New User')).not.toBeInTheDocument();
            });
        });

        it('shows API error toast when create fails with message', async () => {
            vi.mocked(usersApi.create).mockRejectedValue({
                response: { data: { message: 'Email already exists' } },
            });
            renderPage();
            await openAndFill();
            submitForm('Create User');
            await waitFor(() =>
                expect(toast.error).toHaveBeenCalledWith('Email already exists')
            );
        });

        it('shows fallback error toast when create fails without message', async () => {
            vi.mocked(usersApi.create).mockRejectedValue({});
            renderPage();
            await openAndFill();
            submitForm('Create User');
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Failed'));
        });

        it('disables Create User button while create is pending', async () => {
            vi.mocked(usersApi.create).mockReturnValue(new Promise(() => { }));
            renderPage();
            await openAndFill();
            submitForm('Create User');
            await waitFor(() =>
                expect(screen.getByRole('button', { name: 'Create User' })).toBeDisabled()
            );
        });
    });

    // ── Edit User form ─────────────────────────────────────────────────────────
    describe('Edit User form', () => {
        it('opens form with "Edit User" heading when Edit is clicked', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByText('Edit User')).toBeInTheDocument();
        });

        it('pre-fills name from selected user', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByDisplayValue('Alice Admin')).toBeInTheDocument();
        });

        it('pre-fills role from selected user', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByRole('combobox')).toHaveValue('Admin');
        });

        it('pre-fills groupId when present', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Bob Manager'));
            await userEvent.click(screen.getAllByText('Edit')[1]);
            expect(screen.getByDisplayValue('GRP-01')).toBeInTheDocument();
        });

        

        it('shows Active checkbox only in edit mode', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByRole('checkbox')).toBeInTheDocument();
        });

        it('Active checkbox is checked for active user', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByRole('checkbox')).toBeChecked();
        });

        it('Active checkbox is unchecked for inactive user', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Carol Rep'));
            await userEvent.click(screen.getAllByText('Edit')[2]);
            expect(screen.getByRole('checkbox')).not.toBeChecked();
        });

        it('shows Update button instead of Create User in edit mode', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            expect(screen.getByRole('button', { name: 'Update' })).toBeInTheDocument();
            expect(screen.queryByRole('button', { name: 'Create User' })).not.toBeInTheDocument();
        });

        it('hides form when Cancel is clicked from edit mode', async () => {
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            await userEvent.click(screen.getByRole('button', { name: /Cancel/i }));
            expect(screen.queryByText('Edit User')).not.toBeInTheDocument();
        });
    });

    // ── Update mutation ────────────────────────────────────────────────────────
    describe('Update mutation', () => {
        it('calls usersApi.update with correct id and payload', async () => {
            vi.mocked(usersApi.update).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);

            const nameInput = screen.getByDisplayValue('Alice Admin');
            await userEvent.clear(nameInput);
            await userEvent.type(nameInput, 'Alice Updated');

            submitForm('Update');
            await waitFor(() =>
                expect(usersApi.update).toHaveBeenCalledWith(
                    1,
                    expect.objectContaining({ name: 'Alice Updated' })
                )
            );
        });

        it('sends null groupId when group field is cleared', async () => {
            vi.mocked(usersApi.update).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('Bob Manager'));
            await userEvent.click(screen.getAllByText('Edit')[1]);

            await userEvent.clear(screen.getByDisplayValue('GRP-01'));
            submitForm('Update');

            await waitFor(() =>
                expect(usersApi.update).toHaveBeenCalledWith(
                    2,
                    expect.objectContaining({ groupId: null })
                )
            );
        });

        it('sends updated isActive false when checkbox is unchecked', async () => {
            vi.mocked(usersApi.update).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            await userEvent.click(screen.getByRole('checkbox'));
            submitForm('Update');
            await waitFor(() =>
                expect(usersApi.update).toHaveBeenCalledWith(
                    1,
                    expect.objectContaining({ isActive: false })
                )
            );
        });

        it('shows success toast and hides form after update', async () => {
            vi.mocked(usersApi.update).mockResolvedValue({ data: {} });
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            submitForm('Update');
            await waitFor(() => {
                expect(toast.success).toHaveBeenCalledWith('User updated');
                expect(screen.queryByText('Edit User')).not.toBeInTheDocument();
            });
        });

        it('shows API error toast when update fails with message', async () => {
            vi.mocked(usersApi.update).mockRejectedValue({
                response: { data: { message: 'Update failed' } },
            });
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            submitForm('Update');
            await waitFor(() =>
                expect(toast.error).toHaveBeenCalledWith('Update failed')
            );
        });

        it('shows fallback error toast when update fails without message', async () => {
            vi.mocked(usersApi.update).mockRejectedValue({});
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            submitForm('Update');
            await waitFor(() => expect(toast.error).toHaveBeenCalledWith('Failed'));
        });

        it('disables Update button while update is pending', async () => {
            vi.mocked(usersApi.update).mockReturnValue(new Promise(() => { }));
            renderPage();
            await waitFor(() => screen.getByText('Alice Admin'));
            await userEvent.click(screen.getAllByText('Edit')[0]);
            submitForm('Update');
            await waitFor(() =>
                expect(screen.getByRole('button', { name: 'Update' })).toBeDisabled()
            );
        });
    });
});