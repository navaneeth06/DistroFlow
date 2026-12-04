import { describe, expect, it } from 'vitest'
import { problemMessage } from './api'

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
