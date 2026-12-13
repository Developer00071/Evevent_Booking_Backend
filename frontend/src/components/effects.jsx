import { useEffect, useMemo, useRef, useState } from 'react';

const cx = (...classes) => classes.filter(Boolean).join(' ');
const prefersReducedMotion = () => window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;

/** Brand mark: paper plane in a sunset gradient tile + wordmark. */
export function Logo({ light = false, className }) {
  return (
    <span className={cx('flex items-center gap-2.5', className)}>
      <span className="grid h-9 w-9 place-items-center rounded-xl bg-gradient-to-br from-violet-600 via-fuchsia-600 to-orange-500 shadow-lg shadow-fuchsia-500/30">
        <svg viewBox="0 0 24 24" className="h-5 w-5 -rotate-12 fill-white" aria-hidden="true">
          <path d="M21.7 2.3a1 1 0 0 0-1.05-.23l-18 7a1 1 0 0 0 .05 1.88l7.3 2.33 2.33 7.3a1 1 0 0 0 1.88.05l7-18a1 1 0 0 0-.51-1.33ZM12.9 17.4l-1.5-4.7 5.4-5.4-6.5 4.6-4.7-1.5 13-5.1Z" />
        </svg>
      </span>
      <span className={cx('font-display text-xl font-extrabold tracking-tight', light ? 'text-white' : 'text-slate-900')}>
        Trip<span className="text-gradient">Tix</span>
      </span>
    </span>
  );
}

/** Fades and slides children in when they scroll into view. */
export function Reveal({ as: Tag = 'div', delay = 0, className, children }) {
  const ref = useRef(null);
  const [visible, setVisible] = useState(false);

  useEffect(() => {
    const element = ref.current;
    if (!element || !('IntersectionObserver' in window) || prefersReducedMotion()) {
      setVisible(true);
      return undefined;
    }
    const observer = new IntersectionObserver(
      ([entry]) => {
        if (entry.isIntersecting) {
          setVisible(true);
          observer.disconnect();
        }
      },
      { threshold: 0.12 },
    );
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  return (
    <Tag
      ref={ref}
      style={{ transitionDelay: `${delay}ms` }}
      className={cx('transition-all duration-700 ease-out', visible ? 'translate-y-0 opacity-100' : 'translate-y-8 opacity-0', className)}
    >
      {children}
    </Tag>
  );
}

/** 3D tilt with a glare that follows the cursor (mouse only; touch devices get a plain card). */
export function TiltCard({ className, children, maxTilt = 8 }) {
  const ref = useRef(null);

  const onMove = (event) => {
    const element = ref.current;
    if (!element || event.pointerType !== 'mouse' || prefersReducedMotion()) return;
    const rect = element.getBoundingClientRect();
    const x = (event.clientX - rect.left) / rect.width;
    const y = (event.clientY - rect.top) / rect.height;
    element.style.transform = `perspective(900px) rotateX(${(0.5 - y) * maxTilt}deg) rotateY(${(x - 0.5) * maxTilt}deg) translateY(-4px)`;
    element.style.setProperty('--glare-x', `${x * 100}%`);
    element.style.setProperty('--glare-y', `${y * 100}%`);
  };

  const onLeave = () => {
    if (ref.current) ref.current.style.transform = '';
  };

  return (
    <div ref={ref} onPointerMove={onMove} onPointerLeave={onLeave}
      className={cx('group relative transition-transform duration-300 ease-out will-change-transform', className)}>
      {children}
      <div className="glare pointer-events-none absolute inset-0 rounded-[inherit] opacity-0 transition-opacity duration-300 group-hover:opacity-100" />
    </div>
  );
}

const CONFETTI_COLORS = ['#7c3aed', '#db2777', '#f97316', '#facc15', '#22d3ee', '#34d399'];

/** One-shot confetti burst; render it with a new `key` to fire again. */
export function Confetti({ pieces = 90, duration = 2800 }) {
  const [visible, setVisible] = useState(true);
  const items = useMemo(
    () =>
      Array.from({ length: pieces }, (_, index) => ({
        id: index,
        left: Math.random() * 100,
        delay: Math.random() * 400,
        size: 6 + Math.random() * 8,
        color: CONFETTI_COLORS[index % CONFETTI_COLORS.length],
        drift: `${(Math.random() - 0.5) * 40}vw`,
        spin: `${Math.random() * 900 - 450}deg`,
        round: Math.random() > 0.6,
      })),
    [pieces],
  );

  useEffect(() => {
    const timer = setTimeout(() => setVisible(false), duration + 500);
    return () => clearTimeout(timer);
  }, [duration]);

  if (!visible || prefersReducedMotion()) return null;
  return (
    <div className="pointer-events-none fixed inset-0 z-50 overflow-hidden" aria-hidden="true">
      {items.map((piece) => (
        <span
          key={piece.id}
          className={piece.round ? 'absolute rounded-full' : 'absolute rounded-sm'}
          style={{
            left: `${piece.left}%`,
            top: 0,
            width: piece.size,
            height: piece.round ? piece.size : piece.size * 0.45,
            background: piece.color,
            '--drift': piece.drift,
            '--spin': piece.spin,
            animation: `confetti-fall ${duration}ms cubic-bezier(.2,.6,.4,1) ${piece.delay}ms forwards`,
          }}
        />
      ))}
    </div>
  );
}

/** Infinite horizontal ticker. */
export function Marquee({ items, className }) {
  if (!items?.length) return null;
  const row = [...items, ...items];
  return (
    <div className={cx('relative overflow-hidden [mask-image:linear-gradient(90deg,transparent,black_10%,black_90%,transparent)]', className)}>
      <div className="flex w-max animate-marquee gap-10 whitespace-nowrap py-2 hover:[animation-play-state:paused]">
        {row.map((item, index) => (
          <span key={index} className="flex items-center gap-10 font-display text-lg font-semibold">
            {item}
            <span aria-hidden="true" className="text-fuchsia-400">✈</span>
          </span>
        ))}
      </div>
    </div>
  );
}

/** Counts up to `value` when it becomes visible. */
export function CountUp({ value, duration = 1400, suffix = '' }) {
  const ref = useRef(null);
  const [display, setDisplay] = useState(0);

  useEffect(() => {
    const element = ref.current;
    if (!element || value === null || value === undefined) return undefined;
    if (prefersReducedMotion()) {
      setDisplay(value);
      return undefined;
    }
    let frame;
    const observer = new IntersectionObserver(([entry]) => {
      if (!entry.isIntersecting) return;
      observer.disconnect();
      const start = performance.now();
      const tick = (now) => {
        const progress = Math.min(1, (now - start) / duration);
        setDisplay(Math.round(value * (1 - (1 - progress) ** 3)));
        if (progress < 1) frame = requestAnimationFrame(tick);
      };
      frame = requestAnimationFrame(tick);
    });
    observer.observe(element);
    return () => {
      observer.disconnect();
      cancelAnimationFrame(frame);
    };
  }, [value, duration]);

  return <span ref={ref}>{display.toLocaleString('en-US')}{suffix}</span>;
}

/** Soft animated colour blobs for dark hero sections. */
export function Aurora({ className }) {
  return (
    <div className={cx('pointer-events-none absolute inset-0 overflow-hidden', className)} aria-hidden="true">
      <div className="absolute -left-24 -top-24 h-96 w-96 animate-float rounded-full bg-violet-600/50 blur-3xl" />
      <div className="absolute -right-20 top-10 h-[28rem] w-[28rem] animate-float-slow rounded-full bg-fuchsia-600/40 blur-3xl" />
      <div className="absolute -bottom-32 left-1/3 h-96 w-96 animate-float rounded-full bg-orange-500/35 blur-3xl [animation-delay:-6s]" />
      <div className="bg-dots absolute inset-0 opacity-40" />
      {[...Array(18)].map((_, index) => (
        <span
          key={index}
          className="absolute h-0.5 w-0.5 animate-twinkle rounded-full bg-white"
          style={{ left: `${(index * 53) % 100}%`, top: `${(index * 37) % 100}%`, animationDelay: `${(index % 6) * 0.7}s` }}
        />
      ))}
    </div>
  );
}

/** Paper plane flying along a dashed route (CSS motion path). */
export function FlightPath({ className }) {
  const route = 'M 20 150 C 160 20, 360 20, 520 120 S 760 210, 880 60';
  return (
    // Fixed 900×220 box so the SVG route and the CSS motion path share the same coordinates.
    <div className={cx('pointer-events-none absolute left-1/2 h-[220px] w-[900px] -translate-x-1/2', className)} aria-hidden="true">
      <svg viewBox="0 0 900 220" className="h-full w-full">
        <path d={route} fill="none" stroke="rgb(255 255 255 / 0.35)" strokeWidth="2" strokeDasharray="6 10" />
      </svg>
      <span className="flying-plane absolute left-0 top-0 text-2xl" style={{ offsetPath: `path('${route}')` }}>✈️</span>
    </div>
  );
}
