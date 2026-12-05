import { useState } from 'react'
import type { Cart } from '../../lib/cart'
import { formatMoney } from '../../lib/money'
import { describeOffer } from '../../lib/offers'
import type { CatalogueFacets, CatalogueProduct, Paged } from '../../lib/types'
import { useFetch } from '../../lib/useFetch'
import Pager from '../Pager'
import ProductThumb from '../ProductThumb'
import SearchBox from '../SearchBox'
import FacetFilter from './FacetFilter'
import QuantityStepper from './QuantityStepper'

const pageSize = 24

type Props = {
  productsPath: string
  facetsPath: string
  token?: string
  cart: Cart
  onQuantityChange: (product: CatalogueProduct, quantity: number) => void
}

export default function Catalogue({ productsPath, facetsPath, token, cart, onQuantityChange }: Props) {
  const [filter, setFilter] = useState({ search: '', brand: '', category: '' })
  const [page, setPage] = useState(1)

  const query = new URLSearchParams(filter).toString()
  const { data, error } = useFetch<Paged<CatalogueProduct>>(`${productsPath}?${query}&page=${page}&pageSize=${pageSize}`, token)
  const { data: facets } = useFetch<CatalogueFacets>(`${facetsPath}?${query}`, token)

  function change(field: keyof typeof filter, value: string) {
    setFilter(f => ({ ...f, [field]: value }))
    setPage(1)
  }

  const filtered = filter.search || filter.brand || filter.category

  return (
    <div className="catalogue">
      <div className="catalogue-filters">
        <SearchBox value={filter.search} onChange={value => change('search', value)} placeholder="Search by name or SKU" />
        {facets && (
          <>
            <FacetFilter label="Brand" options={facets.brands} value={filter.brand} onChange={v => change('brand', v)} />
            <FacetFilter
              label="Category"
              options={facets.categories}
              value={filter.category}
              onChange={v => change('category', v)}
            />
          </>
        )}
      </div>

      {error && <p className="alert">{error}</p>}
      {!data && !error && <p className="muted">Loading products…</p>}
      {data?.items.length === 0 && (
        <p className="muted">{filtered ? 'No products match these filters.' : 'No products are available to order yet.'}</p>
      )}

      {data && data.items.length > 0 && (
        <div className="card">
          <ul className="catalogue-list">
            {data.items.map(p => {
              const quantity = cart[p.productId]?.quantity ?? 0
              return (
                <li key={p.productId} className="catalogue-item">
                  <ProductThumb name={p.name} imageUrl={p.imageUrl} size="md" />
                  <div className="catalogue-item-info">
                    <div className="catalogue-item-name">{p.name}</div>
                    <div className="muted catalogue-item-meta">
                      {[p.brand, p.sku].filter(Boolean).join(' · ')}
                    </div>
                    <div className="catalogue-item-price">
                      {formatMoney(p.price)} <span className="muted">/ {p.unit}</span>
                    </div>
                    {p.offers.map(offer => (
                      <span key={offer.name} className="offer">
                        {describeOffer(offer)}
                      </span>
                    ))}
                  </div>
                  {quantity === 0 ? (
                    <button type="button" className="secondary add-button" onClick={() => onQuantityChange(p, 1)}>
                      Add
                    </button>
                  ) : (
                    <QuantityStepper label={p.name} value={quantity} onChange={q => onQuantityChange(p, q)} />
                  )}
                </li>
              )
            })}
          </ul>
          <Pager page={data.page} pageSize={data.pageSize} totalCount={data.totalCount} onChange={setPage} />
        </div>
      )}
    </div>
  )
}
