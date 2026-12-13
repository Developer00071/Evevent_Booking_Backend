import { Route, Routes } from 'react-router-dom';
import RequireAuth from './auth/RequireAuth.jsx';
import { Roles } from './auth/roles.js';
import Layout from './components/Layout.jsx';
import AdminPage from './pages/admin/AdminPage.jsx';
import ConfirmEmailPage from './pages/auth/ConfirmEmailPage.jsx';
import ForgotPasswordPage from './pages/auth/ForgotPasswordPage.jsx';
import LoginPage from './pages/auth/LoginPage.jsx';
import RegisterPage from './pages/auth/RegisterPage.jsx';
import ResetPasswordPage from './pages/auth/ResetPasswordPage.jsx';
import EventDetailsPage from './pages/events/EventDetailsPage.jsx';
import EventFormPage from './pages/events/EventFormPage.jsx';
import EventSalesPage from './pages/events/EventSalesPage.jsx';
import EventsPage from './pages/events/EventsPage.jsx';
import HomePage from './pages/HomePage.jsx';
import NotFoundPage from './pages/NotFoundPage.jsx';
import MyOrdersPage from './pages/orders/MyOrdersPage.jsx';
import MyTicketsPage from './pages/orders/MyTicketsPage.jsx';
import OrganizerDashboardPage from './pages/organizer/OrganizerDashboardPage.jsx';
import ProfilePage from './pages/ProfilePage.jsx';

const manage = [Roles.Organizer, Roles.Admin];

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<HomePage />} />
        <Route path="events" element={<EventsPage />} />
        <Route path="events/:id" element={<EventDetailsPage />} />
        <Route path="events/new" element={<RequireAuth roles={manage}><EventFormPage /></RequireAuth>} />
        <Route path="events/:id/edit" element={<RequireAuth roles={manage}><EventFormPage /></RequireAuth>} />
        <Route path="events/:id/sales" element={<RequireAuth roles={manage}><EventSalesPage /></RequireAuth>} />

        <Route path="login" element={<LoginPage />} />
        <Route path="register" element={<RegisterPage />} />
        <Route path="confirm-email" element={<ConfirmEmailPage />} />
        <Route path="forgot-password" element={<ForgotPasswordPage />} />
        <Route path="reset-password" element={<ResetPasswordPage />} />

        <Route path="orders" element={<RequireAuth roles={[Roles.Attendee]}><MyOrdersPage /></RequireAuth>} />
        <Route path="tickets" element={<RequireAuth roles={[Roles.Attendee]}><MyTicketsPage /></RequireAuth>} />
        <Route path="organizer" element={<RequireAuth roles={manage}><OrganizerDashboardPage /></RequireAuth>} />
        <Route path="admin" element={<RequireAuth roles={[Roles.Admin]}><AdminPage /></RequireAuth>} />
        <Route path="profile" element={<RequireAuth><ProfilePage /></RequireAuth>} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
