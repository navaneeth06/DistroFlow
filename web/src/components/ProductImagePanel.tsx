import { useRef, useState, type ChangeEvent } from 'react'
import { errorMessage, request } from '../lib/api'
import type { Product } from '../lib/types'
import ProductThumb from './ProductThumb'

const maxBytes = 1024 * 1024

type Props = {
  productId: string
  name: string
  imageUrl: string | null
}

export default function ProductImagePanel({ productId, name, imageUrl: initialUrl }: Props) {
  const fileInput = useRef<HTMLInputElement>(null)
  const [imageUrl, setImageUrl] = useState(initialUrl)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function send(method: 'PUT' | 'DELETE', body?: FormData) {
    setError('')
    setBusy(true)
    try {
      const product = await request<Product>(`/products/${productId}/image`, { method, body })
      setImageUrl(product.imageUrl)
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  function handleFile(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return

    // Checked again on the server; this just saves a slow upload that would be refused.
    if (file.size > maxBytes) {
      setError('The image must be 1 MB or smaller.')
      return
    }
    const form = new FormData()
    form.append('file', file)
    send('PUT', form)
  }

  return (
    <section className="panel image-panel">
      <ProductThumb name={name} imageUrl={imageUrl} size="lg" />
      <div>
        <h2>Photo</h2>
        <p className="muted">JPEG, PNG or WebP, up to 1 MB. Shops see it when they order.</p>
        <input
          ref={fileInput}
          type="file"
          accept="image/jpeg,image/png,image/webp"
          onChange={handleFile}
          hidden
        />
        <div className="actions">
          <button type="button" disabled={busy} onClick={() => fileInput.current?.click()}>
            {busy ? 'Uploading…' : imageUrl ? 'Replace photo' : 'Upload photo'}
          </button>
          {imageUrl && (
            <button type="button" className="secondary" disabled={busy} onClick={() => send('DELETE')}>
              Remove
            </button>
          )}
        </div>
        {error && <p className="error">{error}</p>}
      </div>
    </section>
  )
}
