import { LitElement, html, css, nothing } from 'lit';

const num = (v) => { const n = Number(String(v ?? '').replace(',', '.')); return Number.isFinite(n) ? n : 0; };
const fmt = (v) => (Number(v) || 0).toLocaleString('es-EC', { minimumFractionDigits: 3, maximumFractionDigits: 3 });
const pct = (v) => (Number(v) || 0).toLocaleString('es-EC', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + '%';

export class LcDesposteIsland extends LitElement {
  static properties = {
    catalogUrl: { type: String, attribute: 'catalog-url' },
    postUrl: { type: String, attribute: 'post-url' },
    origenes: { state: true },
    destinos: { state: true },
    productoOrigenId: { state: true },
    pesoOrigen: { state: true },
    observaciones: { state: true },
    cortes: { state: true },
    loading: { state: true },
    error: { state: true },
    submitting: { state: true },
    serverErrors: { state: true }
  };

  static styles = css`
    :host { display:block; color:var(--lc-text,#1e293b); font-family:"Segoe UI Variable Text","Segoe UI",system-ui,sans-serif; }
    .card { background:var(--lc-card-bg,#fff); border:1px solid var(--lc-border,#e8e1db); border-radius:16px; box-shadow:0 10px 28px rgba(15,23,42,.05); overflow:hidden; }
    .hd { padding:1rem 1.1rem; border-bottom:1px solid var(--lc-border,#e8e1db); }
    .title { margin:0; font-size:1rem; font-weight:700; color:var(--lc-text,#0B1220); }
    .sub { margin:.2rem 0 0; color:var(--lc-muted,#6c7a89); font-size:.84rem; }
    .body { padding:1rem 1.1rem; }
    .grid { display:grid; grid-template-columns: 2fr 1fr 1fr; gap:.9rem; }
    @media (max-width: 980px){ .grid{ grid-template-columns:1fr; } }
    label { display:block; font-size:.8rem; font-weight:700; margin-bottom:.35rem; color:var(--lc-text,#243244); }
    input, select { width:100%; box-sizing:border-box; padding:.65rem .75rem; border-radius:10px; border:1px solid var(--lc-border,#d9d2cb); background:var(--lc-input-bg,#fff); color:var(--lc-text,#1e293b); font:inherit; }
    input:focus, select:focus { outline:2px solid rgba(201,162,77,.35); border-color:#C9A24D; }
    .muted { color:var(--lc-muted,#6c7a89); font-size:.8rem; }
    .btn { border:1px solid transparent; border-radius:10px; padding:.6rem .9rem; font-weight:700; cursor:pointer; font:inherit; font-size:.86rem; }
    .btn-primary { background:#6B1D2A; color:#fff; } .btn-primary:hover{ background:#551522; }
    .btn-primary:disabled { opacity:.55; cursor:not-allowed; }
    .btn-ghost { background:transparent; border:1px solid var(--lc-border,#d9d2cb); color:var(--lc-text,#334155); }
    .btn-danger { background:transparent; border:1px solid #d7a3aa; color:#a12f3a; padding:.35rem .6rem; border-radius:10px; cursor:pointer; }
    table { width:100%; border-collapse:collapse; }
    th, td { padding:.65rem .5rem; border-bottom:1px solid var(--lc-border,#ece5df); vertical-align:middle; font-size:.84rem; }
    th { text-align:left; font-size:.74rem; text-transform:uppercase; letter-spacing:.05em; color:var(--lc-muted,#6c7a89); }
    .metrics { display:grid; grid-template-columns: repeat(4, minmax(0,1fr)); gap:.75rem; margin-top:1rem; }
    @media (max-width: 980px){ .metrics{ grid-template-columns:repeat(2,minmax(0,1fr)); } }
    .metric { background:var(--lc-surface,#f8f5f2); border:1px solid var(--lc-border,#e8e1db); border-radius:12px; padding:.8rem .9rem; }
    .metric .k { font-size:.72rem; color:var(--lc-muted,#6c7a89); text-transform:uppercase; font-weight:700; letter-spacing:.05em; }
    .metric .v { font-size:1.2rem; font-weight:800; margin-top:.25rem; color:var(--lc-text,#0B1220); }
    .metric.warn .v { color:#a86a00; }
    .metric.danger .v { color:#b23a48; }
    .metric.good .v { color:#2f7d57; }
    .warn-box { margin-top:.8rem; padding:.75rem .9rem; border-radius:10px; background:rgba(201,162,77,.12); border:1px solid rgba(201,162,77,.35); color:#8a5a00; font-size:.84rem; font-weight:600; }
    .err-box { margin-top:.8rem; padding:.75rem .9rem; border-radius:10px; background:rgba(178,58,72,.08); border:1px solid rgba(178,58,72,.25); color:#8f2432; font-size:.84rem; }
    .row { display:flex; gap:.6rem; align-items:center; flex-wrap:wrap; justify-content:space-between; margin-top:1rem; }
    .empty { padding:1rem; text-align:center; color:var(--lc-muted,#6c7a89); font-size:.86rem; }
  `;

  constructor() {
    super();
    this.catalogUrl = '/Despostes/CatalogoDesposteJson';
    this.postUrl = '/Despostes/Create';
    this.origenes = [];
    this.destinos = [];
    this.productoOrigenId = '';
    this.pesoOrigen = '';
    this.observaciones = '';
    this.cortes = [{ productoDestinoId: '', tipoBodegaDestino: 'Venta', pesoObtenido: '' }];
    this.loading = true;
    this.error = '';
    this.submitting = false;
    this.serverErrors = [];
  }

  connectedCallback() { super.connectedCallback(); this._load(); }

  async _load() {
    this.loading = true; this.error = '';
    try {
      const res = await fetch(this.catalogUrl, { headers: { 'Accept': 'application/json' } });
      if (!res.ok) throw new Error('No se pudo cargar el catálogo de desposte.');
      const data = await res.json();
      this.origenes = data.origenes || [];
      this.destinos = data.destinos || [];
      if (this.origenes.length === 1) this.productoOrigenId = String(this.origenes[0].id);
    } catch (e) { this.error = e.message || 'Error cargando catálogo.'; }
    finally { this.loading = false; }
  }

  get origen() { return this.origenes.find(p => String(p.id) === String(this.productoOrigenId)); }
  get stockOrigen() { return num(this.origen?.stockPorTratar); }
  get pesoOrigenNum() { return num(this.pesoOrigen); }
  get totalObtenido() { return this.cortes.reduce((s, c) => s + num(c.pesoObtenido), 0); }
  get merma() { return this.pesoOrigenNum - this.totalObtenido; }
  get pctMerma() { return this.pesoOrigenNum > 0 ? (this.merma / this.pesoOrigenNum) * 100 : 0; }
  get pctRendimiento() { return this.pesoOrigenNum > 0 ? (this.totalObtenido / this.pesoOrigenNum) * 100 : 0; }
  get excedeOrigen() { return this.totalObtenido > this.pesoOrigenNum && this.pesoOrigenNum > 0; }
  get mermaAlta() { return this.pesoOrigenNum > 0 && this.merma >= 0 && this.pctMerma > 15; }
  get pesoInsuficiente() { return this.pesoOrigenNum > 0 && this.pesoOrigenNum > this.stockOrigen; }

  _addCorte() { this.cortes = [...this.cortes, { productoDestinoId: '', tipoBodegaDestino: 'Venta', pesoObtenido: '' }]; }
  _removeCorte(idx) { this.cortes = this.cortes.filter((_, i) => i !== idx); if (this.cortes.length === 0) this._addCorte(); }
  _setCorte(idx, field, value) { const copy = [...this.cortes]; copy[idx] = { ...copy[idx], [field]: value }; this.cortes = copy; }

  _getAntiForgery() { return document.querySelector('input[name="__RequestVerificationToken"]')?.value || ''; }

  async _submit() {
    this.serverErrors = [];
    if (!this.productoOrigenId) this.serverErrors.push('Seleccione el producto origen.');
    if (this.pesoOrigenNum <= 0) this.serverErrors.push('El peso origen debe ser mayor a cero.');
    if (this.pesoInsuficiente) this.serverErrors.push(`Stock insuficiente en PorTratar. Disponible: ${fmt(this.stockOrigen)}.`);
    const cortesValidos = this.cortes.filter(c => c.productoDestinoId && num(c.pesoObtenido) > 0);
    if (cortesValidos.length === 0) this.serverErrors.push('Debe agregar al menos un corte con producto y peso obtenido.');
    if (this.excedeOrigen) this.serverErrors.push('La suma de cortes supera el peso origen.');
    if (this.merma < 0) this.serverErrors.push('La merma no puede ser negativa.');
    if (this.serverErrors.length) { window.LaCalidadStore?.notify('warning', this.serverErrors[0]); return; }

    this.submitting = true;
    try {
      const form = new URLSearchParams();
      form.set('__RequestVerificationToken', this._getAntiForgery());
      form.set('ProductoOrigenId', String(this.productoOrigenId));
      form.set('PesoOrigen', String(this.pesoOrigenNum));
      form.set('Observaciones', this.observaciones || '');
      cortesValidos.forEach((c, i) => {
        form.set(`Detalles[${i}].ProductoDestinoId`, String(c.productoDestinoId));
        form.set(`Detalles[${i}].TipoBodegaDestino`, c.tipoBodegaDestino);
        form.set(`Detalles[${i}].PesoObtenido`, String(num(c.pesoObtenido)));
      });

      const res = await fetch(this.postUrl, {
        method: 'POST',
        headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'RequestVerificationToken': this._getAntiForgery() },
        body: form.toString(),
        redirect: 'follow'
      });

      if (res.redirected) {
        window.LaCalidadStore?.notify('success', `Desposte registrado. Merma: ${fmt(this.merma)} (${pct(this.pctMerma)}).`);
        if (this.mermaAlta) window.LaCalidadStore?.notify('warning', `Merma alta detectada: ${pct(this.pctMerma)} (umbral 15%).`);
        window.location.href = res.url;
        return;
      }

      const htmlText = await res.text();
      const doc = new DOMParser().parseFromString(htmlText, 'text/html');
      const errs = [...doc.querySelectorAll('.validation-summary-errors li, .validation-summary-errors ul li, span.field-validation-error, .text-danger li')]
        .map(n => n.textContent.trim()).filter(Boolean);
      const uniq = [...new Set(errs)];
      this.serverErrors = uniq.length ? uniq : ['No se pudo registrar el desposte. Revise los datos.'];
      window.LaCalidadStore?.notify('error', this.serverErrors[0]);
    } catch (e) {
      this.serverErrors = [e.message || 'Error de red al registrar el desposte.'];
      window.LaCalidadStore?.notify('error', this.serverErrors[0]);
    } finally { this.submitting = false; }
  }

  render() {
    if (this.loading) return html`<div class="card"><div class="body">Cargando catálogo de desposte...</div></div>`;
    if (this.error) return html`<div class="card"><div class="body err-box">${this.error}</div></div>`;

    const origen = this.origen;
    return html`
      <div class="card">
        <div class="hd">
          <h2 class="title">Calculadora de desposte</h2>
          <p class="sub">Descuenta origen en PorTratar y registra cortes en Venta/Producción. Merma y rendimiento en tiempo real.</p>
        </div>
        <div class="body">
          <div class="grid">
            <div>
              <label>Producto origen (bodega PorTratar)</label>
              <select .value=${this.productoOrigenId} @change=${e => this.productoOrigenId = e.target.value}>
                <option value="">Seleccione...</option>
                ${this.origenes.map(p => html`<option value=${String(p.id)} ?selected=${String(p.id)===String(this.productoOrigenId)}>${p.descripcion} (Stock: ${fmt(p.stockPorTratar)})</option>`)}
              </select>
              <div class="muted" style="margin-top:.35rem;">${origen ? html`Stock disponible: <strong>${fmt(this.stockOrigen)} ${origen.unidadMedida}</strong>` : 'Seleccione un producto origen.'}</div>
            </div>
            <div>
              <label>Peso origen</label>
              <input type="number" min="0.001" step="0.001" .value=${this.pesoOrigen} @input=${e => this.pesoOrigen = e.target.value} placeholder="0.000" />
              ${this.pesoInsuficiente ? html`<div class="muted" style="color:#b23a48;margin-top:.35rem;">Supera el stock disponible.</div>` : nothing}
            </div>
            <div>
              <label>Observaciones</label>
              <input type="text" .value=${this.observaciones} @input=${e => this.observaciones = e.target.value} placeholder="Opcional" />
            </div>
          </div>

          <div class="row">
            <div style="font-weight:700;">Cortes / salidas</div>
            <button class="btn btn-ghost" @click=${this._addCorte}>+ Agregar corte</button>
          </div>

          <div style="overflow:auto; margin-top:.6rem;">
            <table>
              <thead><tr><th style="min-width:260px">Producto destino</th><th>Bodega destino</th><th>Peso obtenido</th><th></th></tr></thead>
              <tbody>
                ${this.cortes.map((c, idx) => html`
                  <tr>
                    <td>
                      <select .value=${String(c.productoDestinoId)} @change=${e => this._setCorte(idx,'productoDestinoId',e.target.value)}>
                        <option value="">Seleccione...</option>
                        ${this.destinos.map(p => html`<option value=${String(p.id)} ?selected=${String(p.id)===String(c.productoDestinoId)}>${p.descripcion}</option>`)}
                      </select>
                    </td>
                    <td>
                      <select .value=${c.tipoBodegaDestino} @change=${e => this._setCorte(idx,'tipoBodegaDestino',e.target.value)}>
                        <option value="Venta" ?selected=${c.tipoBodegaDestino==='Venta'}>Venta</option>
                        <option value="Produccion" ?selected=${c.tipoBodegaDestino==='Produccion'}>Produccion</option>
                      </select>
                    </td>
                    <td style="max-width:160px"><input type="number" min="0.001" step="0.001" .value=${String(c.pesoObtenido)} @input=${e => this._setCorte(idx,'pesoObtenido',e.target.value)} /></td>
                    <td style="text-align:right"><button class="btn-danger" @click=${() => this._removeCorte(idx)}>Quitar</button></td>
                  </tr>`)}
              </tbody>
            </table>
          </div>

          <div class="metrics">
            <div class="metric ${this.excedeOrigen ? 'danger' : ''}"><div class="k">Total obtenido</div><div class="v">${fmt(this.totalObtenido)}</div></div>
            <div class="metric ${this.merma < 0 ? 'danger' : (this.mermaAlta ? 'warn' : '')}"><div class="k">Merma (peso)</div><div class="v">${fmt(this.merma)}</div></div>
            <div class="metric good"><div class="k">% Rendimiento</div><div class="v">${pct(this.pctRendimiento)}</div></div>
            <div class="metric ${this.mermaAlta ? 'danger' : (this.pctMerma > 0 ? 'warn' : '')}"><div class="k">% Merma</div><div class="v">${pct(this.pctMerma)}</div></div>
          </div>

          ${this.mermaAlta ? html`<div class="warn-box">⚠ Merma alta: ${pct(this.pctMerma)} (umbral 15%). Se registrará alerta operativa al guardar.</div>` : nothing}
          ${this.excedeOrigen ? html`<div class="err-box">Los cortes superan el peso origen. Ajuste los pesos antes de continuar.</div>` : nothing}
          ${this.serverErrors.length ? html`<div class="err-box">${this.serverErrors.map(e => html`<div>• ${e}</div>`)}</div>` : nothing}

          <div class="row">
            <a href="/Despostes" class="muted" style="text-decoration:none;">← Volver a despostes</a>
            <button class="btn btn-primary" @click=${this._submit} ?disabled=${this.submitting || this.excedeOrigen || this.pesoInsuficiente || this.pesoOrigenNum<=0}>
              ${this.submitting ? 'Registrando...' : 'Registrar desposte'}
            </button>
          </div>
        </div>
      </div>
    `;
  }
}

if (!customElements.get('lc-desposte-island')) customElements.define('lc-desposte-island', LcDesposteIsland);
