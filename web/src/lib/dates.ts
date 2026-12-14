const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })

// The API sends UTC; the browser shows it in the user's local time.
export function formatDateTime(utc: string): string {
  return dateTime.format(new Date(utc))
}

const date = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium' })
const day = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeZone: 'UTC' })

export function formatDate(utc: string): string {
  return date.format(new Date(utc))
}

// A calendar day such as "2026-12-05" with no time: shown as is, never shifted by time zone.
export function formatDay(isoDate: string): string {
  return day.format(new Date(isoDate))
}

// yyyy-mm-dd in the user's own time zone, as a date input and the API expect.
export function toDateInput(date: Date): string {
  return date.toLocaleDateString('en-CA')
}

export function firstOfMonth(): string {
  const now = new Date()
  return toDateInput(new Date(now.getFullYear(), now.getMonth(), 1))
}
