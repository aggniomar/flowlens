const steps = ['Nom et description', 'Lien du dépôt', 'Jeton d’accès (si privé)']

/** Progress of the "Nouveau projet" wizard. `current` starts at 0. */
export function WizardSteps({ current }: { current: number }) {
  return (
    <ol className="mt-3 flex flex-wrap gap-x-4 gap-y-1 text-sm" aria-label="Étapes">
      {steps.map((label, index) => (
        <li
          key={label}
          aria-current={index === current ? 'step' : undefined}
          className={index === current ? 'font-medium' : 'text-muted-foreground'}
        >
          {index + 1}. {label}
        </li>
      ))}
    </ol>
  )
}
