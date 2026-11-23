import type { Page, Route } from '@playwright/test'

const DATE = (offsetDays: number) => {
  const date = new Date()
  date.setDate(date.getDate() + offsetDays)
  return date.toISOString().slice(0, 10)
}

export const employee = {
  id: 11,
  email: 'employee@company.example',
  fullName: 'Emma Clarke',
  role: 'employee',
  departmentId: 1,
  departmentName: 'Engineering',
  privacyNoticeAcknowledged: true,
}

const camera = {
  id: 46,
  inventoryNumber: 'EQ-CAM-003',
  name: 'Canon EOS R50',
  categoryId: 3,
  categoryName: 'Cameras',
  locationId: 1,
  locationName: 'Main storage room',
  value: 799,
  conditionCode: 'good',
  status: 'available',
  isSpecialised: false,
  features: ['4K', 'Wireless'],
}

const laptop = {
  ...camera,
  id: 4,
  inventoryNumber: 'EQ-LAP-004',
  name: 'Apple MacBook Air 13 M2',
  categoryId: 1,
  categoryName: 'Laptops',
  value: 1199,
  features: ['USB-C'],
}

const problem = (status: number, code: string, detail: string) => ({
  title: status === 401 ? 'Authentication failed' : 'Not found',
  status,
  detail,
  code,
  traceId: '0f8fad5bd9cb469fa165700aba2e1b8c',
})

/** Requests the application sent to the API, for assertions in the tests. */
export interface ApiLog {
  createdBookings: {
    equipmentItemId: number
    startDate: string
    endDate: string
    purpose: string
  }[]
}

/**
 * Answers the REST API of Equipment Booking inside the browser: sign in, catalogue, item card,
 * booked periods and booking requests. Unknown requests get 404 so that a missing handler fails the test.
 */
export async function mockApi(page: Page, password: string): Promise<ApiLog> {
  const log: ApiLog = { createdBookings: [] }
  // Stands for the HttpOnly refresh cookie: after sign in, a reload restores the session.
  let signedIn = false
  const takenFrom = DATE(10)
  const takenTo = DATE(11)

  await page.route('**/api/v1/**', async (route: Route) => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname.replace('/api/v1', '')
    const method = request.method()
    const json = (body: unknown, status = 200) => route.fulfill({ status, json: body })

    if (method === 'POST' && path === '/auth/sessions/refresh') {
      return signedIn
        ? json(session())
        : json(problem(401, 'auth.invalid_refresh_token', 'The session has expired.'), 401)
    }
    if (method === 'POST' && path === '/auth/sessions') {
      const body = request.postDataJSON() as { email: string; password: string }
      if (body.email !== employee.email || body.password !== password) {
        return json(
          problem(401, 'auth.invalid_credentials', 'The e-mail address or password is incorrect.'),
          401,
        )
      }
      signedIn = true
      return json(session())
    }
    if (method === 'GET' && path === '/me/notifications/unread-count') return json({ count: 0 })
    if (method === 'GET' && path === '/categories') {
      return json([
        {
          id: 1,
          name: 'Laptops',
          maxLoanDays: 14,
          usageGuidelines: 'Business trips.',
          isSpecialised: false,
          autoApprovalEnabled: true,
        },
        {
          id: 3,
          name: 'Cameras',
          maxLoanDays: 7,
          usageGuidelines: 'Interviews and events.',
          isSpecialised: false,
          autoApprovalEnabled: true,
        },
      ])
    }
    if (method === 'GET' && (path === '/locations' || path === '/features')) return json([])
    if (method === 'GET' && path === '/equipment') {
      const keyword = (url.searchParams.get('q') ?? '').toLowerCase()
      const items = [laptop, camera].filter((item) => item.name.toLowerCase().includes(keyword))
      return json({ items, page: 1, pageSize: 20, totalCount: items.length, totalPages: 1 })
    }
    if (method === 'GET' && path === '/equipment/46') {
      return json({
        ...camera,
        description: 'Mirrorless camera for interviews and events.',
        category: {
          id: 3,
          name: 'Cameras',
          maxLoanDays: 7,
          usageGuidelines: 'Interviews and events.',
          isSpecialised: false,
        },
        location: { id: 1, name: 'Main storage room' },
        features: [
          { id: 1, name: '4K' },
          { id: 2, name: 'Wireless' },
        ],
        retiredAt: null,
      })
    }
    if (method === 'GET' && path === '/equipment/46/booked-periods') {
      return json([{ startDate: takenFrom, endDate: takenTo, kind: 'booking' }])
    }
    if (method === 'POST' && path === '/bookings') {
      const body = request.postDataJSON() as ApiLog['createdBookings'][number]
      log.createdBookings.push(body)
      return json(bookingDetails(body), 201)
    }
    if (method === 'GET' && path === '/bookings/1245') {
      const last = log.createdBookings.at(-1)
      return last
        ? json(bookingDetails(last))
        : json(problem(404, 'resource.not_found', 'Booking 1245 was not found.'), 404)
    }
    return json(problem(404, 'resource.not_found', `No handler for ${method} ${path}.`), 404)
  })

  return log
}

function session() {
  return {
    accessToken: 'e2e-access-token',
    accessTokenExpiresAt: new Date(Date.now() + 900_000).toISOString(),
    user: employee,
  }
}

function bookingDetails(body: ApiLog['createdBookings'][number]) {
  return {
    id: 1245,
    item: { id: 46, inventoryNumber: 'EQ-CAM-003', name: 'Canon EOS R50', categoryName: 'Cameras' },
    requesterId: employee.id,
    requesterName: employee.fullName,
    startDate: body.startDate,
    endDate: body.endDate,
    purpose: body.purpose,
    status: 'requested',
    cancellation: null,
    decision: null,
    loan: null,
    routing: {
      outcome: 'routed',
      purposeResult: 'not_checked',
      reasons: ['assistant_unavailable'],
      summary: null,
      assessedAt: new Date().toISOString(),
    },
    createdAt: new Date().toISOString(),
    canCancel: true,
    canChangeDates: true,
  }
}

export { DATE }
