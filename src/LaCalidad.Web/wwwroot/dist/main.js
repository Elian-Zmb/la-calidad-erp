const p="lc-theme";function f(r){return r==="dark"?"dark":"light"}function w(r){return r.reduce((t,e)=>t+(Number(e.cantidad)||0)*(Number(e.precioUnitario)||0),0)}class _ extends EventTarget{constructor(){var i,o;super();const t=typeof localStorage<"u"?localStorage.getItem(p):null,e=typeof document<"u"?(o=(i=document.documentElement)==null?void 0:i.dataset)==null?void 0:o.theme:null;this.theme=f(t||e||"light"),this.contexto={sucursalActiva:null,usuarioEmail:null,rol:null},this.carrito={items:[],esConsumidorFinal:!0,total:0,excedeLimiteConsumidorFinal:!1},this.notificaciones=[],this._nextNotifId=1}_emit(t,e={}){this.dispatchEvent(new CustomEvent(t,{detail:e})),this.dispatchEvent(new CustomEvent("change",{detail:{type:t,...e}}))}subscribe(t,e){const i=o=>e(o.detail);return this.addEventListener(t,i),()=>this.removeEventListener(t,i)}getState(){return{theme:this.theme,contexto:{...this.contexto},carrito:{...this.carrito,items:this.carrito.items.map(t=>({...t}))},notificaciones:this.notificaciones.map(t=>({...t}))}}initTheme(){var e,i;this.applyTheme(this.theme,{persist:!1,silent:!0});const t=(i=(e=document.documentElement)==null?void 0:e.dataset)==null?void 0:i.theme;t&&t!==this.theme?this.applyTheme(t,{persist:!0,silent:!1}):this._emit("theme",{theme:this.theme})}setTheme(t){this.applyTheme(f(t),{persist:!0,silent:!1})}toggleTheme(){return this.setTheme(this.theme==="dark"?"light":"dark"),this.theme}applyTheme(t,{persist:e=!0,silent:i=!1}={}){this.theme=f(t),typeof document<"u"&&(document.documentElement.dataset.theme=this.theme,document.documentElement.style.colorScheme=this.theme),e&&typeof localStorage<"u"&&localStorage.setItem(p,this.theme),this._syncThemeToggle(this.theme),i||this._emit("theme",{theme:this.theme})}_syncThemeToggle(t){const e=document.getElementById("themeToggle"),i=document.getElementById("themeToggleIcon"),o=document.getElementById("themeToggleText");if(!e)return;const s=t==="dark";e.setAttribute("aria-pressed",s?"true":"false"),i&&(i.textContent=s?"☀":"☾"),o&&(o.textContent=s?"Tema claro":"Tema oscuro")}setContexto(t={}){this.contexto={...this.contexto,...t},this._emit("contexto",{contexto:{...this.contexto}})}setSucursalActiva(t){this.setContexto({sucursalActiva:t})}_recalcCarrito(){const t=w(this.carrito.items);this.carrito.total=Math.round(t*100)/100,this.carrito.excedeLimiteConsumidorFinal=!!this.carrito.esConsumidorFinal&&this.carrito.total>50}_emitCarrito(){this._recalcCarrito(),this._emit("carrito",{carrito:this.getState().carrito})}setCarrito(t=[],{esConsumidorFinal:e}={}){this.carrito.items=(t||[]).map(i=>this._normalizeItem(i)),typeof e=="boolean"&&(this.carrito.esConsumidorFinal=e),this._emitCarrito()}_normalizeItem(t){const e=Number(t.cantidad)||0,i=Number(t.precioUnitario)||0;return{productoId:t.productoId??null,descripcion:t.descripcion??"",cantidad:e,precioUnitario:i,subtotal:Math.round(e*i*100)/100}}addItem(t){const e=this._normalizeItem(t),i=this.carrito.items.findIndex(o=>e.productoId!=null&&o.productoId===e.productoId&&o.descripcion===e.descripcion||e.productoId==null&&o.descripcion===e.descripcion&&o.precioUnitario===e.precioUnitario);if(i>=0){const o=this.carrito.items[i],s=this._normalizeItem({...o,cantidad:(Number(o.cantidad)||0)+e.cantidad});this.carrito.items[i]=s}else this.carrito.items.push(e);this._emitCarrito()}removeItem(t){t>=0&&t<this.carrito.items.length&&(this.carrito.items.splice(t,1),this._emitCarrito())}clearCarrito(){this.carrito.items=[],this._emitCarrito()}setConsumidorFinal(t){this.carrito.esConsumidorFinal=!!t,this._emitCarrito()}notify(t,e,{timeoutMs:i=4e3}={}){const o=["info","success","warning","error"],s={id:this._nextNotifId++,tipo:o.includes(t)?t:"info",mensaje:String(e??""),timeoutMs:i};return this.notificaciones.push(s),this._emit("notificaciones",{notificaciones:this.getState().notificaciones,added:s}),s.id}dismissNotification(t){const e=this.notificaciones.length;this.notificaciones=this.notificaciones.filter(i=>i.id!==t),this.notificaciones.length!==e&&this._emit("notificaciones",{notificaciones:this.getState().notificaciones,dismissedId:t})}clearNotifications(){this.notificaciones=[],this._emit("notificaciones",{notificaciones:[],cleared:!0})}}const l=new _;typeof window<"u"&&(window.LaCalidadStore=l);const x=document.createElement("template");x.innerHTML=`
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
`;class S extends HTMLElement{static get observedAttributes(){return["titulo","valor","subtitulo","acento"]}constructor(){super(),this.attachShadow({mode:"open"}),this.shadowRoot.appendChild(x.content.cloneNode(!0))}connectedCallback(){this._render()}attributeChangedCallback(){this._render()}_render(){this.shadowRoot.querySelector(".label").textContent=this.getAttribute("titulo")||"",this.shadowRoot.querySelector(".value").textContent=this.getAttribute("valor")||"-",this.shadowRoot.querySelector(".subtitle").textContent=this.getAttribute("subtitulo")||""}}customElements.get("lc-kpi-card")||customElements.define("lc-kpi-card",S);const y=document.createElement("template");y.innerHTML=`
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
`;class k extends HTMLElement{static get observedAttributes(){return["cantidad","minimo","unidad"]}constructor(){super(),this.attachShadow({mode:"open"}),this.shadowRoot.appendChild(y.content.cloneNode(!0))}connectedCallback(){this._render()}attributeChangedCallback(){this._render()}_toNumber(t){if(t==null||t==="")return 0;const e=Number(String(t).replace(",","."));return Number.isFinite(e)?e:0}_render(){const t=this._toNumber(this.getAttribute("cantidad")),e=this._toNumber(this.getAttribute("minimo")),i=(this.getAttribute("unidad")||"").trim(),o=this.shadowRoot.querySelector(".badge"),s=this.shadowRoot.querySelector(".text"),m=this.shadowRoot.querySelector(".detail");let a="ok",c="Óptimo";t<=0?(a="out",c="Agotado"):t<=e&&(a="low",c="Stock bajo"),o.className=`badge ${a}`,s.textContent=c;const n=t.toLocaleString("es-EC",{minimumFractionDigits:0,maximumFractionDigits:3}),d=e.toLocaleString("es-EC",{minimumFractionDigits:0,maximumFractionDigits:3});m.textContent=`Actual: ${n}${i?" "+i:""} · Mín: ${d}${i?" "+i:""}`}}customElements.get("lc-stock-badge")||customElements.define("lc-stock-badge",k);const C=document.createElement("template");C.innerHTML=`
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
`;const g={info:"ℹ",success:"✓",warning:"⚠",error:"!"};class E extends HTMLElement{constructor(){super(),this.attachShadow({mode:"open"}),this.shadowRoot.appendChild(C.content.cloneNode(!0)),this._unsub=null,this._timers=new Map,this._known=new Set}connectedCallback(){this._render([]);const t=window.LaCalidadStore;t&&(this._render(t.notificaciones||[]),(t.notificaciones||[]).forEach(e=>this._schedule(e)),this._known=new Set((t.notificaciones||[]).map(e=>e.id)),this._unsub=t.subscribe("notificaciones",e=>{const i=(e==null?void 0:e.notificaciones)||t.notificaciones||[];i.forEach(o=>{this._known.has(o.id)||(this._known.add(o.id),this._schedule(o))});for(const o of Array.from(this._timers.keys()))i.find(s=>s.id===o)||(clearTimeout(this._timers.get(o)),this._timers.delete(o));this._render(i)}))}disconnectedCallback(){this._unsub&&this._unsub();for(const t of this._timers.values())clearTimeout(t);this._timers.clear()}_schedule(t){if(!t||this._timers.has(t.id))return;const e=Number(t.timeoutMs??4e3);if(e>0){const i=setTimeout(()=>{var o;this._timers.delete(t.id),(o=window.LaCalidadStore)==null||o.dismissNotification(t.id)},e);this._timers.set(t.id,i)}}_render(t){const e=this.shadowRoot.querySelector(".stack");e.innerHTML="",(t||[]).forEach(i=>{const o=document.createElement("div");o.className=`toast ${i.tipo||"info"}`,o.innerHTML=`
        <span class="icon" aria-hidden="true">${g[i.tipo]||g.info}</span>
        <div class="msg"></div>
        <button class="close" type="button" aria-label="Cerrar notificación">×</button>
      `,o.querySelector(".msg").textContent=i.mensaje||"",o.querySelector(".close").addEventListener("click",()=>{var s;(s=window.LaCalidadStore)==null||s.dismissNotification(i.id)}),e.appendChild(o)})}}customElements.get("lc-toast-alert")||customElements.define("lc-toast-alert",E);const v=document.createElement("template");v.innerHTML=`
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
`;class T extends HTMLElement{static get observedAttributes(){return["datos"]}constructor(){super(),this.attachShadow({mode:"open"}),this.shadowRoot.appendChild(v.content.cloneNode(!0)),this._unsub=null}connectedCallback(){this._render();const t=window.LaCalidadStore;t&&!this.getAttribute("datos")&&(this._unsub=t.subscribe("carrito",()=>this._render()))}disconnectedCallback(){this._unsub&&this._unsub()}attributeChangedCallback(){this._render()}_getData(){var i;const t=this.getAttribute("datos");if(t)try{return JSON.parse(t)}catch{}const e=window.LaCalidadStore;if(e){const o=e.carrito;return{numero:"BORRADOR",fecha:new Date().toLocaleString("es-EC"),cliente:o.esConsumidorFinal?"Consumidor final":"Cliente",sucursal:((i=e.contexto)==null?void 0:i.sucursalActiva)||"-",esConsumidorFinal:o.esConsumidorFinal,items:o.items||[],total:o.total||0,excedeLimiteConsumidorFinal:o.excedeLimiteConsumidorFinal}}return{numero:"-",fecha:"-",cliente:"Consumidor final",sucursal:"-",items:[],total:0,esConsumidorFinal:!0}}_fmtMoney(t){return"$"+(Number(t)||0).toLocaleString("es-EC",{minimumFractionDigits:2,maximumFractionDigits:2})}_fmtQty(t){return(Number(t)||0).toLocaleString("es-EC",{minimumFractionDigits:0,maximumFractionDigits:3})}_render(){const t=this._getData(),e=this.shadowRoot;e.querySelector('[data-field="numero"]').textContent=t.numero||"-",e.querySelector('[data-field="fecha"]').textContent=t.fecha||"-",e.querySelector('[data-field="cliente"]').textContent=t.cliente||(t.esConsumidorFinal?"Consumidor final":"-"),e.querySelector('[data-field="sucursal"]').textContent=t.sucursal||"-",e.querySelector('[data-field="total"]').textContent=this._fmtMoney(t.total);const i=e.querySelector('[data-field="items"]');i.innerHTML="";const o=Array.isArray(t.items)?t.items:[];if(o.length===0){const a=document.createElement("tr");a.innerHTML='<td colspan="4" class="empty">Sin ítems en el carrito</td>',i.appendChild(a)}else for(const a of o){const c=document.createElement("tr"),n=document.createElement("td");n.className="desc",n.textContent=a.descripcion||"";const d=document.createElement("td");d.className="qty",d.textContent=this._fmtQty(a.cantidad);const u=document.createElement("td");u.className="price",u.textContent=this._fmtMoney(a.precioUnitario);const h=document.createElement("td");h.className="sub",h.textContent=this._fmtMoney(a.subtotal??(Number(a.cantidad)||0)*(Number(a.precioUnitario)||0)),c.append(n,d,u,h),i.appendChild(c)}const s=e.querySelector('[data-field="warn"]'),m=t.excedeLimiteConsumidorFinal??(!!t.esConsumidorFinal&&(Number(t.total)||0)>50);s.innerHTML=m?'<div class="warn">⚠ Consumidor final supera el límite de $50.00. Se requiere identificar al cliente (factura con datos).</div>':""}}customElements.get("lc-ticket-preview")||customElements.define("lc-ticket-preview",T);function b(){var s,m,a,c;l.initTheme();const r=document.getElementById("themeToggle");if(r&&!r.dataset.lcStoreBound){r.dataset.lcStoreBound="true";const n=r.cloneNode(!0);r.parentNode.replaceChild(n,r),n.addEventListener("click",()=>l.toggleTheme()),l._syncThemeToggle(l.theme)}const t=(s=document.querySelector('meta[name="lc-sucursal"]'))==null?void 0:s.content,e=(m=document.querySelector('meta[name="lc-usuario"]'))==null?void 0:m.content,i=(a=document.querySelector('meta[name="lc-rol"]'))==null?void 0:a.content;(t||e||i)&&l.setContexto({sucursalActiva:t||null,usuarioEmail:e||null,rol:i||null});const o=document.querySelector("[data-lc-flash]");if(o){const n=o.getAttribute("data-lc-flash")||"info",d=(c=o.textContent)==null?void 0:c.trim();d&&l.notify(n,d)}}document.readyState==="loading"?document.addEventListener("DOMContentLoaded",b):b();
