import { MantineProvider } from '@mantine/core'
import { DatesProvider } from '@mantine/dates'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, type RenderResult } from '@testing-library/react'
import type { ReactElement } from 'react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { theme } from '../app/theme'

/** Renders a component with the providers of the application and a memory router at the given entry. */
export function renderWithProviders(ui: ReactElement, path = '/', entry = path): RenderResult {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  })
  const router = createMemoryRouter(
    [
      { path, element: ui },
      { path: '*', element: <div>Navigated away</div> },
    ],
    { initialEntries: [entry] },
  )
  return render(
    <MantineProvider theme={theme}>
      <DatesProvider settings={{}}>
        <QueryClientProvider client={queryClient}>
          <RouterProvider router={router} />
        </QueryClientProvider>
      </DatesProvider>
    </MantineProvider>,
  )
}
