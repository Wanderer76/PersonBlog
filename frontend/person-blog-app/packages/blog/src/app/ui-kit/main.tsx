import { createRoot } from 'react-dom/client';
import { MemoryRouter } from 'react-router-dom';
import { Showcase } from './Showcase';

createRoot(document.getElementById('root')!).render(
  <MemoryRouter>
    <Showcase />
  </MemoryRouter>
);
