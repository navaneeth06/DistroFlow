import { roleDescriptions, Roles } from '../auth/roles'

export default function RoleCheckboxes({ value, onChange }: { value: string[]; onChange: (roles: string[]) => void }) {
  function toggle(role: string) {
    onChange(value.includes(role) ? value.filter(r => r !== role) : [...value, role])
  }

  return (
    <div className="role-list">
      {Object.values(Roles).map(role => (
        <label key={role} className="role-option">
          <input type="checkbox" checked={value.includes(role)} onChange={() => toggle(role)} />
          <span>
            <strong>{role}</strong>
            <small>{roleDescriptions[role]}</small>
          </span>
        </label>
      ))}
    </div>
  )
}
