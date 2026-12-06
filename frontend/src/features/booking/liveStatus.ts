import type { BookingStatus } from '@/shared/api/types'

/** Refresh interval of an open booking page; the status changes when a manager decides or a loan is issued or returned. */
export const BOOKING_REFRESH_MS = 15_000

/** Refresh interval of booking lists such as my bookings and the approval queue. */
export const BOOKING_LIST_REFRESH_MS = 30_000

const FINAL_STATUSES = new Set<BookingStatus>(['declined', 'cancelled', 'returned'])

/** A booking in a final status cannot change any more, so its page stops refreshing. */
export function bookingRefreshInterval(status: BookingStatus | undefined): number | false {
  return status !== undefined && FINAL_STATUSES.has(status) ? false : BOOKING_REFRESH_MS
}
