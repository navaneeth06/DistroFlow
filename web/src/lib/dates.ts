const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })

// The API sends UTC; the browser shows it in the user's local time.
export function formatDateTime(utc: string): string {
  return dateTime.format(new Date(utc))
}
