import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { catalogApi, eventsApi } from '../api/endpoints.js';
import { useAuth } from '../auth/AuthContext.jsx';
import { Aurora, CountUp, FlightPath, Marquee, Reveal, TiltCard } from '../components/effects.jsx';
import { ButtonLink, Skeleton } from '../components/ui.jsx';
import EventCard from './events/EventCard.jsx';
import { useAsync } from '../lib/useAsync.js';

const steps = [
  { icon: '🧭', title: 'Pick a destination', text: 'Search concerts, conferences and festivals by city, date, category and price.' },
  { icon: '⏱️', title: 'Hold your seat', text: 'Tickets are reserved for 15 minutes while you check out — nobody can take them.' },
  { icon: '🎫', title: 'Board with your pass', text: 'Get a boarding-pass ticket by email and scan it at the entrance.' },
];

export default function HomePage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [query, setQuery] = useState('');
  const { data } = useAsync(
    () => Promise.all([eventsApi.list({ pageSize: 6, sortBy: 'date' }), catalogApi.venues(), catalogApi.categories()]),
    [],
  );
  const [events, venues, categories] = data ?? [];
  const upcoming = events?.items.filter((item) => new Date(item.startDate) > new Date()).slice(0, 3);
  const cities = [...new Set(venues?.items.map((venue) => venue.city) ?? [])];

  const search = (event) => {
    event.preventDefault();
    navigate(query.trim() ? `/events?search=${encodeURIComponent(query.trim())}` : '/events');
  };

  return (
    <div className="space-y-24">
      {/* Hero */}
      <section className="relative -mx-4 -mt-24 overflow-hidden bg-ink-900 px-4 pb-24 pt-40 text-white sm:mx-0 sm:rounded-b-[3rem]">
        <Aurora />
        <FlightPath className="top-24 opacity-70" />
        <div className="relative mx-auto max-w-3xl text-center">
          <p className="inline-flex animate-pop items-center gap-2 rounded-full bg-white/10 px-4 py-1.5 text-sm font-medium ring-1 ring-white/20 backdrop-blur">
            <span className="h-2 w-2 animate-pulse rounded-full bg-emerald-400" /> Boarding now — {events?.totalCount ?? '…'} trips on sale
          </p>
          <h1 className="mt-6 text-5xl font-black leading-[1.05] sm:text-7xl">
            Every event is a <span className="text-gradient">journey.</span>
          </h1>
          <p className="mx-auto mt-6 max-w-xl text-lg text-slate-300">
            Concerts, conferences and festivals around the world. Find your next destination and grab your boarding pass in seconds.
          </p>
          <form onSubmit={search} className="glass-dark mx-auto mt-10 flex max-w-xl items-center gap-2 rounded-2xl p-2 shadow-2xl shadow-fuchsia-900/30">
            <span className="pl-3 text-xl" aria-hidden="true">🔎</span>
            <input
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              placeholder="Where to? Try “jazz” or “summit”"
              aria-label="Search events"
              className="min-w-0 flex-1 bg-transparent px-2 py-3 text-white placeholder:text-slate-400 focus:outline-none"
            />
            <button type="submit" className="shine rounded-xl bg-gradient-to-r from-violet-600 via-fuchsia-600 to-orange-500 px-5 py-3 text-sm font-semibold shadow-lg">
              Take off
            </button>
          </form>
          <div className="mt-6 flex flex-wrap justify-center gap-2 text-sm">
            {categories?.items.map((category) => (
              <Link key={category.id} to={`/events?categoryId=${category.id}`}
                className="rounded-full bg-white/10 px-3 py-1 ring-1 ring-white/15 transition hover:bg-white/20">
                {category.name}
              </Link>
            ))}
          </div>
        </div>
        <Marquee items={cities.length ? cities.map((city) => `Next stop: ${city}`) : null} className="relative mt-16 text-slate-300" />
      </section>

      {/* Stats */}
      <section className="grid gap-4 sm:grid-cols-3">
        {[
          { label: 'Trips on sale', value: events?.totalCount, icon: '🎟️' },
          { label: 'Destinations', value: cities.length || undefined, icon: '🌍' },
          { label: 'Experience types', value: categories?.totalCount, icon: '✨' },
        ].map((stat, index) => (
          <Reveal key={stat.label} delay={index * 120}>
            <div className="rounded-2xl bg-white/80 p-6 text-center shadow-xl shadow-slate-900/[0.04] ring-1 ring-slate-900/5">
              <div className="text-3xl">{stat.icon}</div>
              <p className="mt-2 font-display text-4xl font-black text-slate-900">{stat.value === undefined ? '—' : <CountUp value={stat.value} />}</p>
              <p className="text-sm font-medium text-slate-500">{stat.label}</p>
            </div>
          </Reveal>
        ))}
      </section>

      {/* Upcoming */}
      <section>
        <Reveal className="mb-8 flex items-end justify-between gap-4">
          <div>
            <p className="text-sm font-semibold uppercase tracking-widest text-fuchsia-600">Departing soon</p>
            <h2 className="mt-1 text-3xl font-extrabold text-slate-900 sm:text-4xl">Your next adventures</h2>
          </div>
          <ButtonLink to="/events" variant="secondary">All destinations →</ButtonLink>
        </Reveal>
        <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
          {upcoming
            ? upcoming.map((item, index) => (
                <Reveal key={item.id} delay={index * 120}>
                  <EventCard event={item} />
                </Reveal>
              ))
            : [0, 1, 2].map((index) => <Skeleton key={index} className="h-80" />)}
        </div>
      </section>

      {/* How it works */}
      <section className="relative">
        <Reveal className="text-center">
          <p className="text-sm font-semibold uppercase tracking-widest text-fuchsia-600">How it works</p>
          <h2 className="mt-1 text-3xl font-extrabold text-slate-900 sm:text-4xl">Three steps to the gate</h2>
        </Reveal>
        <div className="relative mt-12 grid gap-6 md:grid-cols-3">
          <div className="absolute left-0 right-0 top-12 hidden border-t-2 border-dashed border-fuchsia-300 md:block" aria-hidden="true" />
          {steps.map((step, index) => (
            <Reveal key={step.title} delay={index * 150}>
              <TiltCard className="rounded-2xl">
                <div className="relative rounded-2xl bg-white p-6 shadow-xl shadow-slate-900/5 ring-1 ring-slate-900/5">
                  <div className="grid h-14 w-14 place-items-center rounded-2xl bg-gradient-to-br from-violet-600 via-fuchsia-600 to-orange-500 text-2xl shadow-lg shadow-fuchsia-500/30">
                    {step.icon}
                  </div>
                  <p className="mt-4 text-xs font-bold uppercase tracking-widest text-slate-400">Step {index + 1}</p>
                  <h3 className="mt-1 text-xl font-bold text-slate-900">{step.title}</h3>
                  <p className="mt-2 text-sm text-slate-500">{step.text}</p>
                </div>
              </TiltCard>
            </Reveal>
          ))}
        </div>
      </section>

      {/* CTA */}
      <Reveal>
        <section className="relative overflow-hidden rounded-[2rem] bg-ink-900 px-8 py-14 text-center text-white">
          <Aurora />
          <div className="relative">
            <h2 className="text-3xl font-extrabold sm:text-4xl">Hosting an event? <span className="text-gradient">Open the gates.</span></h2>
            <p className="mx-auto mt-3 max-w-xl text-slate-300">Create events, sell tickets, check in guests at the door and watch sales in real time.</p>
            <div className="mt-8 flex flex-wrap justify-center gap-3">
              <ButtonLink to={user ? '/organizer' : '/register'} variant="light">{user ? 'Go to organizer panel' : 'Become an organizer'}</ButtonLink>
              <ButtonLink to="/events" variant="secondary" className="bg-white/10 text-white ring-white/20 hover:bg-white/20">Explore events</ButtonLink>
            </div>
          </div>
        </section>
      </Reveal>
    </div>
  );
}
