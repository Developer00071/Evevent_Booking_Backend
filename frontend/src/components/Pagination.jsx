import { Button } from './ui.jsx';

/** Previous / next pagination for a PagedResponse. */
export default function Pagination({ page, onChange }) {
  if (!page || page.totalPages <= 1) return null;
  return (
    <nav className="mt-6 flex items-center justify-between" aria-label="Pagination">
      <p className="text-sm text-slate-500">
        Page <span className="font-medium text-slate-700">{page.page}</span> of{' '}
        <span className="font-medium text-slate-700">{page.totalPages}</span> · {page.totalCount} total
      </p>
      <div className="flex gap-2">
        <Button variant="secondary" disabled={!page.hasPreviousPage} onClick={() => onChange(page.page - 1)}>
          ← Previous
        </Button>
        <Button variant="secondary" disabled={!page.hasNextPage} onClick={() => onChange(page.page + 1)}>
          Next →
        </Button>
      </div>
    </nav>
  );
}
