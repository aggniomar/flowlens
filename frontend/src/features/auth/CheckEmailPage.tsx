import { useState } from 'react'
import { Link, useLocation } from 'react-router'
import { ApiError } from '@/api/client'
import { Alert } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { authApi } from './authApi'
import { AuthCard } from './AuthCard'

/** Shown after registration; lets the user ask for a new confirmation link. */
export function CheckEmailPage() {
  const location = useLocation()
  const initialEmail = (location.state as { email?: string } | null)?.email ?? ''
  const [email, setEmail] = useState(initialEmail)
  const [message, setMessage] = useState<{ variant: 'success' | 'error'; text: string } | null>(
    null,
  )
  const [sending, setSending] = useState(false)

  const resend = async () => {
    setSending(true)
    setMessage(null)
    try {
      const response = await authApi.resendConfirmation(email.trim())
      setMessage({ variant: 'success', text: response.message })
    } catch (error) {
      setMessage({
        variant: 'error',
        text:
          error instanceof ApiError && error.status === 400
            ? 'Saisissez une adresse e-mail valide.'
            : 'Impossible de renvoyer le lien pour le moment.',
      })
    } finally {
      setSending(false)
    }
  }

  return (
    <AuthCard
      title="Vérifiez votre boîte mail"
      description={
        initialEmail ? (
          <>
            Nous avons envoyé un lien de confirmation à <strong>{initialEmail}</strong>. Il est
            valable 24 heures.
          </>
        ) : (
          'Nous vous avons envoyé un lien de confirmation. Il est valable 24 heures.'
        )
      }
    >
      <div className="flex flex-col gap-4">
        <Alert>
          <strong>Pensez à regarder dans vos courriers indésirables (spam)</strong> : l&apos;e-mail
          de confirmation y arrive souvent.
        </Alert>
        <p className="text-sm text-muted-foreground">
          Toujours rien après quelques minutes ? Demandez un nouveau lien.
        </p>
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="resend-email">E-mail</Label>
          <Input
            id="resend-email"
            type="email"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
          />
        </div>
        <Button onClick={resend} disabled={sending || email.trim() === ''}>
          {sending ? 'Envoi…' : 'Renvoyer le lien'}
        </Button>
        {message && <Alert variant={message.variant}>{message.text}</Alert>}
        <Link to="/login" className="text-sm underline">
          Retour à la connexion
        </Link>
      </div>
    </AuthCard>
  )
}
