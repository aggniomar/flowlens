import { useParams } from 'react-router'

interface PlaceholderPageProps {
  title: string
}

/** Temporary page used until each feature is implemented. */
export function PlaceholderPage({ title }: PlaceholderPageProps) {
  const { id } = useParams()

  return (
    <section>
      <h1 className="text-2xl font-semibold">{title}</h1>
      {id && <p className="mt-2 text-muted-foreground">Identifiant : {id}</p>}
      <p className="mt-2 text-muted-foreground">Page en construction.</p>
    </section>
  )
}
