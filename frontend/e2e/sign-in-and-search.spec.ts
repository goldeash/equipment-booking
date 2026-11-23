import { expect, test } from '@playwright/test'
import { mockApi } from './support/mockApi.ts'

const PASSWORD = 'E2e-test-password-1'

test('an employee signs in, searches the catalogue and opens an item', async ({ page }) => {
  await mockApi(page, PASSWORD)

  await page.goto('/')
  await expect(page).toHaveURL(/\/sign-in$/)

  await page.getByRole('textbox', { name: 'E-mail' }).fill('employee@company.example')
  await page.getByRole('textbox', { name: 'Password' }).fill('wrong-password-1')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByText('The e-mail address or password is incorrect.')).toBeVisible()

  await page.getByRole('textbox', { name: 'Password' }).fill(PASSWORD)
  await page.getByRole('button', { name: 'Sign in' }).click()

  await expect(page.getByRole('heading', { name: 'Equipment catalogue' })).toBeVisible()
  await expect(page.getByText('2 items')).toBeVisible()

  await page.getByRole('textbox', { name: 'Search' }).fill('canon')
  await expect(page.getByText(/^1 item$/)).toBeVisible()
  await expect(page.getByRole('link', { name: 'Apple MacBook Air 13 M2' })).toHaveCount(0)

  await page.getByRole('link', { name: 'Canon EOS R50' }).click()
  await expect(page.getByRole('heading', { name: 'Canon EOS R50' })).toBeVisible()
  await expect(page.getByText('Book this item')).toBeVisible()
})
