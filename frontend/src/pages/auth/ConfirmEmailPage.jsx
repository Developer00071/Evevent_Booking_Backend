import { useEffect, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { authApi } from '../../api/endpoints.js';
import { Alert, PageSpinner } from '../../components/ui.jsx';
import { getErrorMessage } from '../../lib/errors.js';
import AuthCard from './AuthCard.jsx';

export default function ConfirmEmailPage() {
  const [params] = useSearchParams();
  const [state, setState] = useState({ status: 'loading', message: null });
  const sent = useRef(false);

  useEffect(() => {
    if (sent.current) return; // StrictMode runs effects twice in development
    sent.current = true;
    authApi
      .confirmEmail({ userId: Number(params.get('userId')), token: params.get('token') ?? '' })
      .then((response) => setState({ status: 'success', message: response.message }))
      .catch((error) => setState({ status: 'error', message: getErrorMessage(error) }));
  }, [params]);

  return (
    <AuthCard title="Email confirmation">
      {state.status === 'loading' && <PageSpinner />}
      {state.status === 'success' && <Alert type="success">{state.message}</Alert>}
      {state.status === 'error' && <Alert>{state.message} You can request a new link on the sign-in page.</Alert>}
      {state.status !== 'loading' && (
        <Link to="/login" className="mt-6 inline-block text-sm font-semibold text-fuchsia-600">Go to sign in →</Link>
      )}
    </AuthCard>
  );
}
