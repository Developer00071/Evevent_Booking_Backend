import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router-dom';
import { attendeesApi, catalogApi, reportsApi } from '../../api/endpoints.js';
import Pagination from '../../components/Pagination.jsx';
import { Alert, AsyncContent, Button, Card, Field, Input, PageHeader } from '../../components/ui.jsx';
import { applyFieldErrors, getErrorMessage } from '../../lib/errors.js';
import { formatDate, formatMoney } from '../../lib/format.js';
import { useAsync } from '../../lib/useAsync.js';

const tabs = [
  { id: 'reports', label: 'Top events' },
  { id: 'venues', label: 'Venues' },
  { id: 'attendees', label: 'Attendees' },
  { id: 'organizers', label: 'Organizers' },
];

export default function AdminPage() {
  const [tab, setTab] = useState('reports');
  return (
    <>
      <PageHeader kicker="Control tower" title="Admin" subtitle="Platform-wide data and settings." />
      <div className="mb-6 flex gap-1 overflow-x-auto border-b border-slate-200" role="tablist">
        {tabs.map((item) => (
          <button key={item.id} type="button" role="tab" aria-selected={tab === item.id} onClick={() => setTab(item.id)}
            className={`whitespace-nowrap border-b-2 px-4 py-2 text-sm font-medium ${tab === item.id ? 'border-fuchsia-600 text-fuchsia-700' : 'border-transparent text-slate-500 hover:text-slate-700'}`}>
            {item.label}
          </button>
        ))}
      </div>
      {tab === 'reports' && <TopEvents />}
      {tab === 'venues' && <Venues />}
      {tab === 'attendees' && <Attendees />}
      {tab === 'organizers' && <Organizers />}
    </>
  );
}

function Table({ head, children }) {
  return (
    <Card className="overflow-x-auto p-0">
      <table className="min-w-full divide-y divide-slate-200 text-sm">
        <thead className="bg-slate-50 text-left text-xs uppercase text-slate-500">
          <tr>{head.map((title) => <th key={title} className="px-4 py-3">{title}</th>)}</tr>
        </thead>
        <tbody className="divide-y divide-slate-100">{children}</tbody>
      </table>
    </Card>
  );
}

function TopEvents() {
  const { data, isLoading, error, reload } = useAsync(() => reportsApi.topEvents(10), []);
  return (
    <AsyncContent isLoading={isLoading} error={error} onRetry={reload}>
      <Table head={['#', 'Event', 'Revenue']}>
        {data?.map((row, index) => (
          <tr key={row.eventId}>
            <td className="px-4 py-3 text-slate-400">{index + 1}</td>
            <td className="px-4 py-3"><Link to={`/events/${row.eventId}`} className="font-medium text-fuchsia-600">{row.title}</Link></td>
            <td className="px-4 py-3 font-semibold">{formatMoney(row.revenue)}</td>
          </tr>
        ))}
      </Table>
    </AsyncContent>
  );
}

function Venues() {
  const { data, isLoading, error, reload } = useAsync(() => catalogApi.venues(), []);
  const [actionError, setActionError] = useState(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm();

  const create = handleSubmit(async (values) => {
    setActionError(null);
    try {
      await catalogApi.createVenue({ ...values, capacity: Number(values.capacity) });
      reset();
      reload();
    } catch (exception) {
      if (!applyFieldErrors(exception, setError)) setActionError(getErrorMessage(exception));
    }
  });

  const remove = async (venue) => {
    if (!window.confirm(`Delete venue "${venue.name}"?`)) return;
    setActionError(null);
    try {
      await catalogApi.deleteVenue(venue.id);
      reload();
    } catch (exception) {
      setActionError(getErrorMessage(exception));
    }
  };

  return (
    <div className="space-y-6">
      <Card>
        <h2 className="font-semibold text-slate-900">Add venue</h2>
        <form onSubmit={create} className="mt-4 grid gap-3 sm:grid-cols-5 sm:items-end" noValidate>
          <Field label="Name" error={errors.name?.message}><Input {...register('name', { required: 'Required' })} /></Field>
          <Field label="Address" error={errors.address?.message} className="sm:col-span-2"><Input {...register('address', { required: 'Required' })} /></Field>
          <Field label="City" error={errors.city?.message}><Input {...register('city', { required: 'Required' })} /></Field>
          <Field label="Capacity" error={errors.capacity?.message}><Input type="number" min="1" {...register('capacity', { required: 'Required', min: { value: 1, message: '≥ 1' } })} /></Field>
          <Button type="submit" isLoading={isSubmitting} className="sm:col-span-5 sm:justify-self-start">Add venue</Button>
        </form>
      </Card>
      <Alert>{actionError}</Alert>
      <AsyncContent isLoading={isLoading} error={error} onRetry={reload}>
        <Table head={['Name', 'Address', 'City', 'Capacity', '']}>
          {data?.items.map((venue) => (
            <tr key={venue.id}>
              <td className="px-4 py-3 font-medium">{venue.name}</td>
              <td className="px-4 py-3">{venue.address}</td>
              <td className="px-4 py-3">{venue.city}</td>
              <td className="px-4 py-3">{venue.capacity}</td>
              <td className="px-4 py-3 text-right"><Button variant="ghost" className="text-rose-600" onClick={() => remove(venue)}>Delete</Button></td>
            </tr>
          ))}
        </Table>
      </AsyncContent>
    </div>
  );
}

function Attendees() {
  const [page, setPage] = useState(1);
  const { data, isLoading, error, reload } = useAsync(() => attendeesApi.list({ page, pageSize: 20 }), [page]);
  return (
    <AsyncContent isLoading={isLoading} error={error} onRetry={reload}>
      <Table head={['ID', 'Name', 'Email', 'Registered']}>
        {data?.items.map((attendee) => (
          <tr key={attendee.id}>
            <td className="px-4 py-3 text-slate-400">{attendee.id}</td>
            <td className="px-4 py-3 font-medium">{attendee.fullName}</td>
            <td className="px-4 py-3">{attendee.email}</td>
            <td className="px-4 py-3">{formatDate(attendee.registeredAt)}</td>
          </tr>
        ))}
      </Table>
      <Pagination page={data} onChange={setPage} />
    </AsyncContent>
  );
}

function Organizers() {
  const { data, isLoading, error, reload } = useAsync(() => catalogApi.organizers(), []);
  return (
    <AsyncContent isLoading={isLoading} error={error} onRetry={reload}>
      <Table head={['Company', 'Email', 'Phone']}>
        {data?.items.map((organizer) => (
          <tr key={organizer.id}>
            <td className="px-4 py-3 font-medium">{organizer.companyName}</td>
            <td className="px-4 py-3">{organizer.contactEmail}</td>
            <td className="px-4 py-3">{organizer.phone ?? '—'}</td>
          </tr>
        ))}
      </Table>
    </AsyncContent>
  );
}
