import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import dayjs from 'dayjs'
import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest'
import { renderWithProviders } from '@/test/render'
import { BookingForm } from './BookingForm'

const server = setupServer()

beforeAll(() => server.listen())
afterEach(() => server.resetHandlers())
afterAll(() => server.close())

const tomorrow = dayjs().add(1, 'day')

const range: [string, string] = [tomorrow.format('YYYY-MM-DD'), tomorrow.format('YYYY-MM-DD')]

async function submitWithPurpose(purpose: string) {
  const user = userEvent.setup()
  await user.type(screen.getByRole('textbox', { name: /purpose/i }), purpose)
  await user.click(screen.getByRole('button', { name: 'Request this item' }))
}

describe('BookingForm', () => {
  it('allows a one day booking chosen in the calendar', async () => {
    let body: unknown
    server.use(
      http.post('http://localhost/api/v1/bookings', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json({ id: 42 }, { status: 201 })
      }),
    )
    renderWithProviders(<BookingForm equipmentItemId={7} bookedPeriods={[]} />)
    const user = userEvent.setup()
    const day = dayjs().add(2, 'day')

    await user.click(screen.getByRole('button', { name: /dates/i }))
    if (day.month() !== dayjs().month()) {
      await user.click(await screen.findByRole('button', { name: /next month/i, hidden: true }))
    }
    const dayCell = () =>
      screen.findByRole('button', { name: day.format('D MMMM YYYY'), hidden: true })
    await user.click(await dayCell())
    await user.click(await dayCell())
    await submitWithPurpose('Client presentation')

    await waitFor(() =>
      expect(body).toEqual({
        equipmentItemId: 7,
        startDate: day.format('YYYY-MM-DD'),
        endDate: day.format('YYYY-MM-DD'),
        purpose: 'Client presentation',
      }),
    )
  }, 20_000)

  it('shows the validation message next to the purpose field', async () => {
    renderWithProviders(<BookingForm equipmentItemId={7} bookedPeriods={[]} initialRange={range} />)
    const user = userEvent.setup()

    await user.click(screen.getByRole('button', { name: 'Request this item' }))

    expect(
      await screen.findByText('Describe the purpose in at least 3 characters.'),
    ).toBeInTheDocument()
  })

  it('shows the conflicting dates when the API reports an overlap', async () => {
    server.use(
      http.post('http://localhost/api/v1/bookings', () =>
        HttpResponse.json(
          {
            title: 'Conflict',
            status: 409,
            detail: 'The item is already booked for some of the selected dates.',
            code: 'booking.overlap',
            conflictingPeriods: [
              { startDate: tomorrow.format('YYYY-MM-DD'), endDate: tomorrow.format('YYYY-MM-DD') },
            ],
          },
          { status: 409 },
        ),
      ),
    )
    renderWithProviders(<BookingForm equipmentItemId={7} bookedPeriods={[]} initialRange={range} />)

    await submitWithPurpose('Client presentation')

    expect(
      await screen.findByText('The item is already booked for some of the selected dates.'),
    ).toBeInTheDocument()
    expect(screen.getByText(/Already booked:/)).toBeInTheDocument()
  })

  it('does not send a range that spans taken days', async () => {
    let requests = 0
    server.use(
      http.post('http://localhost/api/v1/bookings', () => {
        requests += 1
        return HttpResponse.json({ id: 42 }, { status: 201 })
      }),
    )
    const start = tomorrow.format('YYYY-MM-DD')
    const end = tomorrow.add(4, 'day').format('YYYY-MM-DD')
    const taken = tomorrow.add(2, 'day').format('YYYY-MM-DD')
    renderWithProviders(
      <BookingForm
        equipmentItemId={7}
        bookedPeriods={[{ startDate: taken, endDate: taken, kind: 'booking' }]}
        initialRange={[start, end]}
      />,
    )

    expect(
      screen.getByText('The chosen dates include days when the item is not available.'),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Request this item' })).toBeDisabled()
    expect(requests).toBe(0)
  })

  it('opens the booking after a successful request', async () => {
    server.use(
      http.post('http://localhost/api/v1/bookings', () =>
        HttpResponse.json({ id: 42 }, { status: 201 }),
      ),
    )
    renderWithProviders(<BookingForm equipmentItemId={7} bookedPeriods={[]} initialRange={range} />)

    await submitWithPurpose('Client presentation')

    await waitFor(() => expect(screen.getByText('Navigated away')).toBeInTheDocument())
  })
})
