// Mirrors EmployeeRoles on the API. Used only to hide buttons; the API enforces access.
export const Roles = {
  Administrator: 'Administrator',
  SalesStaff: 'Sales Staff',
  DispatchStaff: 'Dispatch Staff',
  Approver: 'Approver',
  AccountsStaff: 'Accounts Staff',
} as const

export function hasAnyRole(userRoles: string[] | undefined, ...allowed: string[]): boolean {
  return allowed.some(role => userRoles?.includes(role))
}
