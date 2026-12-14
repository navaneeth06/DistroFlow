// Mirrors EmployeeRoles on the API. Used only to hide buttons; the API enforces access.
export const Roles = {
  Administrator: 'Administrator',
  SalesStaff: 'Sales Staff',
  DispatchStaff: 'Dispatch Staff',
  Approver: 'Approver',
  AccountsStaff: 'Accounts Staff',
} as const

export const roleDescriptions: Record<string, string> = {
  [Roles.Administrator]: 'Everything, including employees and the catalogue',
  [Roles.SalesStaff]: 'Retailers, ordering links and placing orders',
  [Roles.DispatchStaff]: 'Dispatches and delivers orders',
  [Roles.Approver]: 'Approves and cancels orders, sets retailer credit limits',
  [Roles.AccountsStaff]: 'Invoices and payments',
}

export function hasAnyRole(userRoles: string[] | undefined, ...allowed: string[]): boolean {
  return allowed.some(role => userRoles?.includes(role))
}
