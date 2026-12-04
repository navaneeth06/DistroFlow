import { afterEach, describe, expect, it, vi } from 'vitest'
import { problemMessage, request } from './api'

describe('problemMessage', () => {
  it('prefers the detail sent by the API', () => {
    expect(problemMessage(409, { title: 'Conflict', detail: 'Credit limit exceeded.' })).toBe('Credit limit exceeded.')
  })

  it('falls back to the first field error for validation problems', () => {
    const problem = { title: 'One or more validation errors occurred.', errors: { Name: ['Name is required.'] } }
    expect(problemMessage(400, problem)).toBe('Name is required.')
  })

  it('hides server details on 5xx', () => {
    expect(problemMessage(500, { title: 'An error occurred while processing your request.' }))
      .toBe('Something went wrong. Please try again.')
  })

  it('explains rate limiting, which has no body', () => {
    expect(problemMessage(429, null)).toBe('Too many attempts. Please wait a minute and try again.')
  })

  it('handles an empty body', () => {
    expect(problemMessage(404, null)).toBe('Request failed (404).')
  })
})

describe('request', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('explains an HTML answer instead of failing to parse it', async () => {
    vi.stubGlobal('fetch', async () => new Response('<!doctype html>', { headers: { 'Content-Type': 'text/html' } }))
    await expect(request('/shop/products', { token: 'shop-token' })).rejects.toThrow('Is the API running?')
  })
})

describe('request with a file', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('sends FormData as is and leaves Content-Type to the browser', async () => {
    const fetchMock = vi.fn(async () => Response.json({ id: '1' }))
    vi.stubGlobal('fetch', fetchMock)
    const form = new FormData()

    await request('/products/1/image', { method: 'PUT', body: form, token: 'shop-token' })

    const init = (fetchMock.mock.calls[0] as unknown as [string, RequestInit])[1]
    expect(init.body).toBe(form)
    expect(init.headers).not.toHaveProperty('Content-Type')
  })
})
