/** @type {import('tailwindcss').Config} */
export default {
  content: [
    "./index.html",
    "./src/**/*.{js,ts,jsx,tsx}",
  ],
  theme: {
    extend: {
      colors: {
        primary: {
          DEFAULT: '#994703',
          hover: '#863c01',
          container: '#d97736',
          fixed: '#ffdbc9',
        },
        secondary: {
          DEFAULT: '#46654d',
          hover: '#37533d',
          container: '#c5e9ca',
          fixed: '#c8ebcc',
        },
        surface: {
          DEFAULT: '#fff8f5',
          lowest: '#ffffff',
          low: '#fff1e8',
          container: '#fbebe1',
          high: '#f5e5dc',
          highest: '#efe0d6',
        },
        'on-surface': {
          DEFAULT: '#221a14',
          variant: '#554339',
        },
        outline: {
          DEFAULT: '#887367',
          variant: '#dbc1b4',
        },
        vital: {
          health: '#46654d',
          hunger: '#d97736',
          happiness: '#c08612',
        },
        error: {
          DEFAULT: '#ba1a1a',
          container: '#ffdad6',
        },
      },
      fontFamily: {
        display: ['"Plus Jakarta Sans"', 'sans-serif'],
        sans: ['"Manrope"', '"Nunito Sans"', 'sans-serif'],
      },
      borderRadius: {
        card: '16px',
        control: '10px',
        badge: '8px',
      },
      boxShadow: {
        'warm-xs': '0 1px 4px rgba(44, 36, 30, 0.04)',
        'warm-sm': '0 2px 8px -2px rgba(44, 36, 30, 0.04)',
        'warm-md': '0 6px 16px -2px rgba(74, 52, 38, 0.06)',
        'warm-lg': '0 12px 28px -4px rgba(74, 62, 57, 0.08)',
        wood: '0 4px 20px -2px rgba(74, 52, 38, 0.06), 0 1px 3px 0 rgba(74, 52, 38, 0.04)',
      },
    },
  },
  plugins: [],
};
