import { expect, test } from '@playwright/test'
import { DATE, mockApi } from './support/mockApi.ts'

const PASSWORD = 'E2e-test-password-1'

test('an employee requests an item for free dates and sees the request routed to the manager', async ({
  page,
}) => {
  const api = await mockApi(page, PASSWORD)
  const start = DATE(3)
  const end = DATE(4)

  await page.goto('/sign-in')
  await page.getByRole('textbox', { name: 'E-mail' }).fill('employee@company.example')
  await page.getByRole('textbox', { name: 'Password' }).fill(PASSWORD)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByRole('heading', { name: 'Equipment catalogue' })).toBeVisible()

  // Dates chosen in the catalogue filter are carried to the booking form of the item.
  await page.goto(`/equipment/46?from=${start}&to=${end}`)
  await expect(page.getByRole('heading', { name: 'Canon EOS R50' })).toBeVisible()

  await page.getByRole('button', { name: 'Request this item' }).click()
  await expect(page.getByText('Describe the purpose in at least 3 characters.')).toBeVisible()
  expect(api.createdBookings).toHaveLength(0)

  await page.getByRole('textbox', { name: /purpose/i }).fill('Recording a customer interview')
  await page.getByRole('button', { name: 'Request this item' }).click()

  await expect(page).toHaveURL(/\/bookings\/1245$/)
  await expect(page.getByRole('heading', { name: 'Booking #1245' })).toBeVisible()
  await expect(page.getByText('Requested', { exact: true })).toBeVisible()
  expect(api.createdBookings).toEqual([
    {
      equipmentItemId: 46,
      startDate: start,
      endDate: end,
      purpose: 'Recording a customer interview',
    },
  ])
})
