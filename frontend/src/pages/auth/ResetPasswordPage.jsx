import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useSearchParams } from 'react-router-dom';
import { authApi } from '../../api/endpoints.js';
import { Alert, Button, Field, Input } from '../../components/ui.jsx';
import { applyFieldErrors, getErrorMessage } from '../../lib/errors.js';
import { passwordRules } from '../../lib/validation.js';
import AuthCard from './AuthCard.jsx';

export default function ResetPasswordPage() {
  const [params] = useSearchParams();
  const [done, setDone] = useState(false);
  const [error, setError] = useState(null);
  const { register, handleSubmit, watch, setError: setFieldError, formState: { errors, isSubmitting } } = useForm();

  const onSubmit = async ({ newPassword }) => {
    setError(null);
    try {
      await authApi.resetPassword({ userId: Number(params.get('userId')), token: params.get('token') ?? '', newPassword });
      setDone(true);
    } catch (exception) {
      if (!applyFieldErrors(exception, setFieldError, ['newPassword'])) setError(getErrorMessage(exception));
    }
  };

  return (
    <AuthCard title="Choose a new password">
      {done ? (
        <>
          <Alert type="success">Password changed. You can sign in with the new password.</Alert>
          <Link to="/login" className="mt-6 inline-block text-sm font-semibold text-fuchsia-600">Go to sign in →</Link>
        </>
      ) : (
        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
          <Alert>{error}</Alert>
          <Field label="New password" error={errors.newPassword?.message}>
            <Input type="password" autoComplete="new-password" invalid={errors.newPassword} {...register('newPassword', passwordRules)} />
          </Field>
          <Field label="Repeat password" error={errors.confirm?.message}>
            <Input type="password" autoComplete="new-password" invalid={errors.confirm}
              {...register('confirm', { validate: (value) => value === watch('newPassword') || 'Passwords do not match' })} />
          </Field>
          <Button type="submit" className="w-full" isLoading={isSubmitting}>Change password</Button>
        </form>
      )}
    </AuthCard>
  );
}
