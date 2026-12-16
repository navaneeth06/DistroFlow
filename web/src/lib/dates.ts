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

// "Just now", "5 min ago", "3 h ago", "2 d ago", then the date after a week.
export function timeAgo(utc: string, now: Date): string {
  const minutes = Math.floor((now.getTime() - new Date(utc).getTime()) / 60_000)
  if (minutes < 1) return 'Just now'
  if (minutes < 60) return `${minutes} min ago`

  const hours = Math.floor(minutes / 60)
  if (hours < 24) return `${hours} h ago`

  const days = Math.floor(hours / 24)
  if (days < 7) return `${days} d ago`

  return formatDate(utc)
}

export function isSameLocalDay(utc: string, now: Date): boolean {
  return new Date(utc).toDateString() === now.toDateString()
}
