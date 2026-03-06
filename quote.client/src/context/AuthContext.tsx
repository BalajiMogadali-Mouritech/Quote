// src/context/AuthContext.tsx
import React, { createContext, useContext, useState, useCallback, ReactNode } from 'react';
import { authApi } from '../services/api';

interface AuthUser {
  userId: number;
  name: string;
  email: string;
  role: 'Admin' | 'SalesManager' | 'SalesRep';
  token: string;
}

interface AuthContextType {
  user: AuthUser | null;
  login: (email: string, password: string) => Promise<void>;
  logout: () => void;
  isAdmin: boolean;
  isManager: boolean;
  isSalesRep: boolean;
  canManageProducts: boolean;
  canApprove: boolean;
}

const AuthContext = createContext<AuthContextType | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(() => {
    try {
      const stored = localStorage.getItem('user');
      return stored ? JSON.parse(stored) : null;
    } catch { return null; }
  });

  const login = useCallback(async (email: string, password: string) => {
    const { data } = await authApi.login(email, password);
    const authUser: AuthUser = {
      userId: data.userId,
      name: data.name,
      email: data.email,
      role: data.role,
      token: data.token,
    };
    localStorage.setItem('token', data.token);
    localStorage.setItem('user', JSON.stringify(authUser));
    setUser(authUser);
  }, []);

  const logout = useCallback(() => {
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    setUser(null);
  }, []);

  const isAdmin = user?.role === 'Admin';
  const isManager = user?.role === 'SalesManager' || isAdmin;
  const isSalesRep = user?.role === 'SalesRep';

  return (
    <AuthContext.Provider value={{
      user,
      login,
      logout,
      isAdmin,
      isManager,
      isSalesRep,
      canManageProducts: isManager,
      canApprove: isManager,
    }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
