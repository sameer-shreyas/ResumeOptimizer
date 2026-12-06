/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{js,ts,jsx,tsx}'],
  theme: {
    extend: {
      colors: {
        // "Red Pen": a resume on white paper, navy ink, and a proofreader's red pen
        // for anything that needs fixing. Green only marks what's already right.
        ink: { DEFAULT: '#14213D', muted: '#58627A', faint: '#8A93A6' },
        canvas: '#FFFFFF',
        paper: '#F7F8FB',
        line: '#E6E8EE',
        accent: { DEFAULT: '#14213D', dark: '#0B1428', soft: '#EEF1F6' },
        good: { DEFAULT: '#1E7A55', soft: '#EAF4EF' },
        warn: { DEFAULT: '#B26B12', soft: '#FBF1E2' },
        bad: { DEFAULT: '#C0262D', soft: '#FDEAEA' },
      },
      fontFamily: {
        serif: ['"Source Serif 4"', 'Georgia', 'serif'],
        sans: ['Figtree', 'system-ui', '-apple-system', 'Segoe UI', 'sans-serif'],
      },
      boxShadow: {
        panel: '0 1px 2px rgba(23, 32, 51, 0.05), 0 8px 24px -12px rgba(23, 32, 51, 0.12)',
      },
    },
  },
  plugins: [],
};
