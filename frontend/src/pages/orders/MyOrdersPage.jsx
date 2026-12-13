import { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { attendeesApi, ordersApi } from '../../api/endpoints.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import { Confetti, Reveal } from '../../components/effects.jsx';
import Pagination from '../../components/Pagination.jsx';
import { Alert, AsyncContent, Button, ButtonLink, Card, EmptyState, PageHeader, StatusBadge } from '../../components/ui.jsx';
import { getErrorMessage } from '../../lib/errors.js';
import { formatDateTime, formatMoney } from '../../lib/format.js';
import { useAsync } from '../../lib/useAsync.js';

const RESERVATION_MS = 15 * 60 * 1000;

function useNow(intervalMs = 1000) {
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), intervalMs);
    return () => clearInterval(timer);
  }, [intervalMs]);
  return now;
}

export default function MyOrdersPage() {
  const { user } = useAuth();
  const location = useLocation();
  const [page, setPage] = useState(1);
  const { data, isLoading, error, reload } = useAsync(() => attendeesApi.orders(user.attendeeId, { page, pageSize: 10 }), [user.attendeeId, page]);
  const createdOrderId = location.state?.createdOrderId;
  const [celebration, setCelebration] = useState(0);
  const [paidMessage, setPaidMessage] = useState(null);

  const onPaid = (order) => {
    setCelebration((count) => count + 1);
    setPaidMessage(`Order #${order.id} is paid — your boarding passes are ready and on their way to your inbox. Bon voyage! ✈️`);
    reload();
  };

  return (
    <>
      {celebration > 0 && <Confetti key={celebration} />}
      <PageHeader kicker="Itinerary" title="My orders" subtitle="Pay pending orders within 15 minutes, otherwise the reservation expires." />
      {paidMessage && <Alert type="success" className="mb-4">{paidMessage}</Alert>}
      {createdOrderId && !paidMessage && <Alert type="success" className="mb-4">Order #{createdOrderId} created. Your seats are on hold — pay to confirm them.</Alert>}
      <AsyncContent isLoading={isLoading} error={error} onRetry={reload}>
        {data?.items.length === 0 ? (
          <EmptyState icon="🛒" title="No orders yet" text="Find an event and reserve your first tickets." action={<ButtonLink to="/events">Browse events</ButtonLink>} />
        ) : (
          <div className="space-y-4">
            {data?.items.map((order, index) => (
              <Reveal key={order.id} delay={Math.min(index, 4) * 80}>
                <OrderCard order={order} onChanged={reload} onPaid={onPaid} highlight={order.id === createdOrderId} />
              </Reveal>
            ))}
            <Pagination page={data} onChange={setPage} />
          </div>
        )}
      </AsyncContent>
    </>
  );
}

function OrderCard({ order, onChanged, onPaid, highlight }) {
  const now = useNow();
  const [error, setError] = useState(null);
  const [busy, setBusy] = useState(null);
  const expiresAt = new Date(order.createdAt).getTime() + RESERVATION_MS;
  const secondsLeft = Math.max(0, Math.floor((expiresAt - now) / 1000));
  const isPending = order.status === 'Pending';
  const isActive = isPending && secondsLeft > 0;

  const run = async (action, fn) => {
    setError(null);
    setBusy(action);
    try {
      await fn();
      if (action === 'pay') onPaid(order);
      else onChanged();
    } catch (exception) {
      setError(getErrorMessage(exception));
    } finally {
      setBusy(null);
    }
  };

  return (
    <Card className={highlight ? 'ring-2 ring-fuchsia-500' : ''}>
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <div className="flex items-center gap-2">
            <h2 className="font-semibold text-slate-900">Order #{order.id}</h2>
            <StatusBadge status={order.status} />
          </div>
          <p className="mt-1 text-sm text-slate-500">{formatDateTime(order.createdAt)} · {order.tickets[0]?.eventTitle}</p>
        </div>
        <p className="text-lg font-bold text-slate-900">{formatMoney(order.totalAmount)}</p>
      </div>

      <ul className="mt-4 space-y-1 text-sm text-slate-600">
        {order.tickets.map((ticket) => (
          <li key={ticket.code} className="flex justify-between">
            <span>{ticket.ticketTypeName}</span>
            <span>{formatMoney(ticket.price)}</span>
          </li>
        ))}
      </ul>

      <Alert className="mt-3">{error}</Alert>

      {isActive && (
        <div className="mt-4 space-y-3 border-t border-slate-100 pt-4">
          <div className="h-1.5 overflow-hidden rounded-full bg-slate-100" aria-hidden="true">
            <div className="h-full rounded-full bg-gradient-to-r from-orange-400 to-fuchsia-500 transition-all duration-1000"
              style={{ width: `${(secondsLeft / (RESERVATION_MS / 1000)) * 100}%` }} />
          </div>
          <div className="flex flex-wrap items-center gap-3">
          <span className="text-sm font-semibold text-amber-700">
            ⏳ Seats held for {Math.floor(secondsLeft / 60)}:{String(secondsLeft % 60).padStart(2, '0')}
          </span>
          <div className="ml-auto flex gap-2">
            <Button variant="secondary" isLoading={busy === 'cancel'} onClick={() => run('cancel', () => ordersApi.cancel(order.id))}>Cancel</Button>
            <Button isLoading={busy === 'pay'} onClick={() => run('pay', () => ordersApi.pay(order.id))}>Pay {formatMoney(order.totalAmount)}</Button>
          </div>
          </div>
        </div>
      )}
      {isPending && !isActive && <p className="mt-4 text-sm text-slate-500">The reservation has expired.</p>}
      {order.status === 'Paid' && <ButtonLink variant="ghost" to="/tickets" className="mt-3 px-0">View boarding passes →</ButtonLink>}
    </Card>
  );
}
