// src/components/AccessibilityPanel.tsx
import { useAccessibility } from '../context/AccessibilityContext';

interface Props {
  collapsed?: boolean;
}

export default function AccessibilityPanel({ collapsed }: Props) {
  const { colorBlindMode, toggleColorBlindMode, highContrastMode, toggleHighContrastMode } = useAccessibility();

  return (
    <div
      className={`px-3 py-2 ${collapsed ? 'flex flex-col items-center gap-1' : 'space-y-1.5'}`}
      role="region"
      aria-label="Accessibility settings"
    >
      {!collapsed && (
        <p className="text-[10px] uppercase tracking-widest font-semibold text-slate-500 mb-1.5">
          Accessibility
        </p>
      )}

      {/* Color Blind Mode Toggle */}
      <button
        onClick={toggleColorBlindMode}
        title="Color blind friendly mode"
        aria-pressed={colorBlindMode}
        className={`flex items-center gap-2 w-full text-xs font-medium rounded-lg transition-colors ${
          collapsed ? 'justify-center px-2 py-2' : 'px-3 py-2'
        } ${
          colorBlindMode
            ? 'bg-amber-600 text-white'
            : 'text-slate-400 hover:bg-slate-800 hover:text-white'
        }`}
      >
        <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8} aria-hidden="true">
          <path strokeLinecap="round" strokeLinejoin="round" d="M2.036 12.322a1.012 1.012 0 010-.639C3.423 7.51 7.36 4.5 12 4.5c4.638 0 8.573 3.007 9.963 7.178.07.207.07.431 0 .639C20.577 16.49 16.64 19.5 12 19.5c-4.638 0-8.573-3.007-9.963-7.178z" />
          <path strokeLinecap="round" strokeLinejoin="round" d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
        </svg>
        {!collapsed && <span>Color Blind Mode</span>}
      </button>

      {/* High Contrast Mode Toggle */}
      <button
        onClick={toggleHighContrastMode}
        title="High contrast mode"
        aria-pressed={highContrastMode}
        className={`flex items-center gap-2 w-full text-xs font-medium rounded-lg transition-colors ${
          collapsed ? 'justify-center px-2 py-2' : 'px-3 py-2'
        } ${
          highContrastMode
            ? 'bg-yellow-500 text-black'
            : 'text-slate-400 hover:bg-slate-800 hover:text-white'
        }`}
      >
        <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.8} aria-hidden="true">
          <circle cx="12" cy="12" r="9" />
          <path d="M12 3v18" />
          <path d="M12 3a9 9 0 010 18" fill="currentColor" />
        </svg>
        {!collapsed && <span>High Contrast</span>}
      </button>
    </div>
  );
}
