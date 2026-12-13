import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from './AuthContext.jsx';
import { hasRole } from './roles.js';
import { EmptyState, PageSpinner } from '../components/ui.jsx';

/** Route guard: redirects anonymous users to /login and shows "no access" for the wrong role. */
export default function RequireAuth({ roles, children }) {
  const { user, isLoading } = useAuth();
  const location = useLocation();

  if (isLoading) return <PageSpinner />;
  if (!user) return <Navigate to="/login" replace state={{ from: location }} />;
  if (roles && !hasRole(user, ...roles)) {
    return <EmptyState icon="🔒" title="No access" text="This page is not available for your account type." />;
  }
  return children;
}
