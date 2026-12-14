import { useRef, useState, type ChangeEvent, type ReactNode } from 'react'
import { errorMessage, request } from '../lib/api'

const maxBytes = 1024 * 1024

type Props = {
  title: string
  hint: string
  // PUT uploads to this path and DELETE removes; both answer with the saved record.
  path: string
  urlField: 'imageUrl' | 'logoUrl'
  imageUrl: string | null
  preview: (url: string | null) => ReactNode
  onChange?: (url: string | null) => void
}

// Used for product photos and the distributor logo.
export default function ImageUploadPanel({ title, hint, path, urlField, imageUrl: initialUrl, preview, onChange }: Props) {
  const fileInput = useRef<HTMLInputElement>(null)
  const [imageUrl, setImageUrl] = useState(initialUrl)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function send(method: 'PUT' | 'DELETE', body?: FormData) {
    setError('')
    setBusy(true)
    try {
      const saved = await request<Record<string, unknown>>(path, { method, body })
      const url = (saved[urlField] as string | null) ?? null
      setImageUrl(url)
      onChange?.(url)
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
      {preview(imageUrl)}
      <div>
        <h2>{title}</h2>
        <p className="muted">{hint}</p>
        <input ref={fileInput} type="file" accept="image/jpeg,image/png,image/webp" onChange={handleFile} hidden />
        <div className="actions">
          <button type="button" disabled={busy} onClick={() => fileInput.current?.click()}>
            {busy ? 'Uploading…' : imageUrl ? 'Replace' : 'Upload'}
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
