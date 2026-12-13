import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { catalogApi, eventsApi } from '../../api/endpoints.js';
import { Reveal } from '../../components/effects.jsx';
import Pagination from '../../components/Pagination.jsx';
import { Alert, Button, EmptyState, Field, Input, PageHeader, Select, Skeleton } from '../../components/ui.jsx';
import EventCard from './EventCard.jsx';
import { useAsync } from '../../lib/useAsync.js';

const FILTER_KEYS = ['search', 'city', 'categoryId', 'dateFrom', 'dateTo', 'maxPrice', 'sortBy', 'sortDir'];
const PAGE_SIZE = 9;

/** Public catalog. Filters live in the URL, so a filtered list can be shared and survives reloads. */
export default function EventsPage() {
  const [params, setParams] = useSearchParams();
  const [form, setForm] = useState(() => Object.fromEntries(FILTER_KEYS.map((key) => [key, params.get(key) ?? ''])));
  const { data: categories } = useAsync(() => catalogApi.categories(), []);

  const query = params.toString();
  const { data: page, isLoading, error, reload } = useAsync(() => {
    const request = Object.fromEntries([...new URLSearchParams(query)].filter(([, value]) => value !== ''));
    if (request.dateFrom) request.dateFrom = new Date(request.dateFrom).toISOString();
    if (request.dateTo) request.dateTo = new Date(`${request.dateTo}T23:59:59`).toISOString();
    return eventsApi.list({ pageSize: PAGE_SIZE, ...request });
  }, [query]);

  useEffect(() => {
    setForm(Object.fromEntries(FILTER_KEYS.map((key) => [key, params.get(key) ?? ''])));
  }, [params]);

  const update = (key) => (event) => setForm((current) => ({ ...current, [key]: event.target.value }));

  const apply = (event) => {
    event.preventDefault();
    setParams(Object.fromEntries(Object.entries(form).filter(([, value]) => value !== '')));
  };

  const reset = () => setParams({});
  const goToPage = (number) => {
    const next = new URLSearchParams(params);
    next.set('page', String(number));
    setParams(next);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  };

  return (
    <>
      <PageHeader kicker="Departures board" title={<>Find your next <span className="text-gradient">destination</span></>}
        subtitle="Concerts, conferences, exhibitions and festivals — filter by city, date and budget." />

      <form onSubmit={apply} className="glass mb-10 grid gap-4 rounded-3xl p-5 shadow-xl shadow-slate-900/5 sm:grid-cols-2 lg:grid-cols-4">
        <Field label="Search" className="sm:col-span-2">
          <Input type="search" placeholder="Event title…" value={form.search} onChange={update('search')} />
        </Field>
        <Field label="City">
          <Input placeholder="e.g. New York" value={form.city} onChange={update('city')} />
        </Field>
        <Field label="Category">
          <Select value={form.categoryId} onChange={update('categoryId')}>
            <option value="">All categories</option>
            {categories?.items.map((category) => (
              <option key={category.id} value={category.id}>{category.name}</option>
            ))}
          </Select>
        </Field>
        <Field label="From">
          <Input type="date" value={form.dateFrom} onChange={update('dateFrom')} />
        </Field>
        <Field label="To">
          <Input type="date" value={form.dateTo} onChange={update('dateTo')} />
        </Field>
        <Field label="Max price">
          <Input type="number" min="0" step="1" placeholder="Any" value={form.maxPrice} onChange={update('maxPrice')} />
        </Field>
        <Field label="Sort by">
          <div className="flex gap-2">
            <Select value={form.sortBy || 'date'} onChange={update('sortBy')}>
              <option value="date">Date</option>
              <option value="price">Price</option>
              <option value="title">Title</option>
            </Select>
            <Select value={form.sortDir || 'asc'} onChange={update('sortDir')} aria-label="Sort direction" className="w-24">
              <option value="asc">↑</option>
              <option value="desc">↓</option>
            </Select>
          </div>
        </Field>
        <div className="flex gap-2 sm:col-span-2 lg:col-span-4 lg:justify-end">
          <Button variant="ghost" onClick={reset}>Reset</Button>
          <Button type="submit">Apply filters</Button>
        </div>
      </form>

      {error && (
        <Alert>
          {error} <button type="button" className="font-semibold underline" onClick={reload}>Try again</button>
        </Alert>
      )}
      {isLoading && (
        <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
          {Array.from({ length: 6 }, (_, index) => <Skeleton key={index} className="h-80 rounded-3xl" />)}
        </div>
      )}
      {!isLoading && !error && page?.items.length === 0 && (
        <EmptyState icon="🧭" title="No destinations match" text="Try other filters or clear them." action={<Button variant="secondary" onClick={reset}>Clear filters</Button>} />
      )}
      {!isLoading && !error && page?.items.length > 0 && (
        <>
          <p className="mb-4 text-sm text-slate-500">{page.totalCount} departures found</p>
          <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {page.items.map((item, index) => (
              <Reveal key={item.id} delay={(index % 3) * 100}>
                <EventCard event={item} />
              </Reveal>
            ))}
          </div>
          <Pagination page={page} onChange={goToPage} />
        </>
      )}
    </>
  );
}
