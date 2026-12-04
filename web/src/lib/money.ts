const rupees = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })

export function formatMoney(amount: number): string {
  return rupees.format(amount)
}
