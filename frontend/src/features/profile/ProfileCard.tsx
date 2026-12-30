import { useQuery } from '@tanstack/react-query'
import { ArrowRight, Building2, Mail, MapPin, Phone, type LucideIcon } from 'lucide-react'
import { useFormContext, useWatch } from 'react-hook-form'
import { Link } from 'react-router'
import type { GitProvider } from '@/api/types'
import type { ProfileForm } from '@/features/auth/schemas'
import { projectsApi, projectsQueryKey } from '@/features/projects/projectsApi'
import { ProviderLogo } from '@/features/projects/ProviderLogo'

/** Same idea as the home page drawing: lines that lead to the middle, here the user. */
const lines = [
  'M0 26C90 26 90 110 175 110',
  'M0 74C80 74 90 110 175 110',
  'M0 122C70 122 90 112 175 110',
  'M350 26C260 26 260 110 175 110',
  'M350 74C270 74 260 110 175 110',
  'M350 122C280 122 260 112 175 110',
]

const firstLetter = (text = '') => [...text.trim()][0] ?? ''

function Detail({ icon: Icon, text, empty }: { icon: LucideIcon; text?: string; empty: string }) {
  return (
    <li className="flex items-center gap-3">
      <Icon className="size-4 shrink-0 text-muted-foreground" aria-hidden />
      {text?.trim() ? (
        <span className="min-w-0 break-words">{text}</span>
      ) : (
        <span className="text-muted-foreground">{empty}</span>
      )}
    </li>
  )
}

/** Number of projects and the providers they come from; a plain link while it is not known. */
function ProjectsLink() {
  const projects = useQuery({ queryKey: projectsQueryKey, queryFn: projectsApi.list })
  const count = projects.data?.length
  const providers = [...new Set(projects.data?.flatMap((p) => p.provider ?? []))] as GitProvider[]

  return (
    <Link
      to="/projects"
      className="group flex min-h-15 items-center gap-2 border-t px-6 py-3.5 text-sm transition-colors outline-none hover:bg-muted/60 focus-visible:bg-muted"
    >
      <span className="font-medium">
        {count === undefined && 'Mes projets'}
        {count === 0 && 'Aucun projet'}
        {count !== undefined && count > 0 && `${count} projet${count > 1 ? 's' : ''}`}
      </span>
      <span className="ml-auto flex -space-x-1.5" aria-hidden>
        {providers.map((provider) => (
          <ProviderLogo
            key={provider}
            provider={provider}
            className="size-7.5 rounded-lg border-2 border-background shadow-none"
          />
        ))}
      </span>
      <ArrowRight
        className="size-4 text-muted-foreground transition-transform group-hover:translate-x-0.5 motion-reduce:transition-none"
        aria-hidden
      />
    </Link>
  )
}

/** The user's identity card. It reads the form, so it changes while the user types. */
export function ProfileCard({ email }: { email: string }) {
  const { control } = useFormContext<ProfileForm>()
  const { firstName, lastName, phone, jobTitle, company } = useWatch({ control })

  const name = `${firstName ?? ''} ${lastName ?? ''}`.trim()
  const initials = (firstLetter(firstName) + firstLetter(lastName)).toUpperCase()
  const place = [company?.city, company?.country].filter((part) => part?.trim()).join(', ')

  return (
    <aside
      aria-label="Aperçu de votre profil"
      className="overflow-hidden rounded-3xl border bg-card shadow-2xl shadow-black/5"
    >
      <div className="relative h-37 border-b bg-muted/40">
        <svg
          viewBox="0 0 350 148"
          preserveAspectRatio="none"
          className="absolute inset-0 size-full fill-none"
          aria-hidden
        >
          {lines.map((line, index) => (
            <g key={line}>
              <path d={line} className="stroke-border" strokeWidth="1.5" />
              <path
                d={line}
                pathLength="100"
                className="flow-dash stroke-primary"
                strokeWidth="1.75"
                style={{ animationDelay: `${index * -0.8}s` }}
              />
            </g>
          ))}
        </svg>
        <span
          className="absolute -bottom-9.5 left-1/2 flex size-21 -translate-x-1/2 items-center justify-center rounded-3xl border-4 border-card bg-primary text-3xl font-semibold tracking-tight text-primary-foreground"
          aria-hidden
        >
          {initials || '?'}
        </span>
      </div>
      <div className="px-6 pt-13 pb-5 text-center">
        <p className="text-xl leading-tight font-semibold tracking-tight break-words">
          {name || 'Votre nom'}
        </p>
        <p className="mt-1 text-sm break-words text-muted-foreground">
          {jobTitle?.trim() || 'Votre poste'}
        </p>
      </div>
      <ul className="space-y-3 border-t px-6 py-5 text-sm">
        <Detail icon={Building2} text={company?.name} empty="Votre entreprise" />
        <Detail icon={MapPin} text={place} empty="Votre ville" />
        <Detail icon={Mail} text={email} empty="" />
        <Detail icon={Phone} text={phone} empty="Votre téléphone" />
      </ul>
      <ProjectsLink />
    </aside>
  )
}
