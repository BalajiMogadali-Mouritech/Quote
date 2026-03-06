// src/Test/pages/LoginPage.test.tsx
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import LoginPage from '../../pages/LoginPage';
import toast from 'react-hot-toast';

// ─── Mocks ────────────────────────────────────────────────────────────────────
const mockLogin = vi.fn();
const mockNavigate = vi.fn();

vi.mock('../../context/AuthContext', () => ({
    useAuth: () => ({ login: mockLogin }),
}));

vi.mock('react-router-dom', () => ({
    useNavigate: () => mockNavigate,
}));

vi.mock('react-hot-toast', () => ({
    default: { success: vi.fn(), error: vi.fn() },
}));

// ─── Helpers ──────────────────────────────────────────────────────────────────
const renderPage = () => render(<LoginPage />);

const getEmailInput = () => screen.getByPlaceholderText('you@company.com');
const getPasswordInput = () => screen.getByPlaceholderText('••••••••');
const getSignInButton = () => screen.getByRole('button', { name: /Sign in/i });

const fillAndSubmit = async (email: string, password: string) => {
    await userEvent.type(getEmailInput(), email);
    await userEvent.type(getPasswordInput(), password);
    fireEvent.submit(getSignInButton().closest('form')!);
};

// ─── Tests ────────────────────────────────────────────────────────────────────
describe('LoginPage', () => {

    beforeEach(() => {
        vi.clearAllMocks();
    });

    // ── Rendering ──────────────────────────────────────────────────────────────
    describe('Rendering', () => {
        it('renders the page heading', () => {
            renderPage();
            expect(screen.getByText('Sign in to your account')).toBeInTheDocument();
        });

        it('renders subheading text', () => {
            renderPage();
            expect(screen.getByText(/Enter your credentials/i)).toBeInTheDocument();
        });

        it('renders email and password inputs', () => {
            renderPage();
            expect(getEmailInput()).toBeInTheDocument();
            expect(getPasswordInput()).toBeInTheDocument();
        });

        it('renders the Sign in button', () => {
            renderPage();
            expect(getSignInButton()).toBeInTheDocument();
        });

        it('renders the QuoteFlow brand name', () => {
            renderPage();
            expect(screen.getAllByText('QuoteFlow').length).toBeGreaterThan(0);
        });

        it('renders the left column branding text (desktop)', () => {
            renderPage();
            expect(screen.getByText(/Manage quotes from draft to approval/i)).toBeInTheDocument();
        });

        it('renders all four feature items in branding strip', () => {
            renderPage();
            expect(screen.getByText('Quote versioning')).toBeInTheDocument();
            expect(screen.getByText('Approval workflow')).toBeInTheDocument();
            expect(screen.getByText('Margin engine')).toBeInTheDocument();
            expect(screen.getByText('Excel export')).toBeInTheDocument();
        });

        it('renders the current year in footer copyright', () => {
            renderPage();
            const year = new Date().getFullYear().toString();
            expect(screen.getByText(new RegExp(year))).toBeInTheDocument();
        });

        it('email input type is email', () => {
            renderPage();
            expect(getEmailInput()).toHaveAttribute('type', 'email');
        });

        it('password input type is password by default', () => {
            renderPage();
            expect(getPasswordInput()).toHaveAttribute('type', 'password');
        });

        it('Sign in button is enabled by default', () => {
            renderPage();
            expect(getSignInButton()).not.toBeDisabled();
        });
    });

    // ── Demo accounts ──────────────────────────────────────────────────────────
    describe('Demo accounts', () => {
        it('renders all three demo account buttons', () => {
            renderPage();
            expect(screen.getByText('Admin')).toBeInTheDocument();
            expect(screen.getByText('Manager')).toBeInTheDocument();
            expect(screen.getByText('Sales Rep')).toBeInTheDocument();
        });

        it('renders demo account emails', () => {
            renderPage();
            expect(screen.getByText('admin@quoting.com')).toBeInTheDocument();
            expect(screen.getByText('manager@quoting.com')).toBeInTheDocument();
            expect(screen.getByText('sales@quoting.com')).toBeInTheDocument();
        });

        it('renders test accounts label', () => {
            renderPage();
            expect(screen.getByText(/Test accounts/i)).toBeInTheDocument();
        });

        it('clicking Admin fills email and password inputs', async () => {
            renderPage();
            await userEvent.click(screen.getByText('Admin').closest('button')!);
            expect(getEmailInput()).toHaveValue('admin@quoting.com');
            expect(getPasswordInput()).toHaveValue('Admin@123');
        });

        it('clicking Manager fills email and password inputs', async () => {
            renderPage();
            await userEvent.click(screen.getByText('Manager').closest('button')!);
            expect(getEmailInput()).toHaveValue('manager@quoting.com');
            expect(getPasswordInput()).toHaveValue('Manager@123');
        });

        it('clicking Sales Rep fills email and password inputs', async () => {
            renderPage();
            await userEvent.click(screen.getByText('Sales Rep').closest('button')!);
            expect(getEmailInput()).toHaveValue('sales@quoting.com');
            expect(getPasswordInput()).toHaveValue('Sales@123');
        });

        it('clicking a demo account replaces previously typed credentials', async () => {
            renderPage();
            await userEvent.type(getEmailInput(), 'old@email.com');
            await userEvent.click(screen.getByText('Admin').closest('button')!);
            expect(getEmailInput()).toHaveValue('admin@quoting.com');
        });
    });

    // ── Show / Hide password ───────────────────────────────────────────────────
    describe('Show / hide password toggle', () => {
        const getToggleButton = () =>
            screen.getByRole('button', { name: '' }); // icon-only button, no text

        it('password is hidden by default', () => {
            renderPage();
            expect(getPasswordInput()).toHaveAttribute('type', 'password');
        });

        it('clicking toggle shows password as plain text', async () => {
            renderPage();
            // The toggle button is the only button without visible text
            const toggle = getPasswordInput().parentElement!.querySelector('button')!;
            await userEvent.click(toggle);
            expect(getPasswordInput()).toHaveAttribute('type', 'text');
        });

        it('clicking toggle again hides password', async () => {
            renderPage();
            const toggle = getPasswordInput().parentElement!.querySelector('button')!;
            await userEvent.click(toggle);
            await userEvent.click(toggle);
            expect(getPasswordInput()).toHaveAttribute('type', 'password');
        });
    });

    // ── Input behaviour ────────────────────────────────────────────────────────
    describe('Input behaviour', () => {
        it('updates email input value as user types', async () => {
            renderPage();
            await userEvent.type(getEmailInput(), 'test@example.com');
            expect(getEmailInput()).toHaveValue('test@example.com');
        });

        it('updates password input value as user types', async () => {
            renderPage();
            await userEvent.type(getPasswordInput(), 'secret123');
            expect(getPasswordInput()).toHaveValue('secret123');
        });
    });

    // ── Successful login ───────────────────────────────────────────────────────
    describe('Successful login', () => {
        it('calls login with email and password on submit', async () => {
            mockLogin.mockResolvedValue(undefined);
            renderPage();
            await fillAndSubmit('admin@quoting.com', 'Admin@123');
            await waitFor(() =>
                expect(mockLogin).toHaveBeenCalledWith('admin@quoting.com', 'Admin@123')
            );
        });

        it('shows success toast on successful login', async () => {
            mockLogin.mockResolvedValue(undefined);
            renderPage();
            await fillAndSubmit('admin@quoting.com', 'Admin@123');
            await waitFor(() =>
                expect(toast.success).toHaveBeenCalledWith('Welcome back!')
            );
        });

        it('navigates to /dashboard on successful login', async () => {
            mockLogin.mockResolvedValue(undefined);
            renderPage();
            await fillAndSubmit('admin@quoting.com', 'Admin@123');
            await waitFor(() =>
                expect(mockNavigate).toHaveBeenCalledWith('/dashboard')
            );
        });
    });

    // ── Failed login ───────────────────────────────────────────────────────────
    describe('Failed login', () => {
        it('shows API error message when login fails with response message', async () => {
            mockLogin.mockRejectedValue({ response: { data: { message: 'Account locked' } } });
            renderPage();
            await fillAndSubmit('wrong@email.com', 'wrongpass');
            await waitFor(() =>
                expect(toast.error).toHaveBeenCalledWith('Account locked')
            );
        });

        it('shows fallback error message when login fails without response message', async () => {
            mockLogin.mockRejectedValue({});
            renderPage();
            await fillAndSubmit('wrong@email.com', 'wrongpass');
            await waitFor(() =>
                expect(toast.error).toHaveBeenCalledWith('Invalid email or password')
            );
        });

        it('does not navigate on failed login', async () => {
            mockLogin.mockRejectedValue({});
            renderPage();
            await fillAndSubmit('wrong@email.com', 'wrongpass');
            await waitFor(() => expect(toast.error).toHaveBeenCalled());
            expect(mockNavigate).not.toHaveBeenCalled();
        });

        it('does not show success toast on failed login', async () => {
            mockLogin.mockRejectedValue({});
            renderPage();
            await fillAndSubmit('wrong@email.com', 'wrongpass');
            await waitFor(() => expect(toast.error).toHaveBeenCalled());
            expect(toast.success).not.toHaveBeenCalled();
        });
    });

    // ── Loading state ──────────────────────────────────────────────────────────
    describe('Loading state', () => {
        

        it('shows "Signing in…" text while loading', async () => {
            mockLogin.mockReturnValue(new Promise(() => { }));
            renderPage();
            await userEvent.type(getEmailInput(), 'admin@quoting.com');
            await userEvent.type(getPasswordInput(), 'Admin@123');
            fireEvent.submit(getSignInButton().closest('form')!);
            await waitFor(() =>
                expect(screen.getByText(/Signing in/i)).toBeInTheDocument()
            );
        });

        it('re-enables Sign in button after login completes', async () => {
            mockLogin.mockResolvedValue(undefined);
            renderPage();
            await fillAndSubmit('admin@quoting.com', 'Admin@123');
            await waitFor(() =>
                expect(screen.queryByText(/Signing in/i)).not.toBeInTheDocument()
            );
        });

        it('re-enables Sign in button after login fails', async () => {
            mockLogin.mockRejectedValue({});
            renderPage();
            await fillAndSubmit('bad@email.com', 'badpass');
            await waitFor(() =>
                expect(getSignInButton()).not.toBeDisabled()
            );
        });
    });
});