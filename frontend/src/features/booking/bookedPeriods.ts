import { useQuery } from '@tanstack/react-query'
import dayjs from 'dayjs'
import { catalogueApi } from '@/shared/api/endpoints'
import type { BookedPeriod } from '@/shared/api/types'
import { DATE_FORMAT } from '@/shared/lib/format'

/** Number of days ahead for which the booked periods of an item are loaded and shown. */
export const CALENDAR_DAYS = 120

/** Loads the booked periods of an item from today for the next CALENDAR_DAYS days. */
export function useBookedPeriods(itemId: number) {
  const from = dayjs().format(DATE_FORMAT)
  const to = dayjs().add(CALENDAR_DAYS, 'day').format(DATE_FORMAT)
  return useQuery({
    queryKey: ['equipment', itemId, 'booked-periods', from],
    queryFn: () => catalogueApi.bookedPeriods(itemId, from, to),
  })
}

/** True when the day lies in one of the periods; a period without end date blocks every later day. */
export const isBlocked = (date: string, periods: BookedPeriod[]) =>
  periods.some(
    (period) =>
      !dayjs(date).isBefore(period.startDate, 'day') &&
      (period.endDate === null || !dayjs(date).isAfter(period.endDate, 'day')),
  )

/** True when the inclusive range from start to end overlaps one of the periods. */
export const overlapsBlocked = (start: string, end: string, periods: BookedPeriod[]) =>
  periods.some(
    (period) =>
      !dayjs(period.startDate).isAfter(end, 'day') &&
      (period.endDate === null || !dayjs(period.endDate).isBefore(start, 'day')),
  )

/** The periods without the booking itself, so that its current dates can be chosen again. */
export const withoutOwnBooking = (
  periods: BookedPeriod[],
  booking: { startDate: string; endDate: string },
) =>
  periods.filter(
    (period) =>
      !(
        period.kind === 'booking' &&
        period.startDate === booking.startDate &&
        period.endDate === booking.endDate
      ),
  )

export const TAKEN_DAYS_MESSAGE = 'The chosen dates include days when the item is not available.'
