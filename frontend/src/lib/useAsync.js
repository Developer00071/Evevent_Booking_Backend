import { useCallback, useEffect, useState } from 'react';
import { getErrorMessage } from './errors.js';

/**
 * Loads data and tracks loading / error state. `deps` re-run the loader;
 * `reload()` runs it again (e.g. after a mutation).
 */
export function useAsync(loader, deps) {
  const [state, setState] = useState({ data: null, error: null, isLoading: true });
  // eslint-disable-next-line react-hooks/exhaustive-deps
  const run = useCallback(loader, deps);

  const load = useCallback(() => {
    let active = true;
    setState((previous) => ({ ...previous, isLoading: true, error: null }));
    run()
      .then((data) => active && setState({ data, error: null, isLoading: false }))
      .catch((error) => active && setState({ data: null, error: getErrorMessage(error), isLoading: false }));
    return () => {
      active = false;
    };
  }, [run]);

  useEffect(() => load(), [load]);

  return { ...state, reload: load };
}
