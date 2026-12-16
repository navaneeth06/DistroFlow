import { INDIAN_STATES } from '../lib/indianStates'

export type Address = {
  addressLine: string
  city: string
  state: string
  pinCode: string
}

export default function AddressFields({ value, onChange }: { value: Address; onChange: (address: Address) => void }) {
  function update(field: keyof Address, text: string) {
    onChange({ ...value, [field]: text })
  }

  return (
    <>
      <label>
        <span>Address</span>
        <input
          value={value.addressLine}
          onChange={e => update('addressLine', e.target.value)}
          placeholder="Shop no., building, street"
          autoComplete="street-address"
          required
          minLength={3}
          maxLength={200}
        />
      </label>
      <div className="row">
        <label className="grow">
          <span>City</span>
          <input
            value={value.city}
            onChange={e => update('city', e.target.value)}
            autoComplete="address-level2"
            required
            minLength={2}
            maxLength={100}
          />
        </label>
        <label className="grow">
          <span>State</span>
          <select value={value.state} onChange={e => update('state', e.target.value)} required>
            <option value="">Select a state</option>
            {INDIAN_STATES.map(state => (
              <option key={state} value={state}>
                {state}
              </option>
            ))}
          </select>
        </label>
        <label className="grow">
          <span>PIN code</span>
          <input
            value={value.pinCode}
            onChange={e => update('pinCode', e.target.value)}
            inputMode="numeric"
            autoComplete="postal-code"
            required
            pattern="[1-9][0-9]{5}"
            maxLength={6}
            title="6 digits"
          />
        </label>
      </div>
    </>
  )
}
