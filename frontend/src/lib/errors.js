/**
 * Turns an Axios error with an RFC 9457 ProblemDetails body into a readable message.
 */
export function getErrorMessage(error, fallback = 'Something went wrong. Please try again.') {
  if (!error?.response) {
    return error?.message === 'Network Error' ? 'Cannot reach the server. Check your connection.' : fallback;
  }
  const problem = error.response.data;
  if (error.response.status === 429) {
    return problem?.detail || 'Too many attempts. Please wait a minute.';
  }
  if (problem?.errors) {
    const first = Object.values(problem.errors).flat()[0];
    if (first) return first;
  }
  return problem?.detail || problem?.title || fallback;
}

const toFieldName = (key) =>
  key
    .split('.')
    .map((part) => part.charAt(0).toLowerCase() + part.slice(1))
    .join('.');

/**
 * Copies field errors from a 400 ValidationProblemDetails into react-hook-form.
 * Returns true when at least one field error was applied.
 */
export function applyFieldErrors(error, setError, knownFields = []) {
  const errors = error?.response?.data?.errors;
  if (!errors) return false;
  let applied = false;
  for (const [key, messages] of Object.entries(errors)) {
    const field = toFieldName(key);
    if (knownFields.length === 0 || knownFields.includes(field)) {
      setError(field, { type: 'server', message: messages[0] });
      applied = true;
    }
  }
  return applied;
}
