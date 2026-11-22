import { describe, expect, it } from 'vitest'
import type { BookedPeriod } from '@/shared/api/types'
import { isBlocked, overlapsBlocked, withoutOwnBooking } from './bookedPeriods'

const periods: BookedPeriod[] = [
  { startDate: '2026-12-02', endDate: '2026-12-04', kind: 'booking' },
  { startDate: '2026-12-20', endDate: null, kind: 'maintenance' },
]

describe('booked periods', () => {
  it('blocks the days of a period and every day after a period without end date', () => {
    expect(isBlocked('2026-12-01', periods)).toBe(false)
    expect(isBlocked('2026-12-02', periods)).toBe(true)
    expect(isBlocked('2026-12-04', periods)).toBe(true)
    expect(isBlocked('2026-12-05', periods)).toBe(false)
    expect(isBlocked('2027-05-10', periods)).toBe(true)
  })

  it('detects a range that spans a taken period even when its first and last days are free', () => {
    expect(overlapsBlocked('2026-12-01', '2026-12-05', periods)).toBe(true)
    expect(overlapsBlocked('2026-12-05', '2026-12-19', periods)).toBe(false)
    expect(overlapsBlocked('2026-12-10', '2027-01-10', periods)).toBe(true)
  })

  it('removes only the period of the booking itself', () => {
    const own = { startDate: '2026-12-02', endDate: '2026-12-04' }

    expect(withoutOwnBooking(periods, own)).toEqual([periods[1]])
  })
})
