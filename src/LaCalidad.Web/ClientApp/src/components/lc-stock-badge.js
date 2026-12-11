/**
 * <lc-stock-badge> - Badge de estado de stock
 * Atributos: cantidad, minimo, unidad
 */
const template = document.createElement('template');
template.innerHTML = `
  <style>
    :host { display: inline-block; font-family: "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif; }
    .badge {
      display: inline-flex;
      align-items: center;
      gap: .4rem;
      padding: .3rem .7rem;
      border-radius: 999px;
      font-size: .75rem;
      font-weight: 700;
      letter-spacing: .02em;
      border: 1px solid transparent;
      white-space: nowrap;
    }
    .dot { width: .5rem; height: .5rem; border-radius: 50%; background: currentColor; flex: 0 0 auto; }
    .ok { color: #1f6a45; background: rgba(47,125,87,0.12); border-color: rgba(47,125,87,0.25); }
    .low { color: #8a5a00; background: rgba(201,162,77,0.18); border-color: rgba(201,162,77,0.35); }
    .out { color: #a12f3a; background: rgba(178,58,72,0.12); border-color: rgba(178,58,72,0.25); }
    .detail { display:block; margin-top:.2rem; font-size:.7rem; color: var(--lc-muted, #6c7a89); font-weight:500; }
  </style>
  <span class="badge" part="badge"><span class="dot" aria-hidden="true"></span><span class="text"></span></span>
  <span class="detail" part="detail"></span>
`;

class LcStockBadge extends HTMLElement {
  static get observedAttributes() { return ['cantidad', 'minimo', 'unidad']; }

  constructor() {
    super();
    this.attachShadow({ mode: 'open' });
    this.shadowRoot.appendChild(template.content.cloneNode(true));
  }

  connectedCallback() { this._render(); }
  attributeChangedCallback() { this._render(); }

  _toNumber(value) {
    if (value === null || value === undefined || value === '') return 0;
    const n = Number(String(value).replace(',', '.'));
    return Number.isFinite(n) ? n : 0;
  }

  _render() {
    const cantidad = this._toNumber(this.getAttribute('cantidad'));
    const minimo = this._toNumber(this.getAttribute('minimo'));
    const unidad = (this.getAttribute('unidad') || '').trim();
    const badge = this.shadowRoot.querySelector('.badge');
    const text = this.shadowRoot.querySelector('.text');
    const detail = this.shadowRoot.querySelector('.detail');

    let state = 'ok';
    let label = 'Óptimo';
    if (cantidad <= 0) { state = 'out'; label = 'Agotado'; }
    else if (cantidad <= minimo) { state = 'low'; label = 'Stock bajo'; }

    badge.className = `badge ${state}`;
    text.textContent = label;
    const qty = cantidad.toLocaleString('es-EC', { minimumFractionDigits: 0, maximumFractionDigits: 3 });
    const min = minimo.toLocaleString('es-EC', { minimumFractionDigits: 0, maximumFractionDigits: 3 });
    detail.textContent = `Actual: ${qty}${unidad ? ' ' + unidad : ''} · Mín: ${min}${unidad ? ' ' + unidad : ''}`;
  }
}

if (!customElements.get('lc-stock-badge')) customElements.define('lc-stock-badge', LcStockBadge);
export { LcStockBadge };
