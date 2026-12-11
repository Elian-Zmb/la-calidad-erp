/**
 * <lc-ticket-preview> - Vista previa de comprobante tipo ticket térmico.
 * Lee datos desde window.LaCalidadStore.carrito o desde atributo JSON `datos`.
 * datos: { numero, fecha, cliente, sucursal, esConsumidorFinal, items:[{descripcion,cantidad,precioUnitario,subtotal}], total }
 */
const template = document.createElement('template');
template.innerHTML = `
  <style>
    :host { display:block; font-family: "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif; }
    .ticket {
      background: #fffdf9;
      color: #1a1a1a;
      border: 1px solid #e8dfd5;
      border-radius: 12px;
      padding: 1rem 1rem .9rem;
      max-width: 360px;
      box-shadow: 0 8px 20px rgba(15,23,42,.06);
      font-family: ui-monospace, "Cascadia Mono", "Consolas", monospace;
    }
    .center { text-align:center; }
    .brand { font-weight: 800; font-size: 1rem; letter-spacing: .04em; color: #6B1D2A; margin:0; }
    .sub { font-size: .72rem; color: #5a5a5a; margin:.15rem 0 0; }
    .hr { border-top: 1px dashed #cdbfae; margin: .7rem 0; }
    .meta { font-size: .74rem; line-height: 1.45; color: #333; }
    .meta strong { color:#111; }
    table { width:100%; border-collapse: collapse; font-size: .74rem; }
    th { text-align:left; color:#555; font-weight:700; padding: .2rem 0; border-bottom:1px solid #e7ddd1; }
    td { padding: .28rem 0; vertical-align: top; }
    td.qty, td.price, td.sub { text-align:right; white-space:nowrap; }
    td.desc { padding-right:.4rem; word-break: break-word; }
    .totals { margin-top: .5rem; font-size: .8rem; }
    .totals .row { display:flex; justify-content:space-between; margin: .2rem 0; }
    .totals .grand { font-weight: 800; font-size: .95rem; color: #6B1D2A; border-top: 1px dashed #cdbfae; padding-top: .45rem; margin-top: .35rem; }
    .warn {
      margin-top: .7rem;
      padding: .55rem .65rem;
      border-radius: 8px;
      background: rgba(178,58,72,.10);
      border: 1px solid rgba(178,58,72,.25);
      color: #8f2432;
      font-size: .72rem;
      line-height: 1.35;
      font-family: "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif;
      font-weight: 600;
    }
    .empty { font-size: .76rem; color: #6c6c6c; text-align:center; padding: .6rem 0; font-family: "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif; }
    .foot { margin-top: .7rem; font-size: .68rem; color:#666; text-align:center; }
  </style>
  <div class="ticket" part="ticket">
    <div class="center">
      <p class="brand">TERCENA LA CALIDAD</p>
      <p class="sub">Comprobante de venta</p>
    </div>
    <div class="hr"></div>
    <div class="meta">
      <div><strong>N°:</strong> <span data-field="numero">-</span></div>
      <div><strong>Fecha:</strong> <span data-field="fecha">-</span></div>
      <div><strong>Cliente:</strong> <span data-field="cliente">Consumidor final</span></div>
      <div><strong>Sucursal:</strong> <span data-field="sucursal">-</span></div>
    </div>
    <div class="hr"></div>
    <table>
      <thead><tr><th>Descripción</th><th style="text-align:right">Cant.</th><th style="text-align:right">P.U.</th><th style="text-align:right">Subt.</th></tr></thead>
      <tbody data-field="items"></tbody>
    </table>
    <div class="totals">
      <div class="row grand"><span>TOTAL</span><span data-field="total">$0.00</span></div>
    </div>
    <div data-field="warn"></div>
    <div class="foot">Gracias por su compra</div>
  </div>
`;

class LcTicketPreview extends HTMLElement {
  static get observedAttributes() { return ['datos']; }

  constructor() {
    super();
    this.attachShadow({ mode: 'open' });
    this.shadowRoot.appendChild(template.content.cloneNode(true));
    this._unsub = null;
  }

  connectedCallback() {
    this._render();
    const store = window.LaCalidadStore;
    if (store && !this.getAttribute('datos')) {
      this._unsub = store.subscribe('carrito', () => this._render());
    }
  }

  disconnectedCallback() { if (this._unsub) this._unsub(); }
  attributeChangedCallback() { this._render(); }

  _getData() {
    const raw = this.getAttribute('datos');
    if (raw) {
      try { return JSON.parse(raw); } catch { /* ignore */ }
    }
    const store = window.LaCalidadStore;
    if (store) {
      const c = store.carrito;
      return {
        numero: 'BORRADOR',
        fecha: new Date().toLocaleString('es-EC'),
        cliente: c.esConsumidorFinal ? 'Consumidor final' : 'Cliente',
        sucursal: store.contexto?.sucursalActiva || '-',
        esConsumidorFinal: c.esConsumidorFinal,
        items: c.items || [],
        total: c.total || 0,
        excedeLimiteConsumidorFinal: c.excedeLimiteConsumidorFinal
      };
    }
    return { numero: '-', fecha: '-', cliente: 'Consumidor final', sucursal: '-', items: [], total: 0, esConsumidorFinal: true };
  }

  _fmtMoney(v) { return '$' + (Number(v) || 0).toLocaleString('es-EC', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }
  _fmtQty(v) { return (Number(v) || 0).toLocaleString('es-EC', { minimumFractionDigits: 0, maximumFractionDigits: 3 }); }

  _render() {
    const d = this._getData();
    const root = this.shadowRoot;
    root.querySelector('[data-field="numero"]').textContent = d.numero || '-';
    root.querySelector('[data-field="fecha"]').textContent = d.fecha || '-';
    root.querySelector('[data-field="cliente"]').textContent = d.cliente || (d.esConsumidorFinal ? 'Consumidor final' : '-');
    root.querySelector('[data-field="sucursal"]').textContent = d.sucursal || '-';
    root.querySelector('[data-field="total"]').textContent = this._fmtMoney(d.total);

    const tbody = root.querySelector('[data-field="items"]');
    tbody.innerHTML = '';
    const items = Array.isArray(d.items) ? d.items : [];
    if (items.length === 0) {
      const tr = document.createElement('tr');
      tr.innerHTML = `<td colspan="4" class="empty">Sin ítems en el carrito</td>`;
      tbody.appendChild(tr);
    } else {
      for (const it of items) {
        const tr = document.createElement('tr');
        const desc = document.createElement('td'); desc.className = 'desc'; desc.textContent = it.descripcion || '';
        const qty = document.createElement('td'); qty.className = 'qty'; qty.textContent = this._fmtQty(it.cantidad);
        const pu = document.createElement('td'); pu.className = 'price'; pu.textContent = this._fmtMoney(it.precioUnitario);
        const sub = document.createElement('td'); sub.className = 'sub'; sub.textContent = this._fmtMoney(it.subtotal ?? ((Number(it.cantidad)||0)*(Number(it.precioUnitario)||0)));
        tr.append(desc, qty, pu, sub);
        tbody.appendChild(tr);
      }
    }

    const warn = root.querySelector('[data-field="warn"]');
    const excede = d.excedeLimiteConsumidorFinal ?? (!!d.esConsumidorFinal && (Number(d.total) || 0) > 50);
    warn.innerHTML = excede
      ? '<div class="warn">⚠ Consumidor final supera el límite de $50.00. Se requiere identificar al cliente (factura con datos).</div>'
      : '';
  }
}

if (!customElements.get('lc-ticket-preview')) customElements.define('lc-ticket-preview', LcTicketPreview);
export { LcTicketPreview };
