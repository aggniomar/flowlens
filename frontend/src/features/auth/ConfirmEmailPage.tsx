import { useEffect, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Alert } from '@/components/ui/alert'
import { buttonVariants } from '@/components/ui/button'
import { authApi } from './authApi'
import { AuthCard } from './AuthCard'

type ConfirmState = 'pending' | 'success' | 'error'

/** Target of the link in the confirmation e-mail: /confirm-email?userId=...&token=... (EF-05). */
export function ConfirmEmailPage() {
  const [params] = useSearchParams()
  const userId = params.get('userId')
  const token = params.get('token')
  const [state, setState] = useState<ConfirmState>(userId && token ? 'pending' : 'error')
  const started = useRef(false)

  useEffect(() => {
    // Guard against the double effect of React StrictMode: confirm only once.
    if (!userId || !token || started.current) {
      return
    }
    started.current = true
    authApi
      .confirmEmail(userId, token)
      .then(() => setState('success'))
      .catch(() => setState('error'))
  }, [userId, token])

  return (
    <AuthCard title="Confirmation de l'e-mail">
      {state === 'pending' && <p className="text-muted-foreground">Vérification du lien…</p>}
      {state === 'success' && (
        <div className="flex flex-col gap-4">
          <Alert variant="success">Votre compte est activé. Vous pouvez vous connecter.</Alert>
          <Link to="/login" className={buttonVariants()}>
            Se connecter
          </Link>
        </div>
      )}
      {state === 'error' && (
        <div className="flex flex-col gap-4">
          <Alert variant="error">Ce lien est invalide ou a expiré.</Alert>
          <Link to="/check-email" className={buttonVariants({ variant: 'outline' })}>
            Recevoir un nouveau lien
          </Link>
        </div>
      )}
    </AuthCard>
  )
}
