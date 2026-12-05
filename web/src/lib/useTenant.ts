import { useOutletContext } from 'react-router'
import type { Tenant } from './types'

export type TenantContext = { tenant: Tenant | null; reloadTenant: () => void }

// Loaded once by the layout, so the top bar and Settings always show the same distributor.
export function useTenant() {
  return useOutletContext<TenantContext>()
}
