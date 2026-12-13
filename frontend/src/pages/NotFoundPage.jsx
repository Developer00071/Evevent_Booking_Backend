import { ButtonLink, EmptyState } from '../components/ui.jsx';

export default function NotFoundPage() {
  return <EmptyState icon="🧭" title="Page not found" text="The page you are looking for does not exist." action={<ButtonLink to="/">Go home</ButtonLink>} />;
}
