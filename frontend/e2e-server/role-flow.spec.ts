import { expect, test, type APIRequestContext, type Page } from '@playwright/test'

const EMPLOYEE = 'employee@company.example'
const MANAGER = 'manager@company.example'
const PASSWORD = process.env.EB_E2E_PASSWORD ?? ''
const TIME_ZONE = 'Europe/Vilnius'
const DAYS_AHEAD = 21

/** A day relative to today in the time zone of the organisation, as YYYY-MM-DD. */
function day(offset: number): string {
  const today = new Intl.DateTimeFormat('en-CA', { timeZone: TIME_ZONE }).format(new Date())
  const date = new Date(`${today}T00:00:00Z`)
  date.setUTCDate(date.getUTCDate() + offset)
  return date.toISOString().slice(0, 10)
}

interface CatalogueItem {
  id: number
  name: string
  inventoryNumber: string
  value: number
}

/** The most valuable item that is free on both days; its value is above the automatic approval limit. */
async function findExpensiveFreeItem(request: APIRequestContext, from: string, to: string) {
  const session = await request.post('/api/v1/auth/sessions', {
    data: { email: EMPLOYEE, password: PASSWORD },
  })
  expect(session.ok()).toBeTruthy()
  const { accessToken } = (await session.json()) as { accessToken: string }
  const search = await request.get(
    `/api/v1/equipment?availableFrom=${from}&availableTo=${to}&sort=-value&pageSize=1`,
    { headers: { Authorization: `Bearer ${accessToken}` } },
  )
  expect(search.ok()).toBeTruthy()
  const { items } = (await search.json()) as { items: CatalogueItem[] }
  expect(items.length).toBeGreaterThan(0)
  return items[0]
}

async function signIn(page: Page, email: string) {
  await page.goto('/sign-in')
  await page.getByRole('textbox', { name: 'E-mail' }).fill(email)
  await page.getByRole('textbox', { name: 'Password' }).fill(PASSWORD)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page).not.toHaveURL(/\/sign-in$/)
  // The notice opens once the profile has loaded; isVisible would not wait for it. Accounts that have already
  // acknowledged it, for example on a second run against the same database, never see it.
  const notice = page.getByRole('button', { name: 'I have read the privacy notice' })
  const shown = await notice.waitFor({ state: 'visible', timeout: 15_000 }).then(
    () => true,
    () => false,
  )
  if (shown) {
    await notice.click()
    await expect(notice).toBeHidden()
  }
}

test.beforeAll(() => {
  expect(PASSWORD, 'Set EB_E2E_PASSWORD to the password of the demo accounts.').not.toBe('')
})

test('an employee requests an expensive item, the manager approves it and the employee sees the new status without a reload', async ({
  browser,
  request,
}) => {
  const start = day(DAYS_AHEAD)
  const end = day(DAYS_AHEAD + 1)
  const item = await findExpensiveFreeItem(request, start, end)

  const employeeContext = await browser.newContext()
  const employee = await employeeContext.newPage()
  await signIn(employee, EMPLOYEE)
  await employee.goto(`/equipment/${item.id}?from=${start}&to=${end}`)
  await expect(employee.getByRole('heading', { name: item.name })).toBeVisible()
  await employee.getByRole('textbox', { name: /purpose/i }).fill('Customer workshop on site')
  await employee.getByRole('button', { name: 'Request this item' }).click()

  await expect(employee).toHaveURL(/\/bookings\/\d+$/)
  const bookingId = Number(new URL(employee.url()).pathname.split('/').at(-1))
  await expect(employee.getByText('Requested', { exact: true })).toBeVisible()
  await expect(employee.getByText('Sent to the department manager because:')).toBeVisible()

  const managerContext = await browser.newContext()
  const manager = await managerContext.newPage()
  await signIn(manager, MANAGER)
  await manager.goto('/approval-queue')
  const queued = manager.getByRole('link', { name: item.name })
  await expect(queued.first()).toBeVisible()
  await manager.goto(`/approval-queue/${bookingId}`)
  await expect(manager.getByRole('heading', { name: item.name })).toBeVisible()
  await manager.getByRole('textbox', { name: 'Comment' }).fill('Approved for the workshop')
  await manager.getByRole('button', { name: 'Approve' }).click()
  await expect(manager.getByRole('button', { name: 'Approve' })).toBeHidden()

  // The page of the employee was opened before the decision and refreshes the status by itself.
  await expect(employee.getByText('Approved', { exact: true })).toBeVisible({ timeout: 30_000 })
  await expect(employee.getByText('Comment: Approved for the workshop')).toBeVisible()
  await expect(employee.getByText('Requested', { exact: true })).toBeHidden()

  await employee.goto('/bookings')
  await expect(employee.getByRole('link', { name: item.name }).first()).toBeVisible()

  await employeeContext.close()
  await managerContext.close()
})
