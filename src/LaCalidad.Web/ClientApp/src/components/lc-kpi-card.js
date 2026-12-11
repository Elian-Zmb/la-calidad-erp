/**
 * <lc-kpi-card> - Tarjeta KPI nativa (Shadow DOM)
 * Atributos: titulo, valor, subtitulo, acento (burgundy|gold|success|danger)
 */
const template = document.createElement('template');
template.innerHTML = `
  <style>
    :host { display: block; height: 100%; }
    .card {
      background: var(--lc-card-bg, #ffffff);
      color: var(--lc-text, #0B1220);
      border: 1px solid var(--lc-border, #e8e1db);
      border-radius: 16px;
      padding: 1.25rem;
      box-shadow: 0 10px 28px rgba(15, 23, 42, 0.05);
      height: 100%;
      box-sizing: border-box;
      position: relative;
      overflow: hidden;
      font-family: "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif;
    }
    .card::before {
      content: '';
      position: absolute;
      top: 0; left: 0; right: 0;
      height: 4px;
      background: var(--accent, #6B1D2A);
    }
    .top { display:flex; align-items:flex-start; gap: .9rem; }
    .icon {
      width: 42px; height: 42px; border-radius: 12px;
      display: inline-flex; align-items:center; justify-content:center;
      background: var(--accent-soft, rgba(107,29,42,0.10));
      color: var(--accent, #6B1D2A);
      font-size: 1.1rem; flex: 0 0 auto;
    }
    .label {
      font-size: .75rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: .07em;
      color: var(--lc-muted, #6c7a89);
      margin: 0 0 .35rem 0;
      line-height: 1.2;
    }
    .value {
      font-size: 1.8rem;
      font-weight: 700;
      line-height: 1.1;
      color: var(--lc-text, #0B1220);
      margin: 0;
      word-break: break-word;
    }
    .subtitle {
      margin-top: .55rem;
      font-size: .82rem;
      color: var(--lc-muted, #6c7a89);
      line-height: 1.35;
      min-height: 1.1em;
    }
    :host([acento="gold"]) .card { --accent: #C9A24D; --accent-soft: rgba(201,162,77,0.14); }
    :host([acento="success"]) .card { --accent: #2f7d57; --accent-soft: rgba(47,125,87,0.12); }
    :host([acento="danger"]) .card { --accent: #b23a48; --accent-soft: rgba(178,58,72,0.12); }
    :host([acento="burgundy"]) .card, :host(:not([acento])) .card { --accent: #6B1D2A; --accent-soft: rgba(107,29,42,0.10); }
  </style>
  <article class="card" part="card">
    <div class="top">
      <div class="icon" part="icon"><slot name="icon">&#9632;</slot></div>
      <div class="meta">
        <p class="label" part="label"></p>
        <p class="value" part="value"></p>
      </div>
    </div>
    <div class="subtitle" part="subtitle"></div>
  </article>
`;

class LcKpiCard extends HTMLElement {
  static get observedAttributes() { return ['titulo', 'valor', 'subtitulo', 'acento']; }

  constructor() {
    super();
    this.attachShadow({ mode: 'open' });
    this.shadowRoot.appendChild(template.content.cloneNode(true));
  }

  connectedCallback() { this._render(); }
  attributeChangedCallback() { this._render(); }

  _render() {
    this.shadowRoot.querySelector('.label').textContent = this.getAttribute('titulo') || '';
    this.shadowRoot.querySelector('.value').textContent = this.getAttribute('valor') || '-';
    this.shadowRoot.querySelector('.subtitle').textContent = this.getAttribute('subtitulo') || '';
  }
}

if (!customElements.get('lc-kpi-card')) customElements.define('lc-kpi-card', LcKpiCard);
export { LcKpiCard };
