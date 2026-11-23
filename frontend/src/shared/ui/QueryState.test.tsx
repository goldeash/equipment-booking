import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { ApiError } from '@/shared/api/apiError'
import { renderWithProviders } from '@/test/render'
import { QueryState } from './QueryState'

const renderState = (error: unknown) =>
  renderWithProviders(
    <QueryState data={undefined} isPending={false} error={error} onRetry={() => undefined}>
      {() => <div>Content</div>}
    </QueryState>,
  )

describe('QueryState', () => {
  it('shows a missing resource as not found, without retry', () => {
    renderState(
      new ApiError(404, {
        title: 'Not found',
        status: 404,
        detail: 'Booking 999999 was not found.',
        code: 'resource.not_found',
      }),
    )

    expect(screen.getByText('Not found')).toBeInTheDocument()
    expect(screen.getByText('Booking 999999 was not found.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Try again' })).not.toBeInTheDocument()
  })

  it('offers a retry for a server error', () => {
    renderState(
      new ApiError(500, {
        title: 'Internal Server Error',
        status: 500,
        detail: 'An unexpected error occurred.',
        code: 'server.unexpected',
      }),
    )

    expect(screen.getByText('Could not load the data')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
  })
})
