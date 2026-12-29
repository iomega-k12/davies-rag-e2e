const time = new Intl.DateTimeFormat('en-US', { hour: 'numeric', minute: '2-digit' });
const day = new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric' });

export const formatTime = (value) => time.format(new Date(value));

/** For the list of chats: "Just now", "2m ago", "10:15 AM", "Yesterday · 4:15 PM" or "Dec 22". */
export function formatAge(value, now = new Date()) {
  const date = new Date(value);
  const minutes = Math.floor((now - date) / 60_000);
  if (minutes < 1) return 'Just now';
  if (minutes < 60) return `${minutes}m ago`;

  const midnight = new Date(now.getFullYear(), now.getMonth(), now.getDate());
  const yesterday = new Date(now.getFullYear(), now.getMonth(), now.getDate() - 1);
  if (date >= midnight) return time.format(date);
  if (date >= yesterday) return `Yesterday · ${time.format(date)}`;
  return day.format(date);
}

/** The time in the city itself, not where the user is. The API sends it with its offset, as in "10:16:00+05:30". */
export function formatCityTime(value) {
  const [, hour, minute] = value.match(/T(\d\d):(\d\d)/);
  return `${hour % 12 || 12}:${minute} ${hour < 12 ? 'AM' : 'PM'} IST`;
}
