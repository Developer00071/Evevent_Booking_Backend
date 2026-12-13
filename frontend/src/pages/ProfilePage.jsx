import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { useNavigate } from 'react-router-dom';
import { attendeesApi, authApi } from '../api/endpoints.js';
import { useAuth } from '../auth/AuthContext.jsx';
import { hasRole, Roles } from '../auth/roles.js';
import { Alert, Button, Card, Field, Input, PageHeader, Textarea } from '../components/ui.jsx';
import { applyFieldErrors, getErrorMessage } from '../lib/errors.js';
import { passwordRules } from '../lib/validation.js';

export default function ProfilePage() {
  const { user } = useAuth();
  return (
    <>
      <PageHeader kicker="Passport" title="Profile" />
      <div className="grid gap-6 lg:grid-cols-2">
        <Card>
          <h2 className="font-semibold text-slate-900">Account</h2>
          <dl className="mt-4 space-y-2 text-sm">
            <div className="flex justify-between"><dt className="text-slate-500">Name</dt><dd>{user.fullName}</dd></div>
            <div className="flex justify-between"><dt className="text-slate-500">Email</dt><dd>{user.email}</dd></div>
            <div className="flex justify-between"><dt className="text-slate-500">Role</dt><dd>{user.role}</dd></div>
          </dl>
        </Card>
        {hasRole(user, Roles.Attendee) && <AttendeeProfileForm attendeeId={user.attendeeId} />}
        <ChangePasswordForm />
      </div>
    </>
  );
}

function AttendeeProfileForm({ attendeeId }) {
  const [message, setMessage] = useState(null);
  const [error, setError] = useState(null);
  const { register, handleSubmit, reset, setError: setFieldError, formState: { isSubmitting } } = useForm();

  useEffect(() => {
    attendeesApi.profile(attendeeId)
      .then((profile) => reset({ city: profile.city ?? '', bio: profile.bio ?? '', dateOfBirth: profile.dateOfBirth?.slice(0, 10) ?? '' }))
      .catch((exception) => setError(getErrorMessage(exception)));
  }, [attendeeId, reset]);

  const save = handleSubmit(async (values) => {
    setMessage(null);
    setError(null);
    try {
      await attendeesApi.updateProfile(attendeeId, {
        city: values.city || null,
        bio: values.bio || null,
        dateOfBirth: values.dateOfBirth ? new Date(`${values.dateOfBirth}T00:00:00Z`).toISOString() : null,
      });
      setMessage('Profile saved.');
    } catch (exception) {
      if (!applyFieldErrors(exception, setFieldError)) setError(getErrorMessage(exception));
    }
  });

  return (
    <Card>
      <h2 className="font-semibold text-slate-900">About you</h2>
      <form onSubmit={save} className="mt-4 space-y-4">
        <Alert>{error}</Alert>
        <Alert type="success">{message}</Alert>
        <Field label="City"><Input maxLength={100} {...register('city')} /></Field>
        <Field label="Date of birth"><Input type="date" {...register('dateOfBirth')} /></Field>
        <Field label="Bio"><Textarea maxLength={1000} {...register('bio')} /></Field>
        <Button type="submit" isLoading={isSubmitting}>Save</Button>
      </form>
    </Card>
  );
}

function ChangePasswordForm() {
  const { logout } = useAuth();
  const navigate = useNavigate();
  const [error, setError] = useState(null);
  const { register, handleSubmit, watch, setError: setFieldError, formState: { errors, isSubmitting } } = useForm();

  const change = handleSubmit(async ({ currentPassword, newPassword }) => {
    setError(null);
    try {
      await authApi.changePassword({ currentPassword, newPassword });
      await logout();
      navigate('/login', { replace: true });
    } catch (exception) {
      if (!applyFieldErrors(exception, setFieldError, ['currentPassword', 'newPassword'])) setError(getErrorMessage(exception));
    }
  });

  return (
    <Card>
      <h2 className="font-semibold text-slate-900">Change password</h2>
      <p className="mt-1 text-sm text-slate-500">You will be signed out on all devices.</p>
      <form onSubmit={change} className="mt-4 space-y-4" noValidate>
        <Alert>{error}</Alert>
        <Field label="Current password" error={errors.currentPassword?.message}>
          <Input type="password" autoComplete="current-password" {...register('currentPassword', { required: 'Required' })} />
        </Field>
        <Field label="New password" error={errors.newPassword?.message}>
          <Input type="password" autoComplete="new-password" {...register('newPassword', passwordRules)} />
        </Field>
        <Field label="Repeat new password" error={errors.confirm?.message}>
          <Input type="password" autoComplete="new-password"
            {...register('confirm', { validate: (value) => value === watch('newPassword') || 'Passwords do not match' })} />
        </Field>
        <Button type="submit" isLoading={isSubmitting}>Change password</Button>
      </form>
    </Card>
  );
}
