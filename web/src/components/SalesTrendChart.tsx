import { formatDay } from '../lib/dates'
import { formatMoney } from '../lib/money'
import type { DailySales } from '../lib/types'

const width = 600
const height = 140
const gap = 4

// One bar per day, as plain SVG; hovering a bar shows its day and amount.
export default function SalesTrendChart({ days }: { days: DailySales[] }) {
  const max = Math.max(...days.map(d => d.amount), 1)
  const barWidth = width / days.length - gap

  return (
    <div className="trend">
      <svg viewBox={`0 0 ${width} ${height}`} preserveAspectRatio="none" role="img" aria-label="Sales per day">
        {days.map((d, i) => {
          // Empty days keep a thin line so the timeline stays readable.
          const barHeight = Math.max((d.amount / max) * height, 2)
          return (
            <rect
              key={d.day}
              className={d.amount > 0 ? 'bar' : 'bar empty'}
              x={i * (barWidth + gap)}
              y={height - barHeight}
              width={barWidth}
              height={barHeight}
              rx={2}
            >
              <title>{`${formatDay(d.day)}: ${formatMoney(d.amount)}`}</title>
            </rect>
          )
        })}
      </svg>
      <div className="trend-axis muted">
        <span>{formatDay(days[0].day)}</span>
        <span>Today</span>
      </div>
    </div>
  )
}
