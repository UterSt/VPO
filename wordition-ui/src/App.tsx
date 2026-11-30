import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { Toaster } from 'sonner'
import { Layout } from '@/components/layout/Layout'
import { ProtectedRoute } from '@/components/shared/ProtectedRoute'
import { LoginPage } from '@/pages/auth/LoginPage'
import { RegisterPage } from '@/pages/auth/RegisterPage'
import { DashboardPage } from '@/pages/DashboardPage'
import { CardsPage } from '@/pages/cards/CardsPage'
import { CardFormPage } from '@/pages/cards/CardFormPage'
import { ReviewPage } from '@/pages/cards/ReviewPage'
import { TextsPage } from '@/pages/texts/TextsPage'
import { TextFormPage } from '@/pages/texts/TextFormPage'
import { TextReaderPage } from '@/pages/texts/TextReaderPage'
import { SettingsPage } from '@/pages/SettingsPage'

const qc = new QueryClient({
  defaultOptions: { queries: { retry: 1, staleTime: 1000 * 30 } },
})

export default function App() {
  return (
    <QueryClientProvider client={qc}>
      <BrowserRouter>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route
            element={
              <ProtectedRoute>
                <Layout />
              </ProtectedRoute>
            }
          >
            <Route index element={<DashboardPage />} />
            <Route path="cards" element={<CardsPage />} />
            <Route path="cards/new" element={<CardFormPage />} />
            <Route path="cards/:id/edit" element={<CardFormPage />} />
            <Route path="cards/review" element={<ReviewPage />} />
            <Route path="texts" element={<TextsPage />} />
            <Route path="texts/new" element={<TextFormPage />} />
            <Route path="texts/:id" element={<TextReaderPage />} />
            <Route path="texts/:id/edit" element={<TextFormPage />} />
            <Route path="settings" element={<SettingsPage />} />
          </Route>
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
      <Toaster
        position="bottom-right"
        toastOptions={{
          style: {
            background: 'hsl(var(--card))',
            border: '1px solid hsl(var(--border))',
            color: 'hsl(var(--foreground))',
          },
        }}
      />
    </QueryClientProvider>
  )
}
