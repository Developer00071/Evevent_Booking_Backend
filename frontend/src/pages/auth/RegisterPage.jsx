import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router-dom';
import { authApi } from '../../api/endpoints.js';
import { Alert, Button, Field, Input } from '../../components/ui.jsx';
import { applyFieldErrors, getErrorMessage } from '../../lib/errors.js';
import { emailRules, passwordRules } from '../../lib/validation.js';
import AuthCard from './AuthCard.jsx';

const accountTypes = [
  { value: 'attendee', title: 'I want to attend', text: 'Find events and buy tickets' },
  { value: 'organizer', title: 'I organize events', text: 'Create events and sell tickets' },
];

export default function RegisterPage() {
  const [type, setType] = useState('attendee');
  const [error, setError] = useState(null);
  const [registeredEmail, setRegisteredEmail] = useState(null);
  const { register, handleSubmit, watch, setError: setFieldError, formState: { errors, isSubmitting } } = useForm();

  const onSubmit = async ({ confirmPassword, ...values }) => {
    setError(null);
    try {
      if (type === 'organizer') {
        await authApi.registerOrganizer(values);
      } else {
        await authApi.register(values);
      }
      setRegisteredEmail(values.email);
    } catch (exception) {
      if (!applyFieldErrors(exception, setFieldError)) setError(getErrorMessage(exception));
    }
  };

  if (registeredEmail) {
    return (
      <AuthCard title="Check your email" subtitle={`We sent a confirmation link to ${registeredEmail}.`}>
        <p className="text-sm text-slate-600">Open the link in the email to activate your account, then sign in.</p>
        <Link to="/login" className="mt-6 inline-block text-sm font-semibold text-fuchsia-600">Go to sign in →</Link>
      </AuthCard>
    );
  }

  return (
    <AuthCard
      title="Create an account"
      footer={<>Already registered? <Link to="/login" className="font-semibold text-fuchsia-600">Sign in</Link></>}
    >
      <div className="mb-6 grid grid-cols-2 gap-3" role="radiogroup" aria-label="Account type">
        {accountTypes.map((option) => (
          <button
            key={option.value}
            type="button"
            role="radio"
            aria-checked={type === option.value}
            onClick={() => setType(option.value)}
            className={`rounded-xl p-3 text-left ring-1 transition ${type === option.value ? 'bg-fuchsia-50 ring-2 ring-fuchsia-500' : 'ring-slate-200 hover:bg-slate-50'}`}
          >
            <span className="block text-sm font-semibold text-slate-900">{option.title}</span>
            <span className="block text-xs text-slate-500">{option.text}</span>
          </button>
        ))}
      </div>

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
        <Alert>{error}</Alert>
        <Field label="Full name" error={errors.fullName?.message}>
          <Input autoComplete="name" invalid={errors.fullName}
            {...register('fullName', { required: 'Full name is required', maxLength: { value: 100, message: 'At most 100 characters' } })} />
        </Field>
        {type === 'organizer' && (
          <>
            <Field label="Company name" error={errors.companyName?.message}>
              <Input invalid={errors.companyName} {...register('companyName', { required: 'Company name is required', maxLength: 100 })} />
            </Field>
            <Field label="Phone (optional)" error={errors.phone?.message}>
              <Input type="tel" {...register('phone')} />
            </Field>
          </>
        )}
        <Field label="Email" error={errors.email?.message}>
          <Input type="email" autoComplete="email" invalid={errors.email} {...register('email', emailRules)} />
        </Field>
        <Field label="Password" error={errors.password?.message} hint="8+ characters with upper and lower case letters, a digit and a symbol">
          <Input type="password" autoComplete="new-password" invalid={errors.password} {...register('password', passwordRules)} />
        </Field>
        <Field label="Repeat password" error={errors.confirmPassword?.message}>
          <Input type="password" autoComplete="new-password" invalid={errors.confirmPassword}
            {...register('confirmPassword', { validate: (value) => value === watch('password') || 'Passwords do not match' })} />
        </Field>
        <Button type="submit" className="w-full" isLoading={isSubmitting}>Create account</Button>
      </form>
    </AuthCard>
  );
}
