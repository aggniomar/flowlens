import { createBrowserRouter } from 'react-router'
import { AppLayout } from '@/components/layout/AppLayout'
import { PlaceholderPage } from '@/pages/PlaceholderPage'

export const router = createBrowserRouter([
  {
    element: <AppLayout />,
    children: [
      { path: '/', element: <PlaceholderPage title="Accueil" /> },
      { path: '/register', element: <PlaceholderPage title="Inscription" /> },
      { path: '/login', element: <PlaceholderPage title="Connexion" /> },
      { path: '/check-email', element: <PlaceholderPage title="Vérifiez votre boîte mail" /> },
      { path: '/confirm-email', element: <PlaceholderPage title="Confirmation de l'e-mail" /> },
      { path: '/repositories', element: <PlaceholderPage title="Mes projets" /> },
      { path: '/repositories/:id', element: <PlaceholderPage title="Projet" /> },
      { path: '*', element: <PlaceholderPage title="Page introuvable" /> },
    ],
  },
])
