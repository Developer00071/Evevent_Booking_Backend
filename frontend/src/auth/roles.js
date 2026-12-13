export const Roles = Object.freeze({ Admin: 'Admin', Organizer: 'Organizer', Attendee: 'Attendee' });

export const hasRole = (user, ...roles) => Boolean(user && roles.includes(user.role));

/** Admins manage every event; organizers only events of their own company. */
export const canManageEvent = (user, organizerId) =>
  hasRole(user, Roles.Admin) || (hasRole(user, Roles.Organizer) && user.organizerId === organizerId);
