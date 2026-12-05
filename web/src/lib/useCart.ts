import { useEffect, useState } from 'react'
import type { Cart } from './cart'

// With a storage key the cart survives a reload or closing the tab; without one it lives in memory.
export function useCart(storageKey?: string) {
  const [cart, setCart] = useState<Cart>(() => loadCart(storageKey))

  useEffect(() => {
    if (storageKey) localStorage.setItem(storageKey, JSON.stringify(cart))
  }, [storageKey, cart])

  return [cart, setCart] as const
}

function loadCart(storageKey?: string): Cart {
  const saved = storageKey ? localStorage.getItem(storageKey) : null
  if (!saved) return {}
  try {
    return JSON.parse(saved) as Cart
  } catch {
    // A damaged saved cart just starts empty.
    return {}
  }
}
