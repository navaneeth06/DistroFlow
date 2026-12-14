import { useEffect, useRef, useState } from 'react'

type Pending = { message: string; resolve: (ok: boolean) => void }

// Works like window.confirm, but awaited and drawn in the app's own style.
export function useConfirm() {
  const [pending, setPending] = useState<Pending | null>(null)
  const dialogRef = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    if (pending) dialogRef.current?.showModal()
  }, [pending])

  function confirm(message: string) {
    return new Promise<boolean>(resolve => setPending({ message, resolve }))
  }

  function close(ok: boolean) {
    dialogRef.current?.close()
    pending?.resolve(ok)
    setPending(null)
  }

  const dialog = (
    <dialog
      ref={dialogRef}
      className="confirm-dialog"
      onCancel={e => {
        // Esc counts as "Go back".
        e.preventDefault()
        close(false)
      }}
    >
      <p>{pending?.message}</p>
      <div className="confirm-actions">
        <button type="button" className="secondary" onClick={() => close(false)}>
          Go back
        </button>
        <button type="button" onClick={() => close(true)}>
          Confirm
        </button>
      </div>
    </dialog>
  )

  return { confirm, dialog }
}
