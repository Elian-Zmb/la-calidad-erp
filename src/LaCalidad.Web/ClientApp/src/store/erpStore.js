/**
 * Store global reactivo (pub/sub) para La Calidad ERP.
 * Sin dependencias externas. Expone window.LaCalidadStore.
 */
const THEME_KEY = 'lc-theme';

function safeJsonParse(value, fallback) {
  try { return JSON.parse(value); } catch { return fallback; }
}

function normalizeTheme(value) {
  return value === 'dark' ? 'dark' : 'light';
}

function calcTotal(items) {
  return items.reduce((sum, it) => sum + (Number(it.cantidad) || 0) * (Number(it.precioUnitario) || 0), 0);
}

class ErpStore extends EventTarget {
  constructor() {
    super();
    const storedTheme = typeof localStorage !== 'undefined' ? localStorage.getItem(THEME_KEY) : null;
    const domTheme = typeof document !== 'undefined' ? document.documentElement?.dataset?.theme : null;
    this.theme = normalizeTheme(storedTheme || domTheme || 'light');

    this.contexto = {
      sucursalActiva: null,
      usuarioEmail: null,
      rol: null
    };

    this.carrito = {
      items: [],
      esConsumidorFinal: true,
      total: 0,
      excedeLimiteConsumidorFinal: false
    };

    this.notificaciones = [];
    this._nextNotifId = 1;
  }

  // ---------- util ----------
  _emit(name, detail = {}) {
    this.dispatchEvent(new CustomEvent(name, { detail }));
    this.dispatchEvent(new CustomEvent('change', { detail: { type: name, ...detail } }));
  }

  subscribe(name, handler) {
    const fn = (e) => handler(e.detail);
    this.addEventListener(name, fn);
    return () => this.removeEventListener(name, fn);
  }

  getState() {
    return {
      theme: this.theme,
      contexto: { ...this.contexto },
      carrito: { ...this.carrito, items: this.carrito.items.map(i => ({ ...i })) },
      notificaciones: this.notificaciones.map(n => ({ ...n }))
    };
  }

  // ---------- theme ----------
  initTheme() {
    this.applyTheme(this.theme, { persist: false, silent: true });
    // Sync in case early inline script set it
    const domTheme = document.documentElement?.dataset?.theme;
    if (domTheme && domTheme !== this.theme) {
      this.applyTheme(domTheme, { persist: true, silent: false });
    } else {
      this._emit('theme', { theme: this.theme });
    }
  }

  setTheme(theme) {
    this.applyTheme(normalizeTheme(theme), { persist: true, silent: false });
  }

  toggleTheme() {
    this.setTheme(this.theme === 'dark' ? 'light' : 'dark');
    return this.theme;
  }

  applyTheme(theme, { persist = true, silent = false } = {}) {
    this.theme = normalizeTheme(theme);
    if (typeof document !== 'undefined') {
      document.documentElement.dataset.theme = this.theme;
      document.documentElement.style.colorScheme = this.theme;
    }
    if (persist && typeof localStorage !== 'undefined') {
      localStorage.setItem(THEME_KEY, this.theme);
    }
    // Keep legacy toggle button in sync if present
    this._syncThemeToggle(this.theme);
    if (!silent) this._emit('theme', { theme: this.theme });
  }

  _syncThemeToggle(theme) {
    const button = document.getElementById('themeToggle');
    const icon = document.getElementById('themeToggleIcon');
    const text = document.getElementById('themeToggleText');
    if (!button) return;
    const isDark = theme === 'dark';
    button.setAttribute('aria-pressed', isDark ? 'true' : 'false');
    if (icon) icon.textContent = isDark ? '\u2600' : '\u263E';
    if (text) text.textContent = isDark ? 'Tema claro' : 'Tema oscuro';
  }

  // ---------- contexto ----------
  setContexto(partial = {}) {
    this.contexto = { ...this.contexto, ...partial };
    this._emit('contexto', { contexto: { ...this.contexto } });
  }

  setSucursalActiva(sucursalActiva) {
    this.setContexto({ sucursalActiva });
  }

  // ---------- carrito ----------
  _recalcCarrito() {
    const total = calcTotal(this.carrito.items);
    this.carrito.total = Math.round(total * 100) / 100;
    this.carrito.excedeLimiteConsumidorFinal = !!this.carrito.esConsumidorFinal && this.carrito.total > 50;
  }

  _emitCarrito() {
    this._recalcCarrito();
    this._emit('carrito', { carrito: this.getState().carrito });
  }

  setCarrito(items = [], { esConsumidorFinal } = {}) {
    this.carrito.items = (items || []).map((it) => this._normalizeItem(it));
    if (typeof esConsumidorFinal === 'boolean') this.carrito.esConsumidorFinal = esConsumidorFinal;
    this._emitCarrito();
  }

  _normalizeItem(it) {
    const cantidad = Number(it.cantidad) || 0;
    const precioUnitario = Number(it.precioUnitario) || 0;
    return {
      productoId: it.productoId ?? null,
      descripcion: it.descripcion ?? '',
      cantidad,
      precioUnitario,
      subtotal: Math.round(cantidad * precioUnitario * 100) / 100
    };
  }

  addItem(item) {
    const normalized = this._normalizeItem(item);
    const idx = this.carrito.items.findIndex(x =>
      (normalized.productoId != null && x.productoId === normalized.productoId && x.descripcion === normalized.descripcion)
      || (normalized.productoId == null && x.descripcion === normalized.descripcion && x.precioUnitario === normalized.precioUnitario)
    );
    if (idx >= 0) {
      const existing = this.carrito.items[idx];
      const merged = this._normalizeItem({
        ...existing,
        cantidad: (Number(existing.cantidad) || 0) + normalized.cantidad
      });
      this.carrito.items[idx] = merged;
    } else {
      this.carrito.items.push(normalized);
    }
    this._emitCarrito();
  }

  removeItem(index) {
    if (index >= 0 && index < this.carrito.items.length) {
      this.carrito.items.splice(index, 1);
      this._emitCarrito();
    }
  }

  clearCarrito() {
    this.carrito.items = [];
    this._emitCarrito();
  }

  setConsumidorFinal(value) {
    this.carrito.esConsumidorFinal = !!value;
    this._emitCarrito();
  }

  // ---------- notificaciones ----------
  notify(tipo, mensaje, { timeoutMs = 4000 } = {}) {
    const allowed = ['info', 'success', 'warning', 'error'];
    const n = {
      id: this._nextNotifId++,
      tipo: allowed.includes(tipo) ? tipo : 'info',
      mensaje: String(mensaje ?? ''),
      timeoutMs
    };
    this.notificaciones.push(n);
    this._emit('notificaciones', { notificaciones: this.getState().notificaciones, added: n });
    return n.id;
  }

  dismissNotification(id) {
    const before = this.notificaciones.length;
    this.notificaciones = this.notificaciones.filter(n => n.id !== id);
    if (this.notificaciones.length !== before) {
      this._emit('notificaciones', { notificaciones: this.getState().notificaciones, dismissedId: id });
    }
  }

  clearNotifications() {
    this.notificaciones = [];
    this._emit('notificaciones', { notificaciones: [], cleared: true });
  }
}

const erpStore = new ErpStore();
if (typeof window !== 'undefined') {
  window.LaCalidadStore = erpStore;
}

export { erpStore, ErpStore };
