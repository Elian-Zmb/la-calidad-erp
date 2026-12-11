import { LitElement, html, css, nothing } from 'lit';

const money = (v) => '$' + (Number(v) || 0).toLocaleString('es-EC', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const num = (v) => { const n = Number(String(v ?? '').replace(',', '.')); return Number.isFinite(n) ? n : 0; };

export class LcPosIsland extends LitElement {
  static properties = {
    catalogUrl: { type: String, attribute: 'catalog-url' },
    postUrl: { type: String, attribute: 'post-url' },
    clientes: { state: true },
    productos: { state: true },
    filtro: { state: true },
    clienteId: { state: true },
    items: { state: true },
    loading: { state: true },
    error: { state: true },
    submitting: { state: true },
    serverErrors: { state: true }
  };

  static styles = css`
    :host { display:block; color: var(--lc-text, #1e293b); font-family: "Segoe UI Variable Text","Segoe UI",system-ui,sans-serif; }
    .wrap { display:block; }
    .card { background: var(--lc-card-bg,#fff); border:1px solid var(--lc-border,#e8e1db); border-radius:16px; box-shadow:0 10px 28px rgba(15,23,42,.05); overflow:hidden; }
    .hd { padding:1rem 1.1rem; border-bottom:1px solid var(--lc-border,#e8e1db); display:flex; justify-content:space-between; gap:1rem; align-items:center; flex-wrap:wrap; }
    .title { margin:0; font-size:1rem; font-weight:700; color:var(--lc-text,#0B1220); }
    .sub { margin:.2rem 0 0; color:var(--lc-muted,#6c7a89); font-size:.84rem; }
    .body { padding:1rem 1.1rem; }
    .grid { display:grid; grid-template-columns: 1fr 1fr; gap: .9rem; }
    @media (max-width: 900px){ .grid{ grid-template-columns:1fr; } }
    label { display:block; font-size:.8rem; font-weight:700; margin-bottom:.35rem; color:var(--lc-text,#243244); }
    input, select { width:100%; box-sizing:border-box; padding:.65rem .75rem; border-radius:10px; border:1px solid var(--lc-border,#d9d2cb); background:var(--lc-input-bg,#fff); color:var(--lc-text,#1e293b); font:inherit; }
    input:focus, select:focus { outline:2px solid rgba(201,162,77,.35); border-color:#C9A24D; }
    .muted { color:var(--lc-muted,#6c7a89); font-size:.8rem; }
    .row { display:flex; gap:.6rem; align-items:center; flex-wrap:wrap; }
    .btn { border:1px solid transparent; border-radius:10px; padding:.6rem .9rem; font-weight:700; cursor:pointer; font:inherit; font-size:.86rem; }
    .btn-primary { background:#6B1D2A; color:#fff; }
    .btn-primary:hover { background:#551522; }
    .btn-primary:disabled { opacity:.55; cursor:not-allowed; }
    .btn-outline { background:transparent; color:#6B1D2A; border-color:#6B1D2A; }
    .btn-outline:hover { background:rgba(107,29,42,.06); }
    .btn-ghost { background:transparent; border-color:var(--lc-border,#d9d2cb); color:var(--lc-text,#334155); }
    .btn-danger { background:transparent; border-color:#d7a3aa; color:#a12f3a; padding:.35rem .6rem; }
    .pill { display:inline-flex; align-items:center; gap:.35rem; padding:.25rem .6rem; border-radius:999px; font-size:.74rem; font-weight:700; }
    .pill.warn { background:rgba(201,162,77,.16); color:#8a5a00; }
    .pill.ok { background:rgba(47,125,87,.12); color:#1f6a45; }
    .catalog { max-height: 260px; overflow:auto; border:1px solid var(--lc-border,#e8e1db); border-radius:12px; }
    .cat-item { display:flex; justify-content:space-between; gap:.75rem; padding:.7rem .8rem; border-bottom:1px solid var(--lc-border,#efe8e2); align-items:center; }
    .cat-item:last-child { border-bottom:none; }
    .cat-name { font-weight:600; font-size:.86rem; }
    .cat-meta { font-size:.75rem; color:var(--lc-muted,#6c7a89); }
    .cat-right { display:flex; align-items:center; gap:.6rem; }
    table { width:100%; border-collapse:collapse; }
    th, td { padding:.65rem .5rem; border-bottom:1px solid var(--lc-border,#ece5df); vertical-align:middle; font-size:.84rem; }
    th { text-align:left; font-size:.74rem; text-transform:uppercase; letter-spacing:.05em; color:var(--lc-muted,#6c7a89); }
    td input { padding:.45rem .5rem; }
    .right { text-align:right; }
    .total-box { display:flex; justify-content:space-between; align-items:center; gap:1rem; margin-top:1rem; padding-top:1rem; border-top:1px solid var(--lc-border,#e8e1db); flex-wrap:wrap; }
    .total { font-size:1.25rem; font-weight:800; color:#6B1D2A; }
    .warn-box { margin-top:.8rem; padding:.75rem .9rem; border-radius:10px; background:rgba(178,58,72,.08); border:1px solid rgba(178,58,72,.25); color:#8f2432; font-size:.84rem; font-weight:600; }
    .err-box { margin-top:.8rem; padding:.75rem .9rem; border-radius:10px; background:rgba(178,58,72,.08); border:1px solid rgba(178,58,72,.25); color:#8f2432; font-size:.84rem; }
    .empty { padding:1rem; text-align:center; color:var(--lc-muted,#6c7a89); font-size:.86rem; }
    .section-title { font-size:.9rem; font-weight:700; margin:1rem 0 .6rem; color:var(--lc-text,#0B1220); }
  `;

  constructor() {
    super();
    this.catalogUrl = '/Ventas/CatalogoPosJson';
    this.postUrl = '/Ventas/Create';
    this.clientes = [];
    this.productos = [];
    this.filtro = '';
    this.clienteId = '';
    this.items = [];
    this.loading = true;
    this.error = '';
    this.submitting = false;
    this.serverErrors = [];
  }

  connectedCallback() {
    super.connectedCallback();
    this._load();
  }

  async _load() {
    this.loading = true;
    this.error = '';
    try {
      const res = await fetch(this.catalogUrl, { headers: { 'Accept': 'application/json' } });
      if (!res.ok) throw new Error('No se pudo cargar el catálogo POS.');
      const data = await res.json();
      this.productos = data.productos || [];
      this.clientes = data.clientes || [];
      const cf = this.clientes.find(c => c.esConsumidorFinal);
      if (cf) this.clienteId = String(cf.id);
      this._syncStore();
    } catch (e) {
      this.error = e.message || 'Error cargando catálogo.';
    } finally {
      this.loading = false;
    }
  }

  get cliente() { return this.clientes.find(c => String(c.id) === String(this.clienteId)); }
  get esMayorista() { const c = this.cliente; return c && (c.tipoCliente === 'Mayorista' || c.tipoClienteValor === 2); }
  get esConsumidorFinal() { const c = this.cliente; return !!c?.esConsumidorFinal; }
  get total() { return this.items.reduce((s, it) => s + (num(it.cantidad) * num(it.precioUnitario)), 0); }
  get excedeLimite() { return this.esConsumidorFinal && this.total > 50; }

  _syncStore() {
    const store = window.LaCalidadStore;
    if (!store) return;
    store.setConsumidorFinal(this.esConsumidorFinal);
    store.setCarrito(this.items.map(it => ({
      productoId: it.productoId,
      descripcion: it.descripcion,
      cantidad: num(it.cantidad),
      precioUnitario: num(it.precioUnitario),
      subtotal: num(it.cantidad) * num(it.precioUnitario)
    })), { esConsumidorFinal: this.esConsumidorFinal });
  }

  _setItems(items) {
    this.items = items;
    this._syncStore();
  }

  _onClienteChange(e) {
    this.clienteId = e.target.value;
    const mayorista = this.esMayorista;
    this._setItems(this.items.map(it => {
      if (!it.productoId) return it;
      const p = this.productos.find(x => x.id === it.productoId);
      if (!p) return it;
      const sugerido = mayorista ? p.precioMayorista : p.precioMinorista;
      const otro = mayorista ? p.precioMinorista : p.precioMayorista;
      if (num(it.precioUnitario) === 0 || num(it.precioUnitario) === num(otro)) {
        return { ...it, precioUnitario: sugerido };
      }
      return it;
    }));
    this._syncStore();
  }

  _addProducto(p) {
    const precio = this.esMayorista ? p.precioMayorista : p.precioMinorista;
    const existing = this.items.findIndex(x => x.productoId === p.id);
    if (existing >= 0) {
      const copy = [...this.items];
      copy[existing] = { ...copy[existing], cantidad: num(copy[existing].cantidad) + 1 };
      this._setItems(copy);
    } else {
      this._setItems([...this.items, { productoId: p.id, descripcion: p.descripcion, cantidad: 1, precioUnitario: precio, unidadMedida: p.unidadMedida, stockVenta: p.stockVenta }]);
    }
    window.LaCalidadStore?.notify('success', `Agregado: ${p.nombre}`);
  }

  _addServicio() {
    this._setItems([...this.items, { productoId: null, descripcion: '', cantidad: 1, precioUnitario: 0, unidadMedida: 'srv', stockVenta: null }]);
  }

  _updateItem(idx, field, value) {
    const copy = [...this.items];
    copy[idx] = { ...copy[idx], [field]: value };
    this._setItems(copy);
  }

  _removeItem(idx) {
    this._setItems(this.items.filter((_, i) => i !== idx));
  }

  _getAntiForgery() {
    return document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
  }

  async _submit() {
    this.serverErrors = [];
    if (!this.clienteId) { this.serverErrors = ['Seleccione un cliente.']; return; }
    if (this.items.length === 0) { this.serverErrors = ['Debe agregar al menos un ítem.']; return; }
    if (this.items.some(it => !it.productoId && !String(it.descripcion || '').trim())) {
      this.serverErrors = ['La descripción es obligatoria para los servicios externos.']; return;
    }
    if (this.items.some(it => num(it.cantidad) <= 0)) { this.serverErrors = ['La cantidad debe ser mayor a cero.']; return; }
    if (this.excedeLimite) {
      const msg = 'La venta supera $50.00 con Consumidor Final. Seleccione un cliente identificado.';
      this.serverErrors = [msg];
      window.LaCalidadStore?.notify('warning', msg);
      return;
    }

    this.submitting = true;
    try {
      const form = new URLSearchParams();
      form.set('__RequestVerificationToken', this._getAntiForgery());
      form.set('ClienteId', String(this.clienteId));
      const obs = this.renderRoot?.querySelector('#obs')?.value || '';
      form.set('Observaciones', obs);
      this.items.forEach((it, i) => {
        form.set(`Detalles[${i}].ProductoId`, it.productoId ? String(it.productoId) : '');
        form.set(`Detalles[${i}].DescripcionServicio`, it.descripcion || '');
        form.set(`Detalles[${i}].Cantidad`, String(num(it.cantidad)));
        form.set(`Detalles[${i}].PrecioUnitario`, String(num(it.precioUnitario)));
      });

      const res = await fetch(this.postUrl, {
        method: 'POST',
        headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'RequestVerificationToken': this._getAntiForgery() },
        body: form.toString(),
        redirect: 'follow'
      });

      if (res.redirected) {
        window.LaCalidadStore?.notify('success', 'Venta registrada correctamente.');
        window.location.href = res.url;
        return;
      }

      const htmlText = await res.text();
      const doc = new DOMParser().parseFromString(htmlText, 'text/html');
      const errs = [...doc.querySelectorAll('.validation-summary-errors li, .validation-summary-errors ul li, span.field-validation-error, .text-danger li')]
        .map(n => n.textContent.trim()).filter(Boolean);
      const uniq = [...new Set(errs)];
      this.serverErrors = uniq.length ? uniq : ['No se pudo registrar la venta. Revise los datos.'];
      window.LaCalidadStore?.notify('error', this.serverErrors[0]);
    } catch (e) {
      this.serverErrors = [e.message || 'Error de red al registrar la venta.'];
      window.LaCalidadStore?.notify('error', this.serverErrors[0]);
    } finally {
      this.submitting = false;
    }
  }

  render() {
    if (this.loading) return html`<div class="card"><div class="body">Cargando catálogo POS...</div></div>`;
    if (this.error) return html`<div class="card"><div class="body err-box">${this.error}</div></div>`;

    const filtro = this.filtro.toLowerCase().trim();
    const productosFiltrados = this.productos.filter(p => !filtro || (p.descripcion || '').toLowerCase().includes(filtro) || (p.codigo||'').toLowerCase().includes(filtro)).slice(0, 20);
    const c = this.cliente;

    return html`
      <div class="card">
        <div class="hd">
          <div>
            <h2 class="title">Caja / POS</h2>
            <p class="sub">Carrito reactivo sincronizado con la vista previa del ticket.</p>
          </div>
          <span class="pill ${this.esConsumidorFinal ? 'warn' : 'ok'}">${c ? (c.tipoCliente + (this.esConsumidorFinal ? ' (CF)' : '')) : 'Sin cliente'}</span>
        </div>
        <div class="body">
          <div class="grid">
            <div>
              <label>Cliente</label>
              <select .value=${this.clienteId} @change=${this._onClienteChange}>
                <option value="">Seleccione un cliente...</option>
                ${this.clientes.map(cl => html`<option value=${String(cl.id)} ?selected=${String(cl.id)===String(this.clienteId)}>${cl.identificacion} - ${cl.nombre} (${cl.tipoCliente})</option>`)}
              </select>
              <div class="muted" style="margin-top:.35rem;">${c ? html`Tipo: <strong>${c.tipoCliente}</strong>${c.esConsumidorFinal ? ' · Consumidor Final' : ''}` : 'Seleccione cliente para aplicar precio sugerido.'}</div>
            </div>
            <div>
              <label>Observaciones</label>
              <input id="obs" type="text" placeholder="Observaciones de la venta (opcional)" />
            </div>
          </div>

          <div class="section-title">Productos (bodega Venta)</div>
          <input type="text" placeholder="Buscar producto por código o nombre..." .value=${this.filtro} @input=${e => this.filtro = e.target.value} />
          <div class="catalog" style="margin-top:.6rem;">
            ${productosFiltrados.length === 0 ? html`<div class="empty">Sin productos para el filtro.</div>` :
              productosFiltrados.map(p => html`
                <div class="cat-item">
                  <div>
                    <div class="cat-name">${p.descripcion}</div>
                    <div class="cat-meta">Minorista ${money(p.precioMinorista)} · Mayorista ${money(p.precioMayorista)} · Stock: ${Number(p.stockVenta).toLocaleString('es-EC',{maximumFractionDigits:3})} ${p.unidadMedida}</div>
                  </div>
                  <div class="cat-right">
                    <lc-stock-badge cantidad=${p.stockVenta} minimo="0" unidad=${p.unidadMedida}></lc-stock-badge>
                    <button class="btn btn-outline" @click=${() => this._addProducto(p)} ?disabled=${Number(p.stockVenta) <= 0}>Agregar</button>
                  </div>
                </div>`)}
          </div>

          <div class="row" style="margin-top:1rem; justify-content:space-between;">
            <div class="section-title" style="margin:0;">Ítems del carrito</div>
            <button class="btn btn-ghost" @click=${this._addServicio}>+ Servicio externo</button>
          </div>

          <div style="overflow:auto; margin-top:.5rem;">
            <table>
              <thead><tr><th style="min-width:220px">Producto / Servicio</th><th>Cantidad</th><th>Precio unit.</th><th class="right">Subtotal</th><th></th></tr></thead>
              <tbody>
                ${this.items.length === 0 ? html`<tr><td colspan="5" class="empty">No hay ítems. Agrega productos o un servicio externo.</td></tr>` :
                  this.items.map((it, idx) => html`
                    <tr>
                      <td>
                        ${it.productoId ? html`<div style="font-weight:600">${it.descripcion}</div><div class="muted">${it.unidadMedida || ''}</div>` :
                          html`<input type="text" placeholder="Descripción del servicio externo" .value=${it.descripcion || ''} @input=${e => this._updateItem(idx,'descripcion',e.target.value)} />`}
                      </td>
                      <td style="max-width:110px"><input type="number" min="0.001" step="any" .value=${String(it.cantidad)} @input=${e => this._updateItem(idx,'cantidad',e.target.value)} /></td>
                      <td style="max-width:130px"><input type="number" min="0" step="any" .value=${String(it.precioUnitario)} @input=${e => this._updateItem(idx,'precioUnitario',e.target.value)} /></td>
                      <td class="right" style="font-weight:700">${money(num(it.cantidad)*num(it.precioUnitario))}</td>
                      <td class="right"><button class="btn btn-danger" @click=${() => this._removeItem(idx)}>Quitar</button></td>
                    </tr>`)}
              </tbody>
            </table>
          </div>

          ${this.excedeLimite ? html`<div class="warn-box">⚠ La venta supera $50.00 y el cliente es Consumidor Final. Debe seleccionar un cliente identificado para continuar.</div>` : nothing}
          ${this.serverErrors.length ? html`<div class="err-box">${this.serverErrors.map(e => html`<div>• ${e}</div>`)}</div>` : nothing}

          <div class="total-box">
            <div class="muted">${this.items.length} ítem(s)</div>
            <div class="row">
              <div class="total">Total: ${money(this.total)}</div>
              <button class="btn btn-primary" @click=${this._submit} ?disabled=${this.submitting || this.excedeLimite || this.items.length===0}>
                ${this.submitting ? 'Registrando...' : 'Registrar venta'}
              </button>
            </div>
          </div>
        </div>
      </div>
    `;
  }
}

if (!customElements.get('lc-pos-island')) customElements.define('lc-pos-island', LcPosIsland);
