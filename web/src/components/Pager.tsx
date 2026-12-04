type Props = {
  page: number
  pageSize: number
  totalCount: number
  onChange: (page: number) => void
}

export default function Pager({ page, pageSize, totalCount, onChange }: Props) {
  const pageCount = Math.max(1, Math.ceil(totalCount / pageSize))

  return (
    <div className="pager">
      <span className="muted">
        Page {page} of {pageCount} · {totalCount} total
      </span>
      <button className="secondary" disabled={page <= 1} onClick={() => onChange(page - 1)}>
        Previous
      </button>
      <button className="secondary" disabled={page >= pageCount} onClick={() => onChange(page + 1)}>
        Next
      </button>
    </div>
  )
}
