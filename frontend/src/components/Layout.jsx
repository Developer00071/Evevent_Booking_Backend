import { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext.jsx';
import { hasRole, Roles } from '../auth/roles.js';
import { Logo } from './effects.jsx';
import { ButtonLink } from './ui.jsx';

const navClassFor = (onDark) => ({ isActive }) =>
  `relative rounded-lg px-3 py-2 text-sm font-semibold transition ${
    isActive
      ? `${onDark ? 'text-white' : 'text-fuchsia-700'} after:absolute after:inset-x-3 after:-bottom-px after:h-0.5 after:rounded-full after:bg-gradient-to-r after:from-violet-500 after:to-orange-400`
      : onDark ? 'text-slate-300 hover:text-white' : 'text-slate-600 hover:text-slate-900'
  }`;

function NavItems({ user, onNavigate, onDark = false }) {
  const navClass = navClassFor(onDark);
  return (
    <>
      <NavLink to="/events" className={navClass} onClick={onNavigate}>Explore</NavLink>
      {hasRole(user, Roles.Attendee) && (
        <>
          <NavLink to="/orders" className={navClass} onClick={onNavigate}>My orders</NavLink>
          <NavLink to="/tickets" className={navClass} onClick={onNavigate}>My tickets</NavLink>
        </>
      )}
      {hasRole(user, Roles.Organizer, Roles.Admin) && (
        <NavLink to="/organizer" className={navClass} onClick={onNavigate}>Organizer</NavLink>
      )}
      {hasRole(user, Roles.Admin) && <NavLink to="/admin" className={navClass} onClick={onNavigate}>Admin</NavLink>}
    </>
  );
}

export default function Layout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [menuOpen, setMenuOpen] = useState(false);
  const [scrolled, setScrolled] = useState(false);

  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 8);
    onScroll();
    window.addEventListener('scroll', onScroll, { passive: true });
    return () => window.removeEventListener('scroll', onScroll);
  }, []);

  useEffect(() => {
    setMenuOpen(false);
    window.scrollTo({ top: 0 });
  }, [location.pathname]);

  // On the home page the transparent header floats over the dark hero until the user scrolls.
  const onDark = location.pathname === '/' && !scrolled && !menuOpen;
  const navClass = navClassFor(false);

  const handleLogout = async () => {
    setMenuOpen(false);
    await logout();
    navigate('/');
  };

  return (
    <div className="flex min-h-screen flex-col">
      <header className={`sticky top-0 z-30 transition-all duration-300 ${scrolled ? 'glass shadow-lg shadow-slate-900/5' : 'bg-transparent'}`}>
        <div className="mx-auto flex h-16 max-w-6xl items-center justify-between gap-4 px-4">
          <Link to="/" aria-label="TripTix home" className="transition hover:scale-[1.03]">
            <Logo light={onDark} />
          </Link>

          <nav className="hidden items-center gap-1 md:flex">
            <NavItems user={user} onDark={onDark} />
          </nav>

          <div className="hidden items-center gap-3 md:flex">
            {user ? (
              <>
                <Link to="/profile" className="flex items-center gap-2 rounded-full bg-white py-1 pl-1 pr-3 text-sm shadow-sm ring-1 ring-slate-200 transition hover:ring-fuchsia-300">
                  <span className="grid h-7 w-7 place-items-center rounded-full bg-gradient-to-br from-violet-500 to-orange-400 text-xs font-bold text-white">
                    {user.fullName.charAt(0).toUpperCase()}
                  </span>
                  <span className="font-semibold text-slate-900">{user.fullName.split(' ')[0]}</span>
                  <span className="rounded-full bg-slate-100 px-2 py-0.5 text-[10px] font-semibold uppercase tracking-wide text-slate-500">{user.role}</span>
                </Link>
                <button type="button" onClick={handleLogout} className={`text-sm font-medium hover:text-rose-500 ${onDark ? 'text-slate-300' : 'text-slate-500'}`}>
                  Sign out
                </button>
              </>
            ) : (
              <>
                <Link to="/login" className={`text-sm font-semibold ${onDark ? 'text-slate-200 hover:text-white' : 'text-slate-600 hover:text-slate-900'}`}>Sign in</Link>
                <ButtonLink to="/register">Sign up</ButtonLink>
              </>
            )}
          </div>

          <button
            type="button"
            className={`rounded-md p-2 text-xl md:hidden ${onDark ? 'text-white' : 'text-slate-700'}`}
            aria-label="Toggle menu"
            aria-expanded={menuOpen}
            onClick={() => setMenuOpen((open) => !open)}
          >
            {menuOpen ? '✕' : '☰'}
          </button>
        </div>

        {menuOpen && (
          <div className="glass animate-page-in border-t border-white/60 px-4 py-3 md:hidden">
            <nav className="flex flex-col gap-1">
              <NavItems user={user} onNavigate={() => setMenuOpen(false)} />
              {user ? (
                <>
                  <NavLink to="/profile" className={navClass} onClick={() => setMenuOpen(false)}>Profile</NavLink>
                  <button type="button" onClick={handleLogout} className="rounded-md px-3 py-2 text-left text-sm font-medium text-rose-600">
                    Sign out
                  </button>
                </>
              ) : (
                <>
                  <NavLink to="/login" className={navClass} onClick={() => setMenuOpen(false)}>Sign in</NavLink>
                  <NavLink to="/register" className={navClass} onClick={() => setMenuOpen(false)}>Sign up</NavLink>
                </>
              )}
            </nav>
          </div>
        )}
      </header>

      <main key={location.pathname} className="mx-auto w-full max-w-6xl flex-1 animate-page-in px-4 py-8">
        <Outlet />
      </main>

      <footer className="relative mt-16 overflow-hidden bg-ink-900 text-slate-400">
        <div className="bg-dots absolute inset-0 opacity-30" aria-hidden="true" />
        <div className="relative mx-auto flex max-w-6xl flex-col gap-6 px-4 py-10 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <Logo light />
            <p className="mt-2 text-sm">Tickets to your next adventure. Concerts, conferences and festivals — one boarding pass away.</p>
          </div>
          <div className="flex gap-6 text-sm">
            <Link to="/events" className="hover:text-white">Explore</Link>
            <Link to="/register" className="hover:text-white">Become an organizer</Link>
            <a href="/swagger" className="hover:text-white">API</a>
          </div>
        </div>
        <div className="relative border-t border-white/10 py-4 text-center text-xs">© {new Date().getFullYear()} TripTix · ASP.NET Core + React</div>
      </footer>
    </div>
  );
}
