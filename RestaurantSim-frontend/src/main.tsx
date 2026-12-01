import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import RestaurantProfielen from './Components/RestaurantProfielen/RestaurantProfielen'
import './index.css'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <main>
      <RestaurantProfielen />
    </main>
  </StrictMode>,
)