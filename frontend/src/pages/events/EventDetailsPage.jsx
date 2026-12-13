import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { eventsApi, ordersApi } from '../../api/endpoints.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import { canManageEvent, hasRole, Roles } from '../../auth/roles.js';
import { Aurora, Reveal } from '../../components/effects.jsx';
import Pagination from '../../components/Pagination.jsx';
import { Alert, AsyncContent, Button, ButtonLink, Card, Field, Input, Select, StatusBadge, Textarea } from '../../components/ui.jsx';
import { applyFieldErrors, getErrorMessage } from '../../lib/errors.js';
import { formatDateTime, formatDayMonth, formatMoney, formatTime } from '../../lib/format.js';
import { categoryEmoji, cityCode, themeFor } from '../../lib/travel.js';
import { useAsync } from '../../lib/useAsync.js';

export default function EventDetailsPage() {
  const { id } = useParams();
  const { user } = useAuth();
  const { data: event, isLoading, error, reload } = useAsync(() => eventsApi.get(id), [id]);

  return (
    <AsyncContent isLoading={isLoading} error={error} onRetry={reload}>
      {event && (
        <div className="space-y-8">
          <EventHero event={event} />
        <div className="grid gap-8 lg:grid-cols-3">
          <div className="space-y-6 lg:col-span-2">
            <EventInfo event={event} />
            {canManageEvent(user, event.organizerId) && <ManagePanel event={event} onChanged={reload} />}
            <Reviews event={event} />
          </div>
          <div className="lg:col-span-1">
            <TicketsPanel event={event} />
          </div>
        </div>
        </div>
      )}
    </AsyncContent>
  );
}

function EventHero({ event }) {
  const theme = themeFor(event.id);
  const code = cityCode(event.venue.city);
  return (
    <section className={`relative -mx-4 overflow-hidden bg-gradient-to-br ${theme.gradient} bg-[length:200%_200%] animate-gradient px-6 py-10 text-white sm:mx-0 sm:rounded-[2rem] sm:px-10`}>
      <Aurora className="opacity-60" />
      <span className="absolute -bottom-10 right-4 select-none font-display text-[10rem] font-black leading-none text-white/15" aria-hidden="true">{code}</span>
      <div className="relative">
        <div className="flex flex-wrap items-center gap-2">
          <StatusBadge status={event.status} />
          {event.categories.map((category) => (
            <span key={category.id} className="rounded-full bg-white/20 px-3 py-0.5 text-xs font-semibold backdrop-blur">
              {categoryEmoji(category.name)} {category.name}
            </span>
          ))}
        </div>
        <h1 className="mt-4 max-w-3xl text-4xl font-black leading-tight drop-shadow-sm sm:text-5xl">{event.title}</h1>
        <p className="mt-2 text-white/80">Hosted by <span className="font-semibold text-white">{event.organizerName}</span></p>

        <div className="mt-8 grid max-w-3xl grid-cols-2 gap-3 sm:grid-cols-4">
          {[
            ['Departs', formatDayMonth(event.startDate), formatTime(event.startDate)],
            ['Arrives', formatDayMonth(event.endDate), formatTime(event.endDate)],
            ['Destination', code, event.venue.city],
            ['Rating', event.reviewsCount ? `★ ${event.averageRating.toFixed(1)}` : '—', event.reviewsCount ? `${event.reviewsCount} reviews` : 'No reviews yet'],
          ].map(([label, value, hint]) => (
            <div key={label} className="glass-dark rounded-2xl px-4 py-3">
              <p className="text-[10px] font-bold uppercase tracking-widest text-white/60">{label}</p>
              <p className="font-display text-xl font-extrabold">{value}</p>
              <p className="truncate text-xs text-white/70">{hint}</p>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

function EventInfo({ event }) {
  return (
    <Reveal>
      <Card>
        <h2 className="text-xl font-bold text-slate-900">About this trip</h2>
        {/* Plain text rendering: React escapes it, user content is never injected as HTML. */}
        <p className="mt-3 whitespace-pre-line text-slate-700">{event.description || 'The organizer has not added a description yet.'}</p>
        <div className="mt-6 flex items-start gap-3 rounded-2xl bg-slate-50 p-4">
          <span className="text-2xl" aria-hidden="true">📍</span>
          <div>
            <p className="font-semibold text-slate-900">{event.venue.name}</p>
            <p className="text-sm text-slate-500">{event.venue.address}, {event.venue.city} · capacity {event.venue.capacity}</p>
            <p className="mt-1 text-sm text-slate-500">{formatDateTime(event.startDate)} – {formatDateTime(event.endDate)}</p>
          </div>
        </div>
      </Card>
    </Reveal>
  );
}

function TicketsPanel({ event }) {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [quantities, setQuantities] = useState({});
  const [error, setError] = useState(null);
  const [isBuying, setIsBuying] = useState(false);
  const canBuy = event.status === 'Published' && new Date(event.startDate) > new Date();
  const total = event.ticketTypes.reduce((sum, type) => sum + (Number(quantities[type.id]) || 0) * type.price, 0);
  const count = Object.values(quantities).reduce((sum, value) => sum + (Number(value) || 0), 0);

  const buy = async () => {
    setError(null);
    setIsBuying(true);
    try {
      const items = Object.entries(quantities)
        .filter(([, quantity]) => Number(quantity) > 0)
        .map(([ticketTypeId, quantity]) => ({ ticketTypeId: Number(ticketTypeId), quantity: Number(quantity) }));
      const response = await ordersApi.create(items);
      navigate('/orders', { state: { createdOrderId: response.data.id } });
    } catch (exception) {
      setError(getErrorMessage(exception));
    } finally {
      setIsBuying(false);
    }
  };

  return (
    <Card className="lg:sticky lg:top-24">
      <h2 className="flex items-center gap-2 text-xl font-bold text-slate-900"><span aria-hidden="true">🎫</span> Choose your class</h2>
      {event.ticketTypes.length === 0 ? (
        <p className="mt-3 text-sm text-slate-500">No ticket types yet.</p>
      ) : (
        <ul className="mt-4 divide-y divide-slate-100">
          {event.ticketTypes.map((type) => (
            <li key={type.id} className="flex items-center justify-between gap-3 py-3.5">
              <div>
                <p className="font-medium text-slate-900">{type.name}</p>
                <p className="text-sm text-slate-500">
                  {type.price === 0 ? 'Free' : formatMoney(type.price)} · {type.available > 0 ? `${type.available} left` : 'Sold out'}
                </p>
              </div>
              {canBuy && hasRole(user, Roles.Attendee) && type.available > 0 && (
                <Select
                  className="w-20"
                  aria-label={`Quantity of ${type.name}`}
                  value={quantities[type.id] ?? 0}
                  onChange={(e) => setQuantities((current) => ({ ...current, [type.id]: e.target.value }))}
                >
                  {[0, 1, 2, 3, 4, 5].filter((n) => n <= type.available).map((n) => <option key={n} value={n}>{n}</option>)}
                </Select>
              )}
            </li>
          ))}
        </ul>
      )}

      <Alert className="mt-4">{error}</Alert>

      {!canBuy && <p className="mt-4 text-sm text-slate-500">Tickets are not on sale for this event.</p>}
      {canBuy && !user && (
        <ButtonLink to="/login" className="mt-4 w-full" state={{ from: { pathname: `/events/${event.id}` } }}>Sign in to buy tickets</ButtonLink>
      )}
      {canBuy && user && !hasRole(user, Roles.Attendee) && (
        <p className="mt-4 text-sm text-slate-500">Sign in with an attendee account to buy tickets.</p>
      )}
      {canBuy && hasRole(user, Roles.Attendee) && event.ticketTypes.length > 0 && (
        <div className="mt-4 space-y-3 border-t border-slate-100 pt-4">
          <div className="flex justify-between text-sm">
            <span className="text-slate-500">{count} ticket(s)</span>
            <span className="font-semibold text-slate-900">{formatMoney(total)}</span>
          </div>
          <Button className="w-full" disabled={count === 0 || count > 5} isLoading={isBuying} onClick={buy}>Reserve tickets</Button>
          <p className="text-xs text-slate-500">Tickets are reserved for 15 minutes. Max 5 tickets per event.</p>
        </div>
      )}
    </Card>
  );
}

function ManagePanel({ event, onChanged }) {
  const navigate = useNavigate();
  const [error, setError] = useState(null);
  const [busy, setBusy] = useState(null);
  const ticketForm = useForm({ defaultValues: { name: '', price: '', quantity: '' } });

  const run = async (action, fn, confirmText) => {
    if (confirmText && !window.confirm(confirmText)) return;
    setError(null);
    setBusy(action);
    try {
      await fn();
      if (action === 'delete') navigate('/organizer');
      else onChanged();
    } catch (exception) {
      setError(getErrorMessage(exception));
    } finally {
      setBusy(null);
    }
  };

  const addTicketType = ticketForm.handleSubmit(async (values) => {
    setError(null);
    try {
      await eventsApi.addTicketType(event.id, { name: values.name, price: Number(values.price), quantity: Number(values.quantity) });
      ticketForm.reset();
      onChanged();
    } catch (exception) {
      if (!applyFieldErrors(exception, ticketForm.setError, ['name', 'price', 'quantity'])) setError(getErrorMessage(exception));
    }
  });

  return (
    <Card className="border-l-4 border-fuchsia-500">
      <h2 className="text-lg font-semibold text-slate-900">Manage event</h2>
      <Alert className="mt-3">{error}</Alert>
      <div className="mt-4 flex flex-wrap gap-2">
        {event.status === 'Draft' && <ButtonLink variant="secondary" to={`/events/${event.id}/edit`}>Edit</ButtonLink>}
        {event.status === 'Draft' && (
          <Button isLoading={busy === 'publish'} onClick={() => run('publish', () => eventsApi.publish(event.id))}>Publish</Button>
        )}
        <ButtonLink variant="secondary" to={`/events/${event.id}/sales`}>Sales report</ButtonLink>
        {event.status !== 'Cancelled' && (
          <Button variant="secondary" isLoading={busy === 'cancel'}
            onClick={() => run('cancel', () => eventsApi.cancel(event.id), 'Cancel this event? All orders will be cancelled and buyers notified.')}>
            Cancel event
          </Button>
        )}
        <Button variant="danger" isLoading={busy === 'delete'}
          onClick={() => run('delete', () => eventsApi.remove(event.id), 'Delete this event? This is possible only without active orders.')}>
          Delete
        </Button>
      </div>

      {event.status !== 'Cancelled' && (
        <form onSubmit={addTicketType} className="mt-6 grid gap-3 sm:grid-cols-4 sm:items-end" noValidate>
          <Field label="Ticket type" error={ticketForm.formState.errors.name?.message} className="sm:col-span-2">
            <Input placeholder="e.g. VIP" {...ticketForm.register('name', { required: 'Name is required' })} />
          </Field>
          <Field label="Price" error={ticketForm.formState.errors.price?.message}>
            <Input type="number" min="0" step="0.01" {...ticketForm.register('price', { required: 'Required', min: { value: 0, message: '≥ 0' } })} />
          </Field>
          <Field label="Quantity" error={ticketForm.formState.errors.quantity?.message}>
            <Input type="number" min="1" {...ticketForm.register('quantity', { required: 'Required', min: { value: 1, message: '≥ 1' } })} />
          </Field>
          <Button type="submit" variant="secondary" className="sm:col-span-4 sm:justify-self-start" isLoading={ticketForm.formState.isSubmitting}>
            + Add ticket type
          </Button>
        </form>
      )}
    </Card>
  );
}

function Reviews({ event }) {
  const { user } = useAuth();
  const [page, setPage] = useState(1);
  const { data, isLoading, error, reload } = useAsync(() => eventsApi.reviews(event.id, { page, pageSize: 5 }), [event.id, page]);
  const [formError, setFormError] = useState(null);
  const { register, handleSubmit, reset, formState: { isSubmitting } } = useForm({ defaultValues: { rating: '5', comment: '' } });
  const ended = new Date(event.endDate) < new Date();

  const submit = handleSubmit(async (values) => {
    setFormError(null);
    try {
      await eventsApi.addReview(event.id, { rating: Number(values.rating), comment: values.comment || null });
      reset();
      reload();
    } catch (exception) {
      setFormError(getErrorMessage(exception));
    }
  });

  return (
    <Card>
      <h2 className="text-lg font-semibold text-slate-900">Reviews</h2>
      {ended && hasRole(user, Roles.Attendee) && (
        <form onSubmit={submit} className="mt-4 space-y-3 rounded-lg bg-slate-50 p-4">
          <Alert>{formError}</Alert>
          <Field label="Your rating">
            <Select className="w-32" {...register('rating')}>
              {[5, 4, 3, 2, 1].map((n) => <option key={n} value={n}>{'★'.repeat(n)}</option>)}
            </Select>
          </Field>
          <Field label="Comment (optional)">
            <Textarea maxLength={1000} {...register('comment')} />
          </Field>
          <Button type="submit" isLoading={isSubmitting}>Post review</Button>
        </form>
      )}
      <div className="mt-4">
        <AsyncContent isLoading={isLoading} error={error} onRetry={reload}>
          {data?.items.length === 0 ? (
            <p className="text-sm text-slate-500">No reviews yet.</p>
          ) : (
            <ul className="divide-y divide-slate-100">
              {data?.items.map((review) => (
                <li key={review.id} className="py-3">
                  <div className="flex items-center justify-between">
                    <span className="font-medium text-slate-900">{review.attendeeName}</span>
                    <span className="text-amber-500" aria-label={`${review.rating} of 5`}>{'★'.repeat(review.rating)}</span>
                  </div>
                  {review.comment && <p className="mt-1 text-sm text-slate-600">{review.comment}</p>}
                </li>
              ))}
            </ul>
          )}
          <Pagination page={data} onChange={setPage} />
        </AsyncContent>
      </div>
      <p className="mt-2 text-xs text-slate-400">
        Reviews can be left after the event by attendees who checked in. <Link to="/events" className="underline">Back to events</Link>
      </p>
    </Card>
  );
}
