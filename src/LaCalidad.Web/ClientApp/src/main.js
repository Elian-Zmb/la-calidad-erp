import { erpStore } from './store/erpStore.js';
import './components/lc-kpi-card.js';
import './components/lc-stock-badge.js';
import './components/lc-toast-alert.js';
import './components/lc-ticket-preview.js';
import './islands/lc-pos-island.js';
import './islands/lc-desposte-island.js';

function boot() {
  erpStore.initTheme();

  // Bridge: conectar toggle existente del layout con el store
  const btn = document.getElementById('themeToggle');
  if (btn && !btn.dataset.lcStoreBound) {
    btn.dataset.lcStoreBound = 'true';
    // Remover comportamiento previo clonando el nodo (el layout trae un script inline heredado)
    const clone = btn.cloneNode(true);
    btn.parentNode.replaceChild(clone, btn);
    clone.addEventListener('click', () => erpStore.toggleTheme());
    // Sincronizar icono/texto al estado actual del store
    erpStore._syncThemeToggle(erpStore.theme);
  }

  // Contexto base desde meta tags (si existen)
  const sucursal = document.querySelector('meta[name="lc-sucursal"]')?.content;
  const usuario = document.querySelector('meta[name="lc-usuario"]')?.content;
  const rol = document.querySelector('meta[name="lc-rol"]')?.content;
  if (sucursal || usuario || rol) {
    erpStore.setContexto({ sucursalActiva: sucursal || null, usuarioEmail: usuario || null, rol: rol || null });
  }

  // Notificación de bienvenida opcional cuando hay mensaje TempData renderizado como data-attr
  const flash = document.querySelector('[data-lc-flash]');
  if (flash) {
    const tipo = flash.getAttribute('data-lc-flash') || 'info';
    const msg = flash.textContent?.trim();
    if (msg) erpStore.notify(tipo, msg);
  }
}

if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', boot);
} else {
  boot();
}

export { erpStore };
