import { useCallback, useState } from 'react';
import { Link } from 'react-router-dom';
import { catalogApi, ticketsApi } from '../../api/endpoints.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import { hasRole, Roles } from '../../auth/roles.js';
import Pagination from '../../components/Pagination.jsx';
import QrScannerDialog from '../../components/QrScannerDialog.jsx';
import { Alert, AsyncContent, Button, ButtonLink, Card, EmptyState, Field, Input, PageHeader, StatusBadge } from '../../components/ui.jsx';
import { getErrorMessage } from '../../lib/errors.js';
import { formatDateTime, formatMoney } from '../../lib/format.js';
import { useAsync } from '../../lib/useAsync.js';

export default function OrganizerDashboardPage() {
  const { user } = useAuth();
  return (
    <>
      <PageHeader
        kicker="Mission control"
        title="Organizer"
        subtitle={hasRole(user, Roles.Admin) ? 'Admins can create events for any organizer and check in any ticket.' : 'Your events, sales and check-in.'}
        actions={<ButtonLink to="/events/new">+ New event</ButtonLink>}
      />
      <div className="grid gap-8 lg:grid-cols-3">
        <div className="lg:col-span-2">{user.organizerId ? <MyEvents organizerId={user.organizerId} /> : <AdminHint />}</div>
        <CheckInPanel />
      </div>
    </>
  );
}

function AdminHint() {
  return <EmptyState icon="🛠️" title="Admin account" text="Open an event from the catalog to manage it, or create a new event for an organizer." />;
}

function MyEvents({ organizerId }) {
  const [page, setPage] = useState(1);
  const { data, isLoading, error, reload } = useAsync(() => catalogApi.organizerEvents(organizerId, { page, pageSize: 10 }), [organizerId, page]);

  return (
    <AsyncContent isLoading={isLoading} error={error} onRetry={reload}>
      {data?.items.length === 0 ? (
        <EmptyState icon="📅" title="No events yet" text="Create your first event — it starts as a draft." action={<ButtonLink to="/events/new">Create event</ButtonLink>} />
      ) : (
        <Card className="p-0">
          <ul className="divide-y divide-slate-100">
            {data?.items.map((event) => (
              <li key={event.id} className="flex flex-wrap items-center justify-between gap-3 px-5 py-4">
                <div>
                  <Link to={`/events/${event.id}`} className="font-medium text-slate-900 hover:text-fuchsia-600">{event.title}</Link>
                  <p className="text-sm text-slate-500">{formatDateTime(event.startDate)} · {event.city} · {event.minPrice === null ? 'no tickets' : `from ${formatMoney(event.minPrice)}`}</p>
                </div>
                <div className="flex items-center gap-3">
                  <StatusBadge status={event.status} />
                  <Link to={`/events/${event.id}/sales`} className="text-sm font-medium text-fuchsia-600">Sales</Link>
                </div>
              </li>
            ))}
          </ul>
          <div className="px-5 pb-4"><Pagination page={data} onChange={setPage} /></div>
        </Card>
      )}
    </AsyncContent>
  );
}

/** Check-in at the entrance: look up a ticket by its code and mark it as used. */
function CheckInPanel() {
  const [code, setCode] = useState('');
  const [ticket, setTicket] = useState(null);
  const [message, setMessage] = useState(null);
  const [error, setError] = useState(null);
  const [busy, setBusy] = useState(false);
  const [scanning, setScanning] = useState(false);

  const find = useCallback(async (value) => {
    setError(null);
    setMessage(null);
    setTicket(null);
    setBusy(true);
    try {
      setTicket(await ticketsApi.get(value.trim()));
    } catch (exception) {
      setError(exception.response?.status === 404 ? 'Ticket not found.' : getErrorMessage(exception));
    } finally {
      setBusy(false);
    }
  }, []);

  const lookup = (event) => {
    event.preventDefault();
    find(code);
  };

  const onScanned = useCallback((scanned) => {
    setScanning(false);
    setCode(scanned);
    find(scanned);
  }, [find]);

  const checkIn = async () => {
    setError(null);
    setBusy(true);
    try {
      await ticketsApi.checkIn(ticket.code);
      setTicket({ ...ticket, isCheckedIn: true });
      setMessage('✅ Checked in. Enjoy the event!');
    } catch (exception) {
      setError(getErrorMessage(exception));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card className="h-fit">
      <h2 className="text-lg font-semibold text-slate-900">Check-in</h2>
      <Button className="mt-4 w-full" onClick={() => setScanning(true)}>📷 Scan QR code</Button>
      {scanning && <QrScannerDialog onDetected={onScanned} onClose={() => setScanning(false)} />}
      <div className="my-4 flex items-center gap-3 text-xs text-slate-400">
        <span className="h-px flex-1 bg-slate-200" /> or enter the code <span className="h-px flex-1 bg-slate-200" />
      </div>
      <form onSubmit={lookup} className="space-y-3">
        <Field label="Ticket code">
          <Input value={code} onChange={(e) => setCode(e.target.value)} placeholder="xxxxxxxx-xxxx-…" className="font-mono" />
        </Field>
        <Button type="submit" variant="secondary" className="w-full" isLoading={busy && !ticket} disabled={!code.trim()}>Find ticket</Button>
      </form>
      <Alert className="mt-3">{error}</Alert>
      <Alert type="success" className="mt-3">{message}</Alert>
      {ticket && (
        <div className="mt-4 space-y-2 rounded-lg bg-slate-50 p-4 text-sm">
          <p className="font-semibold text-slate-900">{ticket.eventTitle}</p>
          <p className="text-slate-600">{ticket.ticketTypeName} · {formatMoney(ticket.price)}</p>
          {ticket.isCheckedIn ? (
            <StatusBadge status="CheckedIn" label="Already checked in" />
          ) : (
            <Button className="w-full" isLoading={busy} onClick={checkIn}>Check in</Button>
          )}
        </div>
      )}
    </Card>
  );
}
