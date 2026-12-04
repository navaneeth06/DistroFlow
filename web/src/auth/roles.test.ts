import { describe, expect, it } from 'vitest'
import { hasAnyRole, Roles } from './roles'

describe('hasAnyRole', () => {
  it('is true when the user has one of the allowed roles', () => {
    expect(hasAnyRole([Roles.SalesStaff], Roles.Administrator, Roles.SalesStaff)).toBe(true)
  })

  it('is false when the user has none of them', () => {
    expect(hasAnyRole([Roles.DispatchStaff], Roles.Administrator)).toBe(false)
  })

  it('is false when there is no session', () => {
    expect(hasAnyRole(undefined, Roles.Administrator)).toBe(false)
  })
})
