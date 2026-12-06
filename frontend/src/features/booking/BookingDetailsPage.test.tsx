import { focusManager } from '@tanstack/react-query'
import { act, screen } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest'
import type { BookingDetails, BookingStatus } from '@/shared/api/types'
import { renderWithProviders } from '@/test/render'
import BookingDetailsPage from './BookingDetailsPage'
import { BOOKING_REFRESH_MS, bookingRefreshInterval } from './liveStatus'

const booking = (status: BookingStatus): BookingDetails => ({
  id: 7,
  item: { id: 46, inventoryNumber: 'EQ-CAM-005', name: 'Canon EOS R50', categoryName: 'Cameras' },
  requesterId: null,
  requesterName: null,
  startDate: '2026-12-21',
  endDate: '2026-12-22',
  purpose: 'Customer interview',
  status,
  cancellation: null,
  decision: null,
  loan: null,
  routing: null,
  createdAt: '2026-12-06T10:00:00Z',
  canCancel: status === 'requested',
  canChangeDates: false,
})

let current: BookingStatus = 'requested'
let reads = 0

const server = setupServer(
  http.get('http://localhost/api/v1/bookings/7', () => {
    reads += 1
    return HttpResponse.json(booking(current))
  }),
)

beforeAll(() => server.listen())
afterEach(() => {
  server.resetHandlers()
  current = 'requested'
  reads = 0
})
afterAll(() => server.close())

describe('BookingDetailsPage', () => {
  it('shows a status changed by the manager without a reload when the tab is focused again', async () => {
    renderWithProviders(<BookingDetailsPage />, '/bookings/:id', '/bookings/7')
    expect(await screen.findByText('Requested')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Cancel booking' })).toBeInTheDocument()

    current = 'approved'
    act(() => {
      focusManager.setFocused(false)
      focusManager.setFocused(true)
    })

    expect(await screen.findByText('Approved')).toBeInTheDocument()
    expect(screen.queryByText('Requested')).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Cancel booking' })).not.toBeInTheDocument()
    expect(reads).toBe(2)
    focusManager.setFocused(undefined)
  })
})

describe('bookingRefreshInterval', () => {
  it.each<BookingStatus>(['requested', 'approved', 'issued', 'overdue'])(
    'keeps refreshing a booking that is %s',
    (status) => {
      expect(bookingRefreshInterval(status)).toBe(BOOKING_REFRESH_MS)
    },
  )

  it.each<BookingStatus>(['declined', 'cancelled', 'returned'])(
    'stops refreshing a booking that is %s',
    (status) => {
      expect(bookingRefreshInterval(status)).toBe(false)
    },
  )

  it('refreshes while the booking is still loading', () => {
    expect(bookingRefreshInterval(undefined)).toBe(BOOKING_REFRESH_MS)
  })
})
