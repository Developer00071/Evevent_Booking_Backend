import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { authApi } from '../../api/endpoints.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import { Alert, Button, Field, Input } from '../../components/ui.jsx';
import { getErrorMessage } from '../../lib/errors.js';
import { emailRules } from '../../lib/validation.js';
import AuthCard from './AuthCard.jsx';

export default function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [error, setError] = useState(null);
  const [notConfirmed, setNotConfirmed] = useState(false);
  const [info, setInfo] = useState(null);
  const { register, handleSubmit, getValues, formState: { errors, isSubmitting } } = useForm();

  const onSubmit = async ({ email, password }) => {
    setError(null);
    setInfo(null);
    try {
      await login(email, password);
      navigate(location.state?.from?.pathname ?? '/events', { replace: true });
    } catch (exception) {
      setNotConfirmed(exception.response?.status === 403 && /not confirmed/i.test(exception.response?.data?.detail ?? ''));
      setError(getErrorMessage(exception));
    }
  };

  const resend = async () => {
    await authApi.resendConfirmation(getValues('email'));
    setNotConfirmed(false);
    setError(null);
    setInfo('A new confirmation link has been sent to your email.');
  };

  return (
    <AuthCard
      title="Welcome aboard"
      subtitle="Sign in to book tickets or manage your events."
      footer={<>No account? <Link to="/register" className="font-semibold text-fuchsia-600">Create one</Link></>}
    >
      <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
        <Alert>{error}</Alert>
        <Alert type="success">{info}</Alert>
        {notConfirmed && (
          <Button variant="secondary" className="w-full" onClick={resend}>Resend confirmation email</Button>
        )}
        <Field label="Email" error={errors.email?.message}>
          <Input type="email" autoComplete="email" invalid={errors.email} {...register('email', emailRules)} />
        </Field>
        <Field label="Password" error={errors.password?.message}>
          <Input type="password" autoComplete="current-password" invalid={errors.password}
            {...register('password', { required: 'Password is required' })} />
        </Field>
        <div className="flex justify-end text-sm">
          <Link to="/forgot-password" className="font-medium text-fuchsia-600">Forgot password?</Link>
        </div>
        <Button type="submit" className="w-full" isLoading={isSubmitting}>Sign in</Button>
      </form>
      <div className="mt-6 rounded-xl bg-gradient-to-r from-violet-50 to-orange-50 p-3 text-xs text-slate-600 ring-1 ring-fuchsia-100">
        Demo accounts (password <code className="font-semibold">Demo123!</code>): admin@eventbooking.local ·
        contact@skyline-events.example · alice@example.com
      </div>
    </AuthCard>
  );
}
