import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { useNavigate, useParams } from 'react-router-dom';
import { catalogApi, eventsApi } from '../../api/endpoints.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import { hasRole, Roles } from '../../auth/roles.js';
import { Alert, AsyncContent, Button, Card, Field, Input, PageHeader, Select, Textarea } from '../../components/ui.jsx';
import { applyFieldErrors, getErrorMessage } from '../../lib/errors.js';
import { fromDateTimeLocal, toDateTimeLocal } from '../../lib/format.js';
import { useAsync } from '../../lib/useAsync.js';

/** Create a draft event or edit an existing draft. */
export default function EventFormPage() {
  const { id } = useParams();
  const isEdit = Boolean(id);
  const { user } = useAuth();
  const isAdmin = hasRole(user, Roles.Admin);
  const navigate = useNavigate();
  const [error, setError] = useState(null);

  const references = useAsync(
    () => Promise.all([catalogApi.venues(), catalogApi.categories(), isAdmin ? catalogApi.organizers() : Promise.resolve(null)]),
    [isAdmin],
  );
  const existing = useAsync(() => (isEdit ? eventsApi.get(id) : Promise.resolve(null)), [id]);

  const { register, handleSubmit, reset, setError: setFieldError, formState: { errors, isSubmitting } } = useForm({
    defaultValues: { title: '', description: '', startDate: '', endDate: '', venueId: '', organizerId: '', categoryIds: [] },
  });

  useEffect(() => {
    const event = existing.data;
    if (!event) return;
    reset({
      title: event.title,
      description: event.description ?? '',
      startDate: toDateTimeLocal(event.startDate),
      endDate: toDateTimeLocal(event.endDate),
      venueId: String(event.venue.id),
      organizerId: String(event.organizerId),
      categoryIds: event.categories.map((category) => String(category.id)),
    });
  }, [existing.data, reset]);

  const onSubmit = async (values) => {
    setError(null);
    const body = {
      title: values.title,
      description: values.description || null,
      startDate: fromDateTimeLocal(values.startDate),
      endDate: fromDateTimeLocal(values.endDate),
      venueId: Number(values.venueId),
      organizerId: isAdmin && values.organizerId ? Number(values.organizerId) : null,
      categoryIds: (values.categoryIds || []).map(Number),
    };
    try {
      if (isEdit) {
        await eventsApi.update(id, body);
        navigate(`/events/${id}`);
      } else {
        const response = await eventsApi.create(body);
        navigate(`/events/${response.data.id}`);
      }
    } catch (exception) {
      if (!applyFieldErrors(exception, setFieldError)) setError(getErrorMessage(exception));
    }
  };

  const [venues, categories, organizers] = references.data ?? [];

  return (
    <>
      <PageHeader kicker="New route" title={isEdit ? 'Edit event' : 'New event'} subtitle="Events are created as drafts. Add ticket types and publish when ready." />
      <AsyncContent isLoading={references.isLoading || existing.isLoading} error={references.error || existing.error}>
        <Card className="max-w-3xl">
          <form onSubmit={handleSubmit(onSubmit)} className="grid gap-5 sm:grid-cols-2" noValidate>
            <Alert className="sm:col-span-2">{error}</Alert>
            <Field label="Title" error={errors.title?.message} className="sm:col-span-2">
              <Input invalid={errors.title} {...register('title', { required: 'Title is required', maxLength: { value: 100, message: 'At most 100 characters' } })} />
            </Field>
            <Field label="Description" error={errors.description?.message} className="sm:col-span-2">
              <Textarea rows={5} {...register('description', { maxLength: { value: 2000, message: 'At most 2000 characters' } })} />
            </Field>
            <Field label="Starts" error={errors.startDate?.message}>
              <Input type="datetime-local" invalid={errors.startDate}
                {...register('startDate', { required: 'Start is required', validate: (value) => new Date(value) > new Date() || 'Must be in the future' })} />
            </Field>
            <Field label="Ends" error={errors.endDate?.message}>
              <Input type="datetime-local" invalid={errors.endDate}
                {...register('endDate', { required: 'End is required', validate: (value, all) => new Date(value) > new Date(all.startDate) || 'Must be after the start' })} />
            </Field>
            <Field label="Venue" error={errors.venueId?.message}>
              <Select invalid={errors.venueId} {...register('venueId', { required: 'Choose a venue' })}>
                <option value="">Choose…</option>
                {venues?.items.map((venue) => <option key={venue.id} value={venue.id}>{venue.name} — {venue.city}</option>)}
              </Select>
            </Field>
            {isAdmin && (
              <Field label="Organizer" error={errors.organizerId?.message}>
                <Select invalid={errors.organizerId} {...register('organizerId', { required: 'Choose an organizer' })}>
                  <option value="">Choose…</option>
                  {organizers?.items.map((organizer) => <option key={organizer.id} value={organizer.id}>{organizer.companyName}</option>)}
                </Select>
              </Field>
            )}
            <fieldset className="sm:col-span-2">
              <legend className="text-sm font-medium text-slate-700">Categories</legend>
              <div className="mt-2 flex flex-wrap gap-3">
                {categories?.items.map((category) => (
                  <label key={category.id} className="flex items-center gap-2 rounded-lg px-3 py-1.5 text-sm ring-1 ring-slate-200">
                    <input type="checkbox" value={category.id} className="accent-fuchsia-600"
                      {...register('categoryIds', { validate: (value) => (value && value.length > 0) || 'Choose at least one category' })} />
                    {category.name}
                  </label>
                ))}
              </div>
              {errors.categoryIds && <p className="mt-1 text-xs text-rose-600">{errors.categoryIds.message}</p>}
            </fieldset>
            <div className="flex gap-2 sm:col-span-2">
              <Button type="submit" isLoading={isSubmitting}>{isEdit ? 'Save changes' : 'Create draft'}</Button>
              <Button variant="ghost" onClick={() => navigate(-1)}>Cancel</Button>
            </div>
          </form>
        </Card>
      </AsyncContent>
    </>
  );
}
