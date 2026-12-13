import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router-dom';
import { authApi } from '../../api/endpoints.js';
import { Alert, Button, Field, Input } from '../../components/ui.jsx';
import { getErrorMessage } from '../../lib/errors.js';
import { emailRules } from '../../lib/validation.js';
import AuthCard from './AuthCard.jsx';

export default function ForgotPasswordPage() {
  const [message, setMessage] = useState(null);
  const [error, setError] = useState(null);
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm();

  const onSubmit = async ({ email }) => {
    setError(null);
    try {
      const response = await authApi.forgotPassword(email);
      setMessage(response.message);
    } catch (exception) {
      setError(getErrorMessage(exception));
    }
  };

  return (
    <AuthCard
      title="Forgot password"
      subtitle="Enter your email and we'll send you a link to choose a new password."
      footer={<Link to="/login" className="font-semibold text-fuchsia-600">← Back to sign in</Link>}
    >
      {message ? (
        <Alert type="success">{message}</Alert>
      ) : (
        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
          <Alert>{error}</Alert>
          <Field label="Email" error={errors.email?.message}>
            <Input type="email" autoComplete="email" invalid={errors.email} {...register('email', emailRules)} />
          </Field>
          <Button type="submit" className="w-full" isLoading={isSubmitting}>Send reset link</Button>
        </form>
      )}
    </AuthCard>
  );
}
