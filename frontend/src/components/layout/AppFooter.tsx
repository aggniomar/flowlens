import { Link } from 'react-router'
import { useAuth } from '@/features/auth/useAuth'
import { FlowLensMark } from './FlowLensMark'

const year = new Date().getFullYear()

type FooterLink = { label: string; to: string }

const discover: FooterLink[] = [
  { label: 'Accueil', to: '/' },
  { label: 'Comment ça marche', to: '/#etapes' },
  { label: 'Les 5 métriques', to: '/#metriques' },
]

const visitorLinks: FooterLink[] = [
  { label: 'Créer un compte', to: '/register' },
  { label: 'Se connecter', to: '/login' },
]

const userLinks: FooterLink[] = [
  { label: 'Mes projets', to: '/projects' },
  { label: 'Mon profil', to: '/profile' },
]

const resources: FooterLink[] = [
  { label: 'Code source sur GitHub', to: 'https://github.com/aggniomar/flowlens' },
  { label: 'Guide officiel DORA', to: 'https://dora.dev/guides/dora-metrics/' },
]

function LinkColumn({ title, links }: { title: string; links: FooterLink[] }) {
  return (
    <div>
      <h2 className="text-sm font-semibold">{title}</h2>
      <ul className="mt-3 space-y-2 text-sm text-muted-foreground">
        {links.map(({ label, to }) => (
          <li key={to}>
            <Link
              to={to}
              className="transition-colors hover:text-foreground"
              // Other sites open in a new tab, so that FlowLens stays open.
              {...(to.startsWith('https://') && { target: '_blank', rel: 'noreferrer' })}
            >
              {label}
            </Link>
          </li>
        ))}
      </ul>
    </div>
  )
}

export function AppFooter() {
  const { status } = useAuth()

  return (
    <footer className="mt-16 border-t">
      <div className="mx-auto max-w-6xl px-4">
        <div className="grid grid-cols-2 gap-x-6 gap-y-10 py-12 md:grid-cols-[2fr_1fr_1fr_1fr]">
          <div className="col-span-2 max-w-xs md:col-span-1">
            <p className="flex items-center gap-2 text-lg font-semibold">
              <FlowLensMark className="size-6" />
              FlowLens
            </p>
            <p className="mt-3 text-sm text-muted-foreground">
              Les métriques DORA et l&apos;activité de votre équipe, à partir d&apos;un simple lien.
            </p>
          </div>
          <LinkColumn title="Découvrir" links={discover} />
          <LinkColumn
            title="Compte"
            links={status === 'authenticated' ? userLinks : visitorLinks}
          />
          <LinkColumn title="Ressources" links={resources} />
        </div>
        <div className="flex flex-col gap-1 border-t py-5 text-xs text-muted-foreground sm:flex-row sm:justify-between">
          <p>© {year} FlowLens</p>
          <p>Projet de fin d&apos;année</p>
        </div>
      </div>
    </footer>
  )
}
