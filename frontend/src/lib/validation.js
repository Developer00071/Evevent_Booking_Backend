/** Client-side rules mirroring the API validators (the API still validates everything). */
export const emailRules = {
  required: 'Email is required',
  maxLength: { value: 150, message: 'At most 150 characters' },
  pattern: { value: /^[^\s@]+@[^\s@]+\.[^\s@]+$/, message: 'Enter a valid email address' },
};

export const passwordRules = {
  required: 'Password is required',
  minLength: { value: 8, message: 'At least 8 characters' },
  maxLength: { value: 128, message: 'At most 128 characters' },
  validate: {
    upper: (value) => /[A-Z]/.test(value) || 'Add an uppercase letter',
    lower: (value) => /[a-z]/.test(value) || 'Add a lowercase letter',
    digit: (value) => /[0-9]/.test(value) || 'Add a digit',
    symbol: (value) => /[^a-zA-Z0-9]/.test(value) || 'Add a symbol',
  },
};
