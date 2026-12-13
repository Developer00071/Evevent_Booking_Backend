import { useEffect, useState } from 'react';
import { createPortal } from 'react-dom';
import { ticketsApi } from '../api/endpoints.js';
import { Skeleton } from './ui.jsx';

/** Loads the ticket's QR image once and returns an object URL (revoked on unmount). */
function useQrImage(code) {
  const [url, setUrl] = useState(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let objectUrl = null;
    let active = true;
    ticketsApi
      .qr(code)
      .then((blob) => {
        if (!active) return;
        objectUrl = URL.createObjectURL(blob);
        setUrl(objectUrl);
      })
      .catch(() => active && setFailed(true));
    return () => {
      active = false;
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [code]);

  return { url, failed };
}

/** QR code of a ticket; click opens it full screen for scanning at the gate. */
export default function TicketQr({ code, title, subtitle, size = 'h-20 w-20' }) {
  const { url, failed } = useQrImage(code);
  const [open, setOpen] = useState(false);

  useEffect(() => {
    if (!open) return undefined;
    const onKey = (event) => event.key === 'Escape' && setOpen(false);
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open]);

  if (failed) return <div className={`${size} grid place-items-center rounded-lg bg-slate-100 text-xs text-slate-400`}>QR n/a</div>;
  if (!url) return <Skeleton className={size} />;

  return (
    <>
      <button type="button" onClick={() => setOpen(true)} title="Show QR code full screen"
        className={`${size} overflow-hidden rounded-lg bg-white p-1 ring-1 ring-slate-200 transition hover:scale-105 hover:ring-fuchsia-400`}>
        <img src={url} alt={`QR code of ticket ${code}`} className="h-full w-full [image-rendering:pixelated]" />
      </button>
      {open &&
        createPortal(
          <div role="dialog" aria-modal="true" aria-label="Ticket QR code"
            className="fixed inset-0 z-50 grid animate-page-in place-items-center bg-ink-950/80 p-4 backdrop-blur-md"
            onClick={() => setOpen(false)}>
            <div className="w-full max-w-sm animate-pop rounded-3xl bg-white p-6 text-center shadow-2xl" onClick={(event) => event.stopPropagation()}>
              <p className="text-xs font-bold uppercase tracking-[0.2em] text-fuchsia-600">Show at the gate</p>
              <h2 className="mt-1 text-xl font-extrabold text-slate-900">{title}</h2>
              {subtitle && <p className="text-sm text-slate-500">{subtitle}</p>}
              <img src={url} alt={`QR code of ticket ${code}`} className="mx-auto mt-5 w-full max-w-[18rem] [image-rendering:pixelated]" />
              <p className="mt-3 break-all font-mono text-xs text-slate-500">{code}</p>
              <button type="button" onClick={() => setOpen(false)}
                className="mt-5 w-full rounded-xl bg-slate-900 py-2.5 text-sm font-semibold text-white hover:bg-slate-800">
                Close
              </button>
            </div>
          </div>,
          document.body,
        )}
    </>
  );
}
