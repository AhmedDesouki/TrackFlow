// Verifies the product-plan/ import path is configured correctly.
// This import has no runtime effect — it only validates the module resolves.
import type {} from '../../product-plan/data-shapes/overview'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App.tsx'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
