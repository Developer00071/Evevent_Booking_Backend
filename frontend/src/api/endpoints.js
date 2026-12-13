import { api, unwrap } from './client.js';

const get = (url, params) => api.get(url, { params }).then(unwrap);
const post = (url, body) => api.post(url, body).then((response) => response.data);
const put = (url, body) => api.put(url, body).then((response) => response.data);
const del = (url) => api.delete(url).then((response) => response.data);

export const authApi = {
  login: (body) => post('/auth/login', body),
  register: (body) => post('/auth/register', body),
  registerOrganizer: (body) => post('/auth/register-organizer', body),
  logout: () => post('/auth/logout'),
  me: () => get('/auth/me'),
  confirmEmail: (body) => post('/auth/confirm-email', body),
  resendConfirmation: (email) => post('/auth/resend-confirmation', { email }),
  forgotPassword: (email) => post('/auth/forgot-password', { email }),
  resetPassword: (body) => post('/auth/reset-password', body),
  changePassword: (body) => post('/auth/change-password', body),
};

export const eventsApi = {
  list: (params) => get('/events', params),
  get: (id) => get(`/events/${id}`),
  create: (body) => post('/events', body),
  update: (id, body) => put(`/events/${id}`, body),
  publish: (id) => post(`/events/${id}/publish`),
  cancel: (id) => post(`/events/${id}/cancel`),
  remove: (id) => del(`/events/${id}`),
  addTicketType: (id, body) => post(`/events/${id}/ticket-types`, body),
  reviews: (id, params) => get(`/events/${id}/reviews`, params),
  addReview: (id, body) => post(`/events/${id}/reviews`, body),
};

export const ordersApi = {
  create: (items) => post('/orders', { items }),
  get: (id) => get(`/orders/${id}`),
  pay: (id) => post(`/orders/${id}/pay`),
  cancel: (id) => post(`/orders/${id}/cancel`),
};

export const attendeesApi = {
  list: (params) => get('/attendees', params),
  orders: (id, params) => get(`/attendees/${id}/orders`, params),
  tickets: (id, params) => get(`/attendees/${id}/tickets`, params),
  profile: (id) => get(`/attendees/${id}/profile`),
  updateProfile: (id, body) => put(`/attendees/${id}/profile`, body),
};

export const ticketsApi = {
  get: (code) => get(`/tickets/${code}`),
  /** PNG of the ticket's QR code (needs the access token, so it is fetched as a blob, not used as <img src>). */
  qr: (code) => api.get(`/tickets/${code}/qr`, { responseType: 'blob' }).then((response) => response.data),
  checkIn: (code) => post(`/tickets/${code}/check-in`),
};

export const catalogApi = {
  categories: () => get('/categories', { pageSize: 100 }),
  venues: (params) => get('/venues', { pageSize: 100, ...params }),
  createVenue: (body) => post('/venues', body),
  deleteVenue: (id) => del(`/venues/${id}`),
  organizers: (params) => get('/organizers', { pageSize: 100, ...params }),
  organizerEvents: (id, params) => get(`/organizers/${id}/events`, params),
};

export const reportsApi = {
  eventSales: (id) => get(`/reports/events/${id}/sales`),
  topEvents: (count = 10) => get('/reports/top-events', { count }),
};
