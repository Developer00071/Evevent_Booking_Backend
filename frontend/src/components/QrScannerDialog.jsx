import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import QrScanner from 'qr-scanner';

const GUID = /[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/i;

/**
 * Camera scanner for ticket QR codes (uses the native BarcodeDetector when available, a WebWorker otherwise).
 * Calls onDetected with the ticket code once and closes.
 */
export default function QrScannerDialog({ onDetected, onClose }) {
  const videoRef = useRef(null);
  const [error, setError] = useState(null);

  useEffect(() => {
    let done = false;
    const scanner = new QrScanner(
      videoRef.current,
      (result) => {
        const code = result.data.match(GUID)?.[0];
        if (!code || done) return;
        done = true;
        navigator.vibrate?.(80);
        onDetected(code);
      },
      { preferredCamera: 'environment', highlightScanRegion: true, highlightCodeOutline: true, returnDetailedScanResult: true },
    );

    QrScanner.hasCamera()
      .then((hasCamera) => {
        if (!hasCamera) throw new Error('No camera found on this device.');
        return scanner.start();
      })
      .catch((exception) =>
        setError(
          exception?.name === 'NotAllowedError' || /permission/i.test(String(exception))
            ? 'Camera access was denied. Allow the camera in the browser settings and try again.'
            : exception?.message || 'The camera could not be started.',
        ),
      );

    return () => {
      scanner.stop();
      scanner.destroy();
    };
  }, [onDetected]);

  return createPortal(
    <div role="dialog" aria-modal="true" aria-label="Scan ticket QR code"
      className="fixed inset-0 z-50 grid animate-page-in place-items-center bg-ink-950/85 p-4 backdrop-blur-md">
      <div className="w-full max-w-md animate-pop overflow-hidden rounded-3xl bg-ink-900 text-white shadow-2xl">
        <div className="flex items-center justify-between px-5 py-4">
          <div>
            <p className="text-xs font-bold uppercase tracking-[0.2em] text-fuchsia-300">Gate scanner</p>
            <p className="text-sm text-slate-300">Point the camera at the ticket QR code</p>
          </div>
          <button type="button" onClick={onClose} aria-label="Close scanner" className="rounded-lg px-2 py-1 text-xl text-slate-300 hover:bg-white/10">✕</button>
        </div>
        <div className="relative aspect-square bg-black">
          <video ref={videoRef} className="h-full w-full object-cover" muted playsInline />
          {error && <div className="absolute inset-0 grid place-items-center p-6 text-center text-sm text-rose-200">{error}</div>}
        </div>
        <p className="px-5 py-3 text-center text-xs text-slate-400">The camera works on https:// sites and on localhost.</p>
      </div>
    </div>,
    document.body,
  );
}
