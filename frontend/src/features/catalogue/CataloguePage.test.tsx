import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest'
import type { EquipmentListItem } from '@/shared/api/types'
import { renderWithProviders } from '@/test/render'
import CataloguePage from './CataloguePage'

const item = (
  id: number,
  name: string,
  status: EquipmentListItem['status'],
): EquipmentListItem => ({
  id,
  inventoryNumber: `EQ-CAM-${id}`,
  name,
  categoryId: 3,
  categoryName: 'Cameras',
  locationId: 1,
  locationName: 'Main storage room',
  value: 799,
  conditionCode: 'good',
  status,
  isSpecialised: false,
  features: ['4K'],
})

const searches: URLSearchParams[] = []

const server = setupServer(
  http.get('http://localhost/api/v1/categories', () => HttpResponse.json([])),
  http.get('http://localhost/api/v1/locations', () => HttpResponse.json([])),
  http.get('http://localhost/api/v1/features', () => HttpResponse.json([])),
  http.get('http://localhost/api/v1/equipment', ({ request }) => {
    const query = new URL(request.url).searchParams
    searches.push(query)
    const items = query.get('q')
      ? [item(46, 'Canon EOS R50', 'available')]
      : [item(46, 'Canon EOS R50', 'available'), item(47, 'Sony ZV-E10', 'no_free_dates')]
    return HttpResponse.json({
      items,
      page: 1,
      pageSize: 20,
      totalCount: items.length,
      totalPages: 1,
    })
  }),
)

beforeAll(() => server.listen())
afterEach(() => {
  server.resetHandlers()
  searches.length = 0
})
afterAll(() => server.close())

describe('CataloguePage', () => {
  it('lists the items with their status, including items without free dates', async () => {
    renderWithProviders(<CataloguePage />)

    expect(await screen.findAllByText('Canon EOS R50')).not.toHaveLength(0)
    expect(screen.getAllByText('Sony ZV-E10')).not.toHaveLength(0)
    expect(screen.getAllByText('No free dates')).not.toHaveLength(0)
    expect(screen.getByText(/^2 items/)).toBeInTheDocument()
  })

  it('sends the keyword to the API and shows the filtered result', async () => {
    renderWithProviders(<CataloguePage />)
    await screen.findByText(/^2 items/)
    const user = userEvent.setup()

    await user.type(screen.getByRole('textbox', { name: /search/i }), 'canon')

    expect(await screen.findByText(/^1 item/)).toBeInTheDocument()
    expect(searches.at(-1)?.get('q')).toBe('canon')
  })
})
