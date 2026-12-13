/** Travel flavour for events: destination codes, themes and boarding-pass helpers. */

const CITY_CODES = {
  'new york': 'NYC', boston: 'BOS', chicago: 'CHI', 'san francisco': 'SFO', 'los angeles': 'LAX',
  london: 'LON', paris: 'PAR', berlin: 'BER', tokyo: 'TYO', moscow: 'MOW', tashkent: 'TAS', dubai: 'DXB',
};

export function cityCode(city = '') {
  const key = city.trim().toLowerCase();
  return CITY_CODES[key] ?? key.replace(/[^a-z]/g, '').slice(0, 3).toUpperCase().padEnd(3, 'X');
}

const THEMES = [
  { name: 'sunset', gradient: 'from-violet-600 via-fuchsia-500 to-orange-400', emoji: '🌅', glow: 'shadow-fuchsia-500/30' },
  { name: 'ocean', gradient: 'from-sky-500 via-cyan-500 to-emerald-400', emoji: '🌊', glow: 'shadow-cyan-500/30' },
  { name: 'aurora', gradient: 'from-indigo-600 via-violet-500 to-emerald-400', emoji: '🌌', glow: 'shadow-violet-500/30' },
  { name: 'desert', gradient: 'from-amber-500 via-orange-500 to-rose-500', emoji: '🏜️', glow: 'shadow-orange-500/30' },
  { name: 'neon', gradient: 'from-fuchsia-600 via-pink-500 to-amber-300', emoji: '🎆', glow: 'shadow-pink-500/30' },
  { name: 'alpine', gradient: 'from-slate-700 via-indigo-600 to-sky-400', emoji: '🏔️', glow: 'shadow-indigo-500/30' },
];

const CATEGORY_EMOJI = { music: '🎷', technology: '🛰️', business: '💼', art: '🎨', sports: '🏃' };

/** Stable visual theme for an event id. */
export const themeFor = (id) => THEMES[Math.abs(Number(id) || 0) % THEMES.length];

export const categoryEmoji = (name = '') => CATEGORY_EMOJI[name.toLowerCase()] ?? '✨';

/** Flight-style number from a ticket code, e.g. "TT-98F1". */
export const flightNumber = (code = '') => `TT-${code.replace(/-/g, '').slice(0, 4).toUpperCase()}`;

/** Deterministic barcode bars (widths 1–3) from a ticket code. */
export function barcodeBars(code = '') {
  return code
    .replace(/-/g, '')
    .split('')
    .flatMap((char) => {
      const value = parseInt(char, 16) || 0;
      return [(value % 3) + 1, ((value >> 2) % 2) + 1];
    });
}
