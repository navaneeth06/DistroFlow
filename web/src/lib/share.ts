export function whatsAppUrl(phone: string, shopName: string, link: string): string {
  const text = `Hi ${shopName}, you can place your orders here: ${link}`
  return `https://wa.me/${phone.replace(/\D/g, '')}?text=${encodeURIComponent(text)}`
}
