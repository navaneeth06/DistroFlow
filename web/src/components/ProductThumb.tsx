type Props = {
  name: string
  imageUrl: string | null
  size?: 'sm' | 'md' | 'lg'
}

// Empty alt: the product name is always shown next to it.
export default function ProductThumb({ name, imageUrl, size = 'sm' }: Props) {
  if (imageUrl) return <img className={`thumb thumb-${size}`} src={imageUrl} alt="" loading="lazy" />

  return (
    <span className={`thumb thumb-${size} thumb-empty`} aria-hidden="true">
      {name.charAt(0).toUpperCase()}
    </span>
  )
}
