import { Link, useParams } from 'react-router-dom';
import { eventsApi, reportsApi } from '../../api/endpoints.js';
import { AsyncContent, Card, EmptyState, PageHeader } from '../../components/ui.jsx';
import { formatMoney } from '../../lib/format.js';
import { useAsync } from '../../lib/useAsync.js';

function Bar({ value }) {
  return (
    <div className="h-2 w-full rounded-full bg-slate-100">
      <div className="h-2 rounded-full bg-gradient-to-r from-violet-500 to-orange-400" style={{ width: `${Math.min(100, value)}%` }} />
    </div>
  );
}

export default function EventSalesPage() {
  const { id } = useParams();
  const { data, isLoading, error, reload } = useAsync(() => Promise.all([eventsApi.get(id), reportsApi.eventSales(id)]), [id]);
  const [event, sales] = data ?? [];
  const totalRevenue = sales?.reduce((sum, row) => sum + row.revenue, 0) ?? 0;
  const totalSold = sales?.reduce((sum, row) => sum + row.ticketsSold, 0) ?? 0;

  return (
    <AsyncContent isLoading={isLoading} error={error} onRetry={reload}>
      {event && (
        <>
          <PageHeader kicker="Flight report" title="Sales report" subtitle={<Link to={`/events/${id}`} className="text-fuchsia-600">{event.title}</Link>} />
          <div className="mb-6 grid gap-4 sm:grid-cols-2">
            <Card><p className="text-sm text-slate-500">Revenue (paid)</p><p className="mt-1 text-3xl font-bold">{formatMoney(totalRevenue)}</p></Card>
            <Card><p className="text-sm text-slate-500">Tickets sold</p><p className="mt-1 text-3xl font-bold">{totalSold}</p></Card>
          </div>
          {sales.length === 0 ? (
            <EmptyState icon="📊" title="No ticket types" text="Add ticket types to start selling." />
          ) : (
            <Card className="overflow-x-auto p-0">
              <table className="min-w-full divide-y divide-slate-200 text-sm">
                <thead className="bg-slate-50 text-left text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-4 py-3">Ticket type</th>
                    <th className="px-4 py-3">Sold</th>
                    <th className="px-4 py-3">Revenue</th>
                    <th className="px-4 py-3 w-48">Occupancy</th>
                    <th className="px-4 py-3 w-48">Checked in</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {sales.map((row) => (
                    <tr key={row.ticketTypeId}>
                      <td className="px-4 py-3 font-medium">{row.ticketTypeName}</td>
                      <td className="px-4 py-3">{row.ticketsSold}</td>
                      <td className="px-4 py-3">{formatMoney(row.revenue)}</td>
                      <td className="px-4 py-3"><Bar value={row.occupancyPercentage} /><span className="text-xs text-slate-500">{row.occupancyPercentage}%</span></td>
                      <td className="px-4 py-3"><Bar value={row.checkInPercentage} /><span className="text-xs text-slate-500">{row.checkInPercentage}%</span></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </Card>
          )}
        </>
      )}
    </AsyncContent>
  );
}
