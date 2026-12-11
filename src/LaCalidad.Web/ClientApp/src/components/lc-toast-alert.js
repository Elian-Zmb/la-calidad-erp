/**
 * <lc-toast-alert> - Toasts reactivos suscritos a erpStore.notificaciones
 */
const template = document.createElement('template');
template.innerHTML = `
  <style>
    :host {
      position: fixed;
      right: 1rem;
      bottom: 1rem;
      z-index: 2000;
      display: block;
      font-family: "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif;
    }
    .stack { display: flex; flex-direction: column; gap: .6rem; width: min(360px, calc(100vw - 2rem)); }
    .toast {
      display: flex;
      align-items: flex-start;
      gap: .75rem;
      padding: .85rem .9rem;
      border-radius: 14px;
      border: 1px solid var(--lc-border, #e8e1db);
      background: var(--lc-card-bg, #fff);
      color: var(--lc-text, #0B1220);
      box-shadow: 0 14px 30px rgba(15,23,42,.16);
      animation: in .18s ease-out;
    }
    .toast.info { border-left: 5px solid #607d8b; }
    .toast.success { border-left: 5px solid #2f7d57; }
    .toast.warning { border-left: 5px solid #C9A24D; }
    .toast.error { border-left: 5px solid #b23a48; }
    .icon { font-size: 1rem; line-height: 1.2; margin-top: .05rem; }
    .msg { flex: 1; font-size: .88rem; line-height: 1.35; white-space: pre-wrap; }
    .close {
      background: transparent; border: 0; color: var(--lc-muted, #6c7a89);
      cursor: pointer; font-size: 1rem; line-height: 1; padding: .1rem;
    }
    .close:hover { color: var(--lc-text, #0B1220); }
    @keyframes in { from { transform: translateY(8px); opacity: 0; } to { transform: translateY(0); opacity: 1; } }
  </style>
  <div class="stack" part="stack" aria-live="polite" aria-atomic="false"></div>
`;

const ICONS = { info: 'ℹ', success: '✓', warning: '⚠', error: '!' };

class LcToastAlert extends HTMLElement {
  constructor() {
    super();
    this.attachShadow({ mode: 'open' });
    this.shadowRoot.appendChild(template.content.cloneNode(true));
    this._unsub = null;
    this._timers = new Map();
    this._known = new Set();
  }

  connectedCallback() {
    this._render([]);
    const store = window.LaCalidadStore;
    if (store) {
      this._render(store.notificaciones || []);
      (store.notificaciones || []).forEach(n => this._schedule(n));
      this._known = new Set((store.notificaciones || []).map(n => n.id));
      this._unsub = store.subscribe('notificaciones', (detail) => {
        const list = detail?.notificaciones || store.notificaciones || [];
        // schedule only new ones
        list.forEach(n => {
          if (!this._known.has(n.id)) { this._known.add(n.id); this._schedule(n); }
        });
        // clear timers for removed
        for (const id of Array.from(this._timers.keys())) {
          if (!list.find(n => n.id === id)) { clearTimeout(this._timers.get(id)); this._timers.delete(id); }
        }
        this._render(list);
      });
    }
  }

  disconnectedCallback() {
    if (this._unsub) this._unsub();
    for (const t of this._timers.values()) clearTimeout(t);
    this._timers.clear();
  }

  _schedule(n) {
    if (!n || this._timers.has(n.id)) return;
    const ms = Number(n.timeoutMs ?? 4000);
    if (ms > 0) {
      const t = setTimeout(() => {
        this._timers.delete(n.id);
        window.LaCalidadStore?.dismissNotification(n.id);
      }, ms);
      this._timers.set(n.id, t);
    }
  }

  _render(list) {
    const stack = this.shadowRoot.querySelector('.stack');
    stack.innerHTML = '';
    (list || []).forEach(n => {
      const el = document.createElement('div');
      el.className = `toast ${n.tipo || 'info'}`;
      el.innerHTML = `
        <span class="icon" aria-hidden="true">${ICONS[n.tipo] || ICONS.info}</span>
        <div class="msg"></div>
        <button class="close" type="button" aria-label="Cerrar notificación">×</button>
      `;
      el.querySelector('.msg').textContent = n.mensaje || '';
      el.querySelector('.close').addEventListener('click', () => {
        window.LaCalidadStore?.dismissNotification(n.id);
      });
      stack.appendChild(el);
    });
  }
}

if (!customElements.get('lc-toast-alert')) customElements.define('lc-toast-alert', LcToastAlert);
export { LcToastAlert };
