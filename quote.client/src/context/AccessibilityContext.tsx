// src/context/AccessibilityContext.tsx
import { createContext, useContext, useState, useCallback, useEffect, ReactNode } from 'react';

interface AccessibilityContextType {
  colorBlindMode: boolean;
  toggleColorBlindMode: () => void;
  highContrastMode: boolean;
  toggleHighContrastMode: () => void;
}

const AccessibilityContext = createContext<AccessibilityContextType | null>(null);

const STORAGE_KEY = 'a11y-preferences';

export function AccessibilityProvider({ children }: { children: ReactNode }) {
  const [colorBlindMode, setColorBlindMode] = useState(() => {
    try {
      const stored = localStorage.getItem(STORAGE_KEY);
      return stored ? JSON.parse(stored).colorBlindMode ?? false : false;
    } catch { return false; }
  });

  const [highContrastMode, setHighContrastMode] = useState(() => {
    try {
      const stored = localStorage.getItem(STORAGE_KEY);
      return stored ? JSON.parse(stored).highContrastMode ?? false : false;
    } catch { return false; }
  });

  useEffect(() => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ colorBlindMode, highContrastMode }));
    const root = document.documentElement;
    root.classList.toggle('cb-mode', colorBlindMode);
    root.classList.toggle('hc-mode', highContrastMode);
  }, [colorBlindMode, highContrastMode]);

  const toggleColorBlindMode = useCallback(() => setColorBlindMode((v: boolean) => !v), []);
  const toggleHighContrastMode = useCallback(() => setHighContrastMode((v: boolean) => !v), []);

  return (
    <AccessibilityContext.Provider value={{ colorBlindMode, toggleColorBlindMode, highContrastMode, toggleHighContrastMode }}>
      {children}
    </AccessibilityContext.Provider>
  );
}

export function useAccessibility() {
  const ctx = useContext(AccessibilityContext);
  if (!ctx) throw new Error('useAccessibility must be used within AccessibilityProvider');
  return ctx;
}
