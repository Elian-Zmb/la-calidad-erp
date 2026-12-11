var kt=Object.defineProperty;var Tt=(s,t,e)=>t in s?kt(s,t,{enumerable:!0,configurable:!0,writable:!0,value:e}):s[t]=e;var I=(s,t,e)=>Tt(s,typeof t!="symbol"?t+"":t,e);const it="lc-theme";function j(s){return s==="dark"?"dark":"light"}function It(s){return s.reduce((t,e)=>t+(Number(e.cantidad)||0)*(Number(e.precioUnitario)||0),0)}class Ot extends EventTarget{constructor(){var r,i;super();const t=typeof localStorage<"u"?localStorage.getItem(it):null,e=typeof document<"u"?(i=(r=document.documentElement)==null?void 0:r.dataset)==null?void 0:i.theme:null;this.theme=j(t||e||"light"),this.contexto={sucursalActiva:null,usuarioEmail:null,rol:null},this.carrito={items:[],esConsumidorFinal:!0,total:0,excedeLimiteConsumidorFinal:!1},this.notificaciones=[],this._nextNotifId=1}_emit(t,e={}){this.dispatchEvent(new CustomEvent(t,{detail:e})),this.dispatchEvent(new CustomEvent("change",{detail:{type:t,...e}}))}subscribe(t,e){const r=i=>e(i.detail);return this.addEventListener(t,r),()=>this.removeEventListener(t,r)}getState(){return{theme:this.theme,contexto:{...this.contexto},carrito:{...this.carrito,items:this.carrito.items.map(t=>({...t}))},notificaciones:this.notificaciones.map(t=>({...t}))}}initTheme(){var e,r;this.applyTheme(this.theme,{persist:!1,silent:!0});const t=(r=(e=document.documentElement)==null?void 0:e.dataset)==null?void 0:r.theme;t&&t!==this.theme?this.applyTheme(t,{persist:!0,silent:!1}):this._emit("theme",{theme:this.theme})}setTheme(t){this.applyTheme(j(t),{persist:!0,silent:!1})}toggleTheme(){return this.setTheme(this.theme==="dark"?"light":"dark"),this.theme}applyTheme(t,{persist:e=!0,silent:r=!1}={}){this.theme=j(t),typeof document<"u"&&(document.documentElement.dataset.theme=this.theme,document.documentElement.style.colorScheme=this.theme),e&&typeof localStorage<"u"&&localStorage.setItem(it,this.theme),this._syncThemeToggle(this.theme),r||this._emit("theme",{theme:this.theme})}_syncThemeToggle(t){const e=document.getElementById("themeToggle"),r=document.getElementById("themeToggleIcon"),i=document.getElementById("themeToggleText");if(!e)return;const o=t==="dark";e.setAttribute("aria-pressed",o?"true":"false"),r&&(r.textContent=o?"☀":"☾"),i&&(i.textContent=o?"Tema claro":"Tema oscuro")}setContexto(t={}){this.contexto={...this.contexto,...t},this._emit("contexto",{contexto:{...this.contexto}})}setSucursalActiva(t){this.setContexto({sucursalActiva:t})}_recalcCarrito(){const t=It(this.carrito.items);this.carrito.total=Math.round(t*100)/100,this.carrito.excedeLimiteConsumidorFinal=!!this.carrito.esConsumidorFinal&&this.carrito.total>50}_emitCarrito(){this._recalcCarrito(),this._emit("carrito",{carrito:this.getState().carrito})}setCarrito(t=[],{esConsumidorFinal:e}={}){this.carrito.items=(t||[]).map(r=>this._normalizeItem(r)),typeof e=="boolean"&&(this.carrito.esConsumidorFinal=e),this._emitCarrito()}_normalizeItem(t){const e=Number(t.cantidad)||0,r=Number(t.precioUnitario)||0;return{productoId:t.productoId??null,descripcion:t.descripcion??"",cantidad:e,precioUnitario:r,subtotal:Math.round(e*r*100)/100}}addItem(t){const e=this._normalizeItem(t),r=this.carrito.items.findIndex(i=>e.productoId!=null&&i.productoId===e.productoId&&i.descripcion===e.descripcion||e.productoId==null&&i.descripcion===e.descripcion&&i.precioUnitario===e.precioUnitario);if(r>=0){const i=this.carrito.items[r],o=this._normalizeItem({...i,cantidad:(Number(i.cantidad)||0)+e.cantidad});this.carrito.items[r]=o}else this.carrito.items.push(e);this._emitCarrito()}removeItem(t){t>=0&&t<this.carrito.items.length&&(this.carrito.items.splice(t,1),this._emitCarrito())}clearCarrito(){this.carrito.items=[],this._emitCarrito()}setConsumidorFinal(t){this.carrito.esConsumidorFinal=!!t,this._emitCarrito()}notify(t,e,{timeoutMs:r=4e3}={}){const i=["info","success","warning","error"],o={id:this._nextNotifId++,tipo:i.includes(t)?t:"info",mensaje:String(e??""),timeoutMs:r};return this.notificaciones.push(o),this._emit("notificaciones",{notificaciones:this.getState().notificaciones,added:o}),o.id}dismissNotification(t){const e=this.notificaciones.length;this.notificaciones=this.notificaciones.filter(r=>r.id!==t),this.notificaciones.length!==e&&this._emit("notificaciones",{notificaciones:this.getState().notificaciones,dismissedId:t})}clearNotifications(){this.notificaciones=[],this._emit("notificaciones",{notificaciones:[],cleared:!0})}}const _=new Ot;typeof window<"u"&&(window.LaCalidadStore=_);const bt=document.createElement("template");bt.innerHTML=`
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
`;class Nt extends HTMLElement{static get observedAttributes(){return["titulo","valor","subtitulo","acento"]}constructor(){super(),this.attachShadow({mode:"open"}),this.shadowRoot.appendChild(bt.content.cloneNode(!0))}connectedCallback(){this._render()}attributeChangedCallback(){this._render()}_render(){this.shadowRoot.querySelector(".label").textContent=this.getAttribute("titulo")||"",this.shadowRoot.querySelector(".value").textContent=this.getAttribute("valor")||"-",this.shadowRoot.querySelector(".subtitle").textContent=this.getAttribute("subtitulo")||""}}customElements.get("lc-kpi-card")||customElements.define("lc-kpi-card",Nt);const vt=document.createElement("template");vt.innerHTML=`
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
`;class Mt extends HTMLElement{static get observedAttributes(){return["cantidad","minimo","unidad"]}constructor(){super(),this.attachShadow({mode:"open"}),this.shadowRoot.appendChild(vt.content.cloneNode(!0))}connectedCallback(){this._render()}attributeChangedCallback(){this._render()}_toNumber(t){if(t==null||t==="")return 0;const e=Number(String(t).replace(",","."));return Number.isFinite(e)?e:0}_render(){const t=this._toNumber(this.getAttribute("cantidad")),e=this._toNumber(this.getAttribute("minimo")),r=(this.getAttribute("unidad")||"").trim(),i=this.shadowRoot.querySelector(".badge"),o=this.shadowRoot.querySelector(".text"),n=this.shadowRoot.querySelector(".detail");let a="ok",c="Óptimo";t<=0?(a="out",c="Agotado"):t<=e&&(a="low",c="Stock bajo"),i.className=`badge ${a}`,o.textContent=c;const d=t.toLocaleString("es-EC",{minimumFractionDigits:0,maximumFractionDigits:3}),h=e.toLocaleString("es-EC",{minimumFractionDigits:0,maximumFractionDigits:3});n.textContent=`Actual: ${d}${r?" "+r:""} · Mín: ${h}${r?" "+r:""}`}}customElements.get("lc-stock-badge")||customElements.define("lc-stock-badge",Mt);const yt=document.createElement("template");yt.innerHTML=`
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
`;const rt={info:"ℹ",success:"✓",warning:"⚠",error:"!"};class Ut extends HTMLElement{constructor(){super(),this.attachShadow({mode:"open"}),this.shadowRoot.appendChild(yt.content.cloneNode(!0)),this._unsub=null,this._timers=new Map,this._known=new Set}connectedCallback(){this._render([]);const t=window.LaCalidadStore;t&&(this._render(t.notificaciones||[]),(t.notificaciones||[]).forEach(e=>this._schedule(e)),this._known=new Set((t.notificaciones||[]).map(e=>e.id)),this._unsub=t.subscribe("notificaciones",e=>{const r=(e==null?void 0:e.notificaciones)||t.notificaciones||[];r.forEach(i=>{this._known.has(i.id)||(this._known.add(i.id),this._schedule(i))});for(const i of Array.from(this._timers.keys()))r.find(o=>o.id===i)||(clearTimeout(this._timers.get(i)),this._timers.delete(i));this._render(r)}))}disconnectedCallback(){this._unsub&&this._unsub();for(const t of this._timers.values())clearTimeout(t);this._timers.clear()}_schedule(t){if(!t||this._timers.has(t.id))return;const e=Number(t.timeoutMs??4e3);if(e>0){const r=setTimeout(()=>{var i;this._timers.delete(t.id),(i=window.LaCalidadStore)==null||i.dismissNotification(t.id)},e);this._timers.set(t.id,r)}}_render(t){const e=this.shadowRoot.querySelector(".stack");e.innerHTML="",(t||[]).forEach(r=>{const i=document.createElement("div");i.className=`toast ${r.tipo||"info"}`,i.innerHTML=`
        <span class="icon" aria-hidden="true">${rt[r.tipo]||rt.info}</span>
        <div class="msg"></div>
        <button class="close" type="button" aria-label="Cerrar notificación">×</button>
      `,i.querySelector(".msg").textContent=r.mensaje||"",i.querySelector(".close").addEventListener("click",()=>{var o;(o=window.LaCalidadStore)==null||o.dismissNotification(r.id)}),e.appendChild(i)})}}customElements.get("lc-toast-alert")||customElements.define("lc-toast-alert",Ut);const $t=document.createElement("template");$t.innerHTML=`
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
`;class Dt extends HTMLElement{static get observedAttributes(){return["datos"]}constructor(){super(),this.attachShadow({mode:"open"}),this.shadowRoot.appendChild($t.content.cloneNode(!0)),this._unsub=null}connectedCallback(){this._render();const t=window.LaCalidadStore;t&&!this.getAttribute("datos")&&(this._unsub=t.subscribe("carrito",()=>this._render()))}disconnectedCallback(){this._unsub&&this._unsub()}attributeChangedCallback(){this._render()}_getData(){var r;const t=this.getAttribute("datos");if(t)try{return JSON.parse(t)}catch{}const e=window.LaCalidadStore;if(e){const i=e.carrito;return{numero:"BORRADOR",fecha:new Date().toLocaleString("es-EC"),cliente:i.esConsumidorFinal?"Consumidor final":"Cliente",sucursal:((r=e.contexto)==null?void 0:r.sucursalActiva)||"-",esConsumidorFinal:i.esConsumidorFinal,items:i.items||[],total:i.total||0,excedeLimiteConsumidorFinal:i.excedeLimiteConsumidorFinal}}return{numero:"-",fecha:"-",cliente:"Consumidor final",sucursal:"-",items:[],total:0,esConsumidorFinal:!0}}_fmtMoney(t){return"$"+(Number(t)||0).toLocaleString("es-EC",{minimumFractionDigits:2,maximumFractionDigits:2})}_fmtQty(t){return(Number(t)||0).toLocaleString("es-EC",{minimumFractionDigits:0,maximumFractionDigits:3})}_render(){const t=this._getData(),e=this.shadowRoot;e.querySelector('[data-field="numero"]').textContent=t.numero||"-",e.querySelector('[data-field="fecha"]').textContent=t.fecha||"-",e.querySelector('[data-field="cliente"]').textContent=t.cliente||(t.esConsumidorFinal?"Consumidor final":"-"),e.querySelector('[data-field="sucursal"]').textContent=t.sucursal||"-",e.querySelector('[data-field="total"]').textContent=this._fmtMoney(t.total);const r=e.querySelector('[data-field="items"]');r.innerHTML="";const i=Array.isArray(t.items)?t.items:[];if(i.length===0){const a=document.createElement("tr");a.innerHTML='<td colspan="4" class="empty">Sin ítems en el carrito</td>',r.appendChild(a)}else for(const a of i){const c=document.createElement("tr"),d=document.createElement("td");d.className="desc",d.textContent=a.descripcion||"";const h=document.createElement("td");h.className="qty",h.textContent=this._fmtQty(a.cantidad);const l=document.createElement("td");l.className="price",l.textContent=this._fmtMoney(a.precioUnitario);const p=document.createElement("td");p.className="sub",p.textContent=this._fmtMoney(a.subtotal??(Number(a.cantidad)||0)*(Number(a.precioUnitario)||0)),c.append(d,h,l,p),r.appendChild(c)}const o=e.querySelector('[data-field="warn"]'),n=t.excedeLimiteConsumidorFinal??(!!t.esConsumidorFinal&&(Number(t.total)||0)>50);o.innerHTML=n?'<div class="warn">⚠ Consumidor final supera el límite de $50.00. Se requiere identificar al cliente (factura con datos).</div>':""}}customElements.get("lc-ticket-preview")||customElements.define("lc-ticket-preview",Dt);/**
 * @license
 * Copyright 2019 Google LLC
 * SPDX-License-Identifier: BSD-3-Clause
 */const B=globalThis,X=B.ShadowRoot&&(B.ShadyCSS===void 0||B.ShadyCSS.nativeShadow)&&"adoptedStyleSheets"in Document.prototype&&"replace"in CSSStyleSheet.prototype,tt=Symbol(),st=new WeakMap;let _t=class{constructor(t,e,r){if(this._$cssResult$=!0,r!==tt)throw Error("CSSResult is not constructable. Use `unsafeCSS` or `css` instead.");this.cssText=t,this.t=e}get styleSheet(){let t=this.o;const e=this.t;if(X&&t===void 0){const r=e!==void 0&&e.length===1;r&&(t=st.get(e)),t===void 0&&((this.o=t=new CSSStyleSheet).replaceSync(this.cssText),r&&st.set(e,t))}return t}toString(){return this.cssText}};const Lt=s=>new _t(typeof s=="string"?s:s+"",void 0,tt),xt=(s,...t)=>{const e=s.length===1?s[0]:t.reduce((r,i,o)=>r+(n=>{if(n._$cssResult$===!0)return n.cssText;if(typeof n=="number")return n;throw Error("Value passed to 'css' function must be a 'css' function result: "+n+". Use 'unsafeCSS' to pass non-literal values, but take care to ensure page security.")})(i)+s[o+1],s[0]);return new _t(e,s,tt)},Pt=(s,t)=>{if(X)s.adoptedStyleSheets=t.map(e=>e instanceof CSSStyleSheet?e:e.styleSheet);else for(const e of t){const r=document.createElement("style"),i=B.litNonce;i!==void 0&&r.setAttribute("nonce",i),r.textContent=e.cssText,s.appendChild(r)}},ot=X?s=>s:s=>s instanceof CSSStyleSheet?(t=>{let e="";for(const r of t.cssRules)e+=r.cssText;return Lt(e)})(s):s;/**
 * @license
 * Copyright 2017 Google LLC
 * SPDX-License-Identifier: BSD-3-Clause
 */const{is:zt,defineProperty:Rt,getOwnPropertyDescriptor:Ft,getOwnPropertyNames:Ht,getOwnPropertySymbols:Bt,getPrototypeOf:qt}=Object,y=globalThis,nt=y.trustedTypes,Vt=nt?nt.emptyScript:"",W=y.reactiveElementPolyfillSupport,U=(s,t)=>s,Y={toAttribute(s,t){switch(t){case Boolean:s=s?Vt:null;break;case Object:case Array:s=s==null?s:JSON.stringify(s)}return s},fromAttribute(s,t){let e=s;switch(t){case Boolean:e=s!==null;break;case Number:e=s===null?null:Number(s);break;case Object:case Array:try{e=JSON.parse(s)}catch{e=null}}return e}},wt=(s,t)=>!zt(s,t),at={attribute:!0,type:String,converter:Y,reflect:!1,useDefault:!1,hasChanged:wt};Symbol.metadata??(Symbol.metadata=Symbol("metadata")),y.litPropertyMetadata??(y.litPropertyMetadata=new WeakMap);let A=class extends HTMLElement{static addInitializer(t){this._$Ei(),(this.l??(this.l=[])).push(t)}static get observedAttributes(){return this.finalize(),this._$Eh&&[...this._$Eh.keys()]}static createProperty(t,e=at){if(e.state&&(e.attribute=!1),this._$Ei(),this.prototype.hasOwnProperty(t)&&((e=Object.create(e)).wrapped=!0),this.elementProperties.set(t,e),!e.noAccessor){const r=Symbol(),i=this.getPropertyDescriptor(t,r,e);i!==void 0&&Rt(this.prototype,t,i)}}static getPropertyDescriptor(t,e,r){const{get:i,set:o}=Ft(this.prototype,t)??{get(){return this[e]},set(n){this[e]=n}};return{get:i,set(n){const a=i==null?void 0:i.call(this);o==null||o.call(this,n),this.requestUpdate(t,a,r)},configurable:!0,enumerable:!0}}static getPropertyOptions(t){return this.elementProperties.get(t)??at}static _$Ei(){if(this.hasOwnProperty(U("elementProperties")))return;const t=qt(this);t.finalize(),t.l!==void 0&&(this.l=[...t.l]),this.elementProperties=new Map(t.elementProperties)}static finalize(){if(this.hasOwnProperty(U("finalized")))return;if(this.finalized=!0,this._$Ei(),this.hasOwnProperty(U("properties"))){const e=this.properties,r=[...Ht(e),...Bt(e)];for(const i of r)this.createProperty(i,e[i])}const t=this[Symbol.metadata];if(t!==null){const e=litPropertyMetadata.get(t);if(e!==void 0)for(const[r,i]of e)this.elementProperties.set(r,i)}this._$Eh=new Map;for(const[e,r]of this.elementProperties){const i=this._$Eu(e,r);i!==void 0&&this._$Eh.set(i,e)}this.elementStyles=this.finalizeStyles(this.styles)}static finalizeStyles(t){const e=[];if(Array.isArray(t)){const r=new Set(t.flat(1/0).reverse());for(const i of r)e.unshift(ot(i))}else t!==void 0&&e.push(ot(t));return e}static _$Eu(t,e){const r=e.attribute;return r===!1?void 0:typeof r=="string"?r:typeof t=="string"?t.toLowerCase():void 0}constructor(){super(),this._$Ep=void 0,this.isUpdatePending=!1,this.hasUpdated=!1,this._$Em=null,this._$Ev()}_$Ev(){var t;this._$ES=new Promise(e=>this.enableUpdating=e),this._$AL=new Map,this._$E_(),this.requestUpdate(),(t=this.constructor.l)==null||t.forEach(e=>e(this))}addController(t){var e;(this._$EO??(this._$EO=new Set)).add(t),this.renderRoot!==void 0&&this.isConnected&&((e=t.hostConnected)==null||e.call(t))}removeController(t){var e;(e=this._$EO)==null||e.delete(t)}_$E_(){const t=new Map,e=this.constructor.elementProperties;for(const r of e.keys())this.hasOwnProperty(r)&&(t.set(r,this[r]),delete this[r]);t.size>0&&(this._$Ep=t)}createRenderRoot(){const t=this.shadowRoot??this.attachShadow(this.constructor.shadowRootOptions);return Pt(t,this.constructor.elementStyles),t}connectedCallback(){var t;this.renderRoot??(this.renderRoot=this.createRenderRoot()),this.enableUpdating(!0),(t=this._$EO)==null||t.forEach(e=>{var r;return(r=e.hostConnected)==null?void 0:r.call(e)})}enableUpdating(t){}disconnectedCallback(){var t;(t=this._$EO)==null||t.forEach(e=>{var r;return(r=e.hostDisconnected)==null?void 0:r.call(e)})}attributeChangedCallback(t,e,r){this._$AK(t,r)}_$ET(t,e){var o;const r=this.constructor.elementProperties.get(t),i=this.constructor._$Eu(t,r);if(i!==void 0&&r.reflect===!0){const n=(((o=r.converter)==null?void 0:o.toAttribute)!==void 0?r.converter:Y).toAttribute(e,r.type);this._$Em=t,n==null?this.removeAttribute(i):this.setAttribute(i,n),this._$Em=null}}_$AK(t,e){var o,n;const r=this.constructor,i=r._$Eh.get(t);if(i!==void 0&&this._$Em!==i){const a=r.getPropertyOptions(i),c=typeof a.converter=="function"?{fromAttribute:a.converter}:((o=a.converter)==null?void 0:o.fromAttribute)!==void 0?a.converter:Y;this._$Em=i;const d=c.fromAttribute(e,a.type);this[i]=d??((n=this._$Ej)==null?void 0:n.get(i))??d,this._$Em=null}}requestUpdate(t,e,r,i=!1,o){var n;if(t!==void 0){const a=this.constructor;if(i===!1&&(o=this[t]),r??(r=a.getPropertyOptions(t)),!((r.hasChanged??wt)(o,e)||r.useDefault&&r.reflect&&o===((n=this._$Ej)==null?void 0:n.get(t))&&!this.hasAttribute(a._$Eu(t,r))))return;this.C(t,e,r)}this.isUpdatePending===!1&&(this._$ES=this._$EP())}C(t,e,{useDefault:r,reflect:i,wrapped:o},n){r&&!(this._$Ej??(this._$Ej=new Map)).has(t)&&(this._$Ej.set(t,n??e??this[t]),o!==!0||n!==void 0)||(this._$AL.has(t)||(this.hasUpdated||r||(e=void 0),this._$AL.set(t,e)),i===!0&&this._$Em!==t&&(this._$Eq??(this._$Eq=new Set)).add(t))}async _$EP(){this.isUpdatePending=!0;try{await this._$ES}catch(e){Promise.reject(e)}const t=this.scheduleUpdate();return t!=null&&await t,!this.isUpdatePending}scheduleUpdate(){return this.performUpdate()}performUpdate(){var r;if(!this.isUpdatePending)return;if(!this.hasUpdated){if(this.renderRoot??(this.renderRoot=this.createRenderRoot()),this._$Ep){for(const[o,n]of this._$Ep)this[o]=n;this._$Ep=void 0}const i=this.constructor.elementProperties;if(i.size>0)for(const[o,n]of i){const{wrapped:a}=n,c=this[o];a!==!0||this._$AL.has(o)||c===void 0||this.C(o,void 0,n,c)}}let t=!1;const e=this._$AL;try{t=this.shouldUpdate(e),t?(this.willUpdate(e),(r=this._$EO)==null||r.forEach(i=>{var o;return(o=i.hostUpdate)==null?void 0:o.call(i)}),this.update(e)):this._$EM()}catch(i){throw t=!1,this._$EM(),i}t&&this._$AE(e)}willUpdate(t){}_$AE(t){var e;(e=this._$EO)==null||e.forEach(r=>{var i;return(i=r.hostUpdated)==null?void 0:i.call(r)}),this.hasUpdated||(this.hasUpdated=!0,this.firstUpdated(t)),this.updated(t)}_$EM(){this._$AL=new Map,this.isUpdatePending=!1}get updateComplete(){return this.getUpdateComplete()}getUpdateComplete(){return this._$ES}shouldUpdate(t){return!0}update(t){this._$Eq&&(this._$Eq=this._$Eq.forEach(e=>this._$ET(e,this[e]))),this._$EM()}updated(t){}firstUpdated(t){}};A.elementStyles=[],A.shadowRootOptions={mode:"open"},A[U("elementProperties")]=new Map,A[U("finalized")]=new Map,W==null||W({ReactiveElement:A}),(y.reactiveElementVersions??(y.reactiveElementVersions=[])).push("2.1.2");/**
 * @license
 * Copyright 2017 Google LLC
 * SPDX-License-Identifier: BSD-3-Clause
 */const D=globalThis,ct=s=>s,q=D.trustedTypes,dt=q?q.createPolicy("lit-html",{createHTML:s=>s}):void 0,St="$lit$",v=`lit$${Math.random().toFixed(9).slice(2)}$`,Ct="?"+v,jt=`<${Ct}>`,S=document,L=()=>S.createComment(""),P=s=>s===null||typeof s!="object"&&typeof s!="function",et=Array.isArray,Wt=s=>et(s)||typeof(s==null?void 0:s[Symbol.iterator])=="function",J=`[ 	
\f\r]`,O=/<(?:(!--|\/[^a-zA-Z])|(\/?[a-zA-Z][^>\s]*)|(\/?$))/g,lt=/-->/g,ht=/>/g,$=RegExp(`>|${J}(?:([^\\s"'>=/]+)(${J}*=${J}*(?:[^ 	
\f\r"'\`<>=]|("|')|))|$)`,"g"),ut=/'/g,mt=/"/g,At=/^(?:script|style|textarea|title)$/i,Jt=s=>(t,...e)=>({_$litType$:s,strings:t,values:e}),u=Jt(1),k=Symbol.for("lit-noChange"),m=Symbol.for("lit-nothing"),pt=new WeakMap,x=S.createTreeWalker(S,129);function Et(s,t){if(!et(s)||!s.hasOwnProperty("raw"))throw Error("invalid template strings array");return dt!==void 0?dt.createHTML(t):t}const Kt=(s,t)=>{const e=s.length-1,r=[];let i,o=t===2?"<svg>":t===3?"<math>":"",n=O;for(let a=0;a<e;a++){const c=s[a];let d,h,l=-1,p=0;for(;p<c.length&&(n.lastIndex=p,h=n.exec(c),h!==null);)p=n.lastIndex,n===O?h[1]==="!--"?n=lt:h[1]!==void 0?n=ht:h[2]!==void 0?(At.test(h[2])&&(i=RegExp("</"+h[2],"g")),n=$):h[3]!==void 0&&(n=$):n===$?h[0]===">"?(n=i??O,l=-1):h[1]===void 0?l=-2:(l=n.lastIndex-h[2].length,d=h[1],n=h[3]===void 0?$:h[3]==='"'?mt:ut):n===mt||n===ut?n=$:n===lt||n===ht?n=O:(n=$,i=void 0);const g=n===$&&s[a+1].startsWith("/>")?" ":"";o+=n===O?c+jt:l>=0?(r.push(d),c.slice(0,l)+St+c.slice(l)+v+g):c+v+(l===-2?a:g)}return[Et(s,o+(s[e]||"<?>")+(t===2?"</svg>":t===3?"</math>":"")),r]};class z{constructor({strings:t,_$litType$:e},r){let i;this.parts=[];let o=0,n=0;const a=t.length-1,c=this.parts,[d,h]=Kt(t,e);if(this.el=z.createElement(d,r),x.currentNode=this.el.content,e===2||e===3){const l=this.el.content.firstChild;l.replaceWith(...l.childNodes)}for(;(i=x.nextNode())!==null&&c.length<a;){if(i.nodeType===1){if(i.hasAttributes())for(const l of i.getAttributeNames())if(l.endsWith(St)){const p=h[n++],g=i.getAttribute(l).split(v),f=/([.?@])?(.*)/.exec(p);c.push({type:1,index:o,name:f[2],strings:g,ctor:f[1]==="."?Yt:f[1]==="?"?Zt:f[1]==="@"?Gt:V}),i.removeAttribute(l)}else l.startsWith(v)&&(c.push({type:6,index:o}),i.removeAttribute(l));if(At.test(i.tagName)){const l=i.textContent.split(v),p=l.length-1;if(p>0){i.textContent=q?q.emptyScript:"";for(let g=0;g<p;g++)i.append(l[g],L()),x.nextNode(),c.push({type:2,index:++o});i.append(l[p],L())}}}else if(i.nodeType===8)if(i.data===Ct)c.push({type:2,index:o});else{let l=-1;for(;(l=i.data.indexOf(v,l+1))!==-1;)c.push({type:7,index:o}),l+=v.length-1}o++}}static createElement(t,e){const r=S.createElement("template");return r.innerHTML=t,r}}function T(s,t,e=s,r){var n,a;if(t===k)return t;let i=r!==void 0?(n=e._$Co)==null?void 0:n[r]:e._$Cl;const o=P(t)?void 0:t._$litDirective$;return(i==null?void 0:i.constructor)!==o&&((a=i==null?void 0:i._$AO)==null||a.call(i,!1),o===void 0?i=void 0:(i=new o(s),i._$AT(s,e,r)),r!==void 0?(e._$Co??(e._$Co=[]))[r]=i:e._$Cl=i),i!==void 0&&(t=T(s,i._$AS(s,t.values),i,r)),t}class Qt{constructor(t,e){this._$AV=[],this._$AN=void 0,this._$AD=t,this._$AM=e}get parentNode(){return this._$AM.parentNode}get _$AU(){return this._$AM._$AU}u(t){const{el:{content:e},parts:r}=this._$AD,i=((t==null?void 0:t.creationScope)??S).importNode(e,!0);x.currentNode=i;let o=x.nextNode(),n=0,a=0,c=r[0];for(;c!==void 0;){if(n===c.index){let d;c.type===2?d=new R(o,o.nextSibling,this,t):c.type===1?d=new c.ctor(o,c.name,c.strings,this,t):c.type===6&&(d=new Xt(o,this,t)),this._$AV.push(d),c=r[++a]}n!==(c==null?void 0:c.index)&&(o=x.nextNode(),n++)}return x.currentNode=S,i}p(t){let e=0;for(const r of this._$AV)r!==void 0&&(r.strings!==void 0?(r._$AI(t,r,e),e+=r.strings.length-2):r._$AI(t[e])),e++}}class R{get _$AU(){var t;return((t=this._$AM)==null?void 0:t._$AU)??this._$Cv}constructor(t,e,r,i){this.type=2,this._$AH=m,this._$AN=void 0,this._$AA=t,this._$AB=e,this._$AM=r,this.options=i,this._$Cv=(i==null?void 0:i.isConnected)??!0}get parentNode(){let t=this._$AA.parentNode;const e=this._$AM;return e!==void 0&&(t==null?void 0:t.nodeType)===11&&(t=e.parentNode),t}get startNode(){return this._$AA}get endNode(){return this._$AB}_$AI(t,e=this){t=T(this,t,e),P(t)?t===m||t==null||t===""?(this._$AH!==m&&this._$AR(),this._$AH=m):t!==this._$AH&&t!==k&&this._(t):t._$litType$!==void 0?this.$(t):t.nodeType!==void 0?this.T(t):Wt(t)?this.k(t):this._(t)}O(t){return this._$AA.parentNode.insertBefore(t,this._$AB)}T(t){this._$AH!==t&&(this._$AR(),this._$AH=this.O(t))}_(t){this._$AH!==m&&P(this._$AH)?this._$AA.nextSibling.data=t:this.T(S.createTextNode(t)),this._$AH=t}$(t){var o;const{values:e,_$litType$:r}=t,i=typeof r=="number"?this._$AC(t):(r.el===void 0&&(r.el=z.createElement(Et(r.h,r.h[0]),this.options)),r);if(((o=this._$AH)==null?void 0:o._$AD)===i)this._$AH.p(e);else{const n=new Qt(i,this),a=n.u(this.options);n.p(e),this.T(a),this._$AH=n}}_$AC(t){let e=pt.get(t.strings);return e===void 0&&pt.set(t.strings,e=new z(t)),e}k(t){et(this._$AH)||(this._$AH=[],this._$AR());const e=this._$AH;let r,i=0;for(const o of t)i===e.length?e.push(r=new R(this.O(L()),this.O(L()),this,this.options)):r=e[i],r._$AI(o),i++;i<e.length&&(this._$AR(r&&r._$AB.nextSibling,i),e.length=i)}_$AR(t=this._$AA.nextSibling,e){var r;for((r=this._$AP)==null?void 0:r.call(this,!1,!0,e);t!==this._$AB;){const i=ct(t).nextSibling;ct(t).remove(),t=i}}setConnected(t){var e;this._$AM===void 0&&(this._$Cv=t,(e=this._$AP)==null||e.call(this,t))}}class V{get tagName(){return this.element.tagName}get _$AU(){return this._$AM._$AU}constructor(t,e,r,i,o){this.type=1,this._$AH=m,this._$AN=void 0,this.element=t,this.name=e,this._$AM=i,this.options=o,r.length>2||r[0]!==""||r[1]!==""?(this._$AH=Array(r.length-1).fill(new String),this.strings=r):this._$AH=m}_$AI(t,e=this,r,i){const o=this.strings;let n=!1;if(o===void 0)t=T(this,t,e,0),n=!P(t)||t!==this._$AH&&t!==k,n&&(this._$AH=t);else{const a=t;let c,d;for(t=o[0],c=0;c<o.length-1;c++)d=T(this,a[r+c],e,c),d===k&&(d=this._$AH[c]),n||(n=!P(d)||d!==this._$AH[c]),d===m?t=m:t!==m&&(t+=(d??"")+o[c+1]),this._$AH[c]=d}n&&!i&&this.j(t)}j(t){t===m?this.element.removeAttribute(this.name):this.element.setAttribute(this.name,t??"")}}class Yt extends V{constructor(){super(...arguments),this.type=3}j(t){this.element[this.name]=t===m?void 0:t}}class Zt extends V{constructor(){super(...arguments),this.type=4}j(t){this.element.toggleAttribute(this.name,!!t&&t!==m)}}class Gt extends V{constructor(t,e,r,i,o){super(t,e,r,i,o),this.type=5}_$AI(t,e=this){if((t=T(this,t,e,0)??m)===k)return;const r=this._$AH,i=t===m&&r!==m||t.capture!==r.capture||t.once!==r.once||t.passive!==r.passive,o=t!==m&&(r===m||i);i&&this.element.removeEventListener(this.name,this,r),o&&this.element.addEventListener(this.name,this,t),this._$AH=t}handleEvent(t){var e;typeof this._$AH=="function"?this._$AH.call(((e=this.options)==null?void 0:e.host)??this.element,t):this._$AH.handleEvent(t)}}class Xt{constructor(t,e,r){this.element=t,this.type=6,this._$AN=void 0,this._$AM=e,this.options=r}get _$AU(){return this._$AM._$AU}_$AI(t){T(this,t)}}const K=D.litHtmlPolyfillSupport;K==null||K(z,R),(D.litHtmlVersions??(D.litHtmlVersions=[])).push("3.3.3");const te=(s,t,e)=>{const r=(e==null?void 0:e.renderBefore)??t;let i=r._$litPart$;if(i===void 0){const o=(e==null?void 0:e.renderBefore)??null;r._$litPart$=i=new R(t.insertBefore(L(),o),o,void 0,e??{})}return i._$AI(s),i};/**
 * @license
 * Copyright 2017 Google LLC
 * SPDX-License-Identifier: BSD-3-Clause
 */const w=globalThis;class E extends A{constructor(){super(...arguments),this.renderOptions={host:this},this._$Do=void 0}createRenderRoot(){var e;const t=super.createRenderRoot();return(e=this.renderOptions).renderBefore??(e.renderBefore=t.firstChild),t}update(t){const e=this.render();this.hasUpdated||(this.renderOptions.isConnected=this.isConnected),super.update(t),this._$Do=te(e,this.renderRoot,this.renderOptions)}connectedCallback(){var t;super.connectedCallback(),(t=this._$Do)==null||t.setConnected(!0)}disconnectedCallback(){var t;super.disconnectedCallback(),(t=this._$Do)==null||t.setConnected(!1)}render(){return k}}var ft;E._$litElement$=!0,E.finalized=!0,(ft=w.litElementHydrateSupport)==null||ft.call(w,{LitElement:E});const Q=w.litElementPolyfillSupport;Q==null||Q({LitElement:E});(w.litElementVersions??(w.litElementVersions=[])).push("4.2.2");const H=s=>"$"+(Number(s)||0).toLocaleString("es-EC",{minimumFractionDigits:2,maximumFractionDigits:2}),b=s=>{const t=Number(String(s??"").replace(",","."));return Number.isFinite(t)?t:0};class Z extends E{constructor(){super(),this.catalogUrl="/Ventas/CatalogoPosJson",this.postUrl="/Ventas/Create",this.clientes=[],this.productos=[],this.filtro="",this.clienteId="",this.items=[],this.loading=!0,this.error="",this.submitting=!1,this.serverErrors=[]}connectedCallback(){super.connectedCallback(),this._load()}async _load(){this.loading=!0,this.error="";try{const t=await fetch(this.catalogUrl,{headers:{Accept:"application/json"}});if(!t.ok)throw new Error("No se pudo cargar el catálogo POS.");const e=await t.json();this.productos=e.productos||[],this.clientes=e.clientes||[];const r=this.clientes.find(i=>i.esConsumidorFinal);r&&(this.clienteId=String(r.id)),this._syncStore()}catch(t){this.error=t.message||"Error cargando catálogo."}finally{this.loading=!1}}get cliente(){return this.clientes.find(t=>String(t.id)===String(this.clienteId))}get esMayorista(){const t=this.cliente;return t&&(t.tipoCliente==="Mayorista"||t.tipoClienteValor===2)}get esConsumidorFinal(){const t=this.cliente;return!!(t!=null&&t.esConsumidorFinal)}get total(){return this.items.reduce((t,e)=>t+b(e.cantidad)*b(e.precioUnitario),0)}get excedeLimite(){return this.esConsumidorFinal&&this.total>50}_syncStore(){const t=window.LaCalidadStore;t&&(t.setConsumidorFinal(this.esConsumidorFinal),t.setCarrito(this.items.map(e=>({productoId:e.productoId,descripcion:e.descripcion,cantidad:b(e.cantidad),precioUnitario:b(e.precioUnitario),subtotal:b(e.cantidad)*b(e.precioUnitario)})),{esConsumidorFinal:this.esConsumidorFinal}))}_setItems(t){this.items=t,this._syncStore()}_onClienteChange(t){this.clienteId=t.target.value;const e=this.esMayorista;this._setItems(this.items.map(r=>{if(!r.productoId)return r;const i=this.productos.find(a=>a.id===r.productoId);if(!i)return r;const o=e?i.precioMayorista:i.precioMinorista,n=e?i.precioMinorista:i.precioMayorista;return b(r.precioUnitario)===0||b(r.precioUnitario)===b(n)?{...r,precioUnitario:o}:r})),this._syncStore()}_addProducto(t){var i;const e=this.esMayorista?t.precioMayorista:t.precioMinorista,r=this.items.findIndex(o=>o.productoId===t.id);if(r>=0){const o=[...this.items];o[r]={...o[r],cantidad:b(o[r].cantidad)+1},this._setItems(o)}else this._setItems([...this.items,{productoId:t.id,descripcion:t.descripcion,cantidad:1,precioUnitario:e,unidadMedida:t.unidadMedida,stockVenta:t.stockVenta}]);(i=window.LaCalidadStore)==null||i.notify("success",`Agregado: ${t.nombre}`)}_addServicio(){this._setItems([...this.items,{productoId:null,descripcion:"",cantidad:1,precioUnitario:0,unidadMedida:"srv",stockVenta:null}])}_updateItem(t,e,r){const i=[...this.items];i[t]={...i[t],[e]:r},this._setItems(i)}_removeItem(t){this._setItems(this.items.filter((e,r)=>r!==t))}_getAntiForgery(){var t;return((t=document.querySelector('input[name="__RequestVerificationToken"]'))==null?void 0:t.value)||""}async _submit(){var t,e,r,i,o,n;if(this.serverErrors=[],!this.clienteId){this.serverErrors=["Seleccione un cliente."];return}if(this.items.length===0){this.serverErrors=["Debe agregar al menos un ítem."];return}if(this.items.some(a=>!a.productoId&&!String(a.descripcion||"").trim())){this.serverErrors=["La descripción es obligatoria para los servicios externos."];return}if(this.items.some(a=>b(a.cantidad)<=0)){this.serverErrors=["La cantidad debe ser mayor a cero."];return}if(this.excedeLimite){const a="La venta supera $50.00 con Consumidor Final. Seleccione un cliente identificado.";this.serverErrors=[a],(t=window.LaCalidadStore)==null||t.notify("warning",a);return}this.submitting=!0;try{const a=new URLSearchParams;a.set("__RequestVerificationToken",this._getAntiForgery()),a.set("ClienteId",String(this.clienteId));const c=((r=(e=this.renderRoot)==null?void 0:e.querySelector("#obs"))==null?void 0:r.value)||"";a.set("Observaciones",c),this.items.forEach((f,F)=>{a.set(`Detalles[${F}].ProductoId`,f.productoId?String(f.productoId):""),a.set(`Detalles[${F}].DescripcionServicio`,f.descripcion||""),a.set(`Detalles[${F}].Cantidad`,String(b(f.cantidad))),a.set(`Detalles[${F}].PrecioUnitario`,String(b(f.precioUnitario)))});const d=await fetch(this.postUrl,{method:"POST",headers:{"Content-Type":"application/x-www-form-urlencoded",RequestVerificationToken:this._getAntiForgery()},body:a.toString(),redirect:"follow"});if(d.redirected){(i=window.LaCalidadStore)==null||i.notify("success","Venta registrada correctamente."),window.location.href=d.url;return}const h=await d.text(),p=[...new DOMParser().parseFromString(h,"text/html").querySelectorAll(".validation-summary-errors li, .validation-summary-errors ul li, span.field-validation-error, .text-danger li")].map(f=>f.textContent.trim()).filter(Boolean),g=[...new Set(p)];this.serverErrors=g.length?g:["No se pudo registrar la venta. Revise los datos."],(o=window.LaCalidadStore)==null||o.notify("error",this.serverErrors[0])}catch(a){this.serverErrors=[a.message||"Error de red al registrar la venta."],(n=window.LaCalidadStore)==null||n.notify("error",this.serverErrors[0])}finally{this.submitting=!1}}render(){if(this.loading)return u`<div class="card"><div class="body">Cargando catálogo POS...</div></div>`;if(this.error)return u`<div class="card"><div class="body err-box">${this.error}</div></div>`;const t=this.filtro.toLowerCase().trim(),e=this.productos.filter(i=>!t||(i.descripcion||"").toLowerCase().includes(t)||(i.codigo||"").toLowerCase().includes(t)).slice(0,20),r=this.cliente;return u`
      <div class="card">
        <div class="hd">
          <div>
            <h2 class="title">Caja / POS</h2>
            <p class="sub">Carrito reactivo sincronizado con la vista previa del ticket.</p>
          </div>
          <span class="pill ${this.esConsumidorFinal?"warn":"ok"}">${r?r.tipoCliente+(this.esConsumidorFinal?" (CF)":""):"Sin cliente"}</span>
        </div>
        <div class="body">
          <div class="grid">
            <div>
              <label>Cliente</label>
              <select .value=${this.clienteId} @change=${this._onClienteChange}>
                <option value="">Seleccione un cliente...</option>
                ${this.clientes.map(i=>u`<option value=${String(i.id)} ?selected=${String(i.id)===String(this.clienteId)}>${i.identificacion} - ${i.nombre} (${i.tipoCliente})</option>`)}
              </select>
              <div class="muted" style="margin-top:.35rem;">${r?u`Tipo: <strong>${r.tipoCliente}</strong>${r.esConsumidorFinal?" · Consumidor Final":""}`:"Seleccione cliente para aplicar precio sugerido."}</div>
            </div>
            <div>
              <label>Observaciones</label>
              <input id="obs" type="text" placeholder="Observaciones de la venta (opcional)" />
            </div>
          </div>

          <div class="section-title">Productos (bodega Venta)</div>
          <input type="text" placeholder="Buscar producto por código o nombre..." .value=${this.filtro} @input=${i=>this.filtro=i.target.value} />
          <div class="catalog" style="margin-top:.6rem;">
            ${e.length===0?u`<div class="empty">Sin productos para el filtro.</div>`:e.map(i=>u`
                <div class="cat-item">
                  <div>
                    <div class="cat-name">${i.descripcion}</div>
                    <div class="cat-meta">Minorista ${H(i.precioMinorista)} · Mayorista ${H(i.precioMayorista)} · Stock: ${Number(i.stockVenta).toLocaleString("es-EC",{maximumFractionDigits:3})} ${i.unidadMedida}</div>
                  </div>
                  <div class="cat-right">
                    <lc-stock-badge cantidad=${i.stockVenta} minimo="0" unidad=${i.unidadMedida}></lc-stock-badge>
                    <button class="btn btn-outline" @click=${()=>this._addProducto(i)} ?disabled=${Number(i.stockVenta)<=0}>Agregar</button>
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
                ${this.items.length===0?u`<tr><td colspan="5" class="empty">No hay ítems. Agrega productos o un servicio externo.</td></tr>`:this.items.map((i,o)=>u`
                    <tr>
                      <td>
                        ${i.productoId?u`<div style="font-weight:600">${i.descripcion}</div><div class="muted">${i.unidadMedida||""}</div>`:u`<input type="text" placeholder="Descripción del servicio externo" .value=${i.descripcion||""} @input=${n=>this._updateItem(o,"descripcion",n.target.value)} />`}
                      </td>
                      <td style="max-width:110px"><input type="number" min="0.001" step="any" .value=${String(i.cantidad)} @input=${n=>this._updateItem(o,"cantidad",n.target.value)} /></td>
                      <td style="max-width:130px"><input type="number" min="0" step="any" .value=${String(i.precioUnitario)} @input=${n=>this._updateItem(o,"precioUnitario",n.target.value)} /></td>
                      <td class="right" style="font-weight:700">${H(b(i.cantidad)*b(i.precioUnitario))}</td>
                      <td class="right"><button class="btn btn-danger" @click=${()=>this._removeItem(o)}>Quitar</button></td>
                    </tr>`)}
              </tbody>
            </table>
          </div>

          ${this.excedeLimite?u`<div class="warn-box">⚠ La venta supera $50.00 y el cliente es Consumidor Final. Debe seleccionar un cliente identificado para continuar.</div>`:m}
          ${this.serverErrors.length?u`<div class="err-box">${this.serverErrors.map(i=>u`<div>• ${i}</div>`)}</div>`:m}

          <div class="total-box">
            <div class="muted">${this.items.length} ítem(s)</div>
            <div class="row">
              <div class="total">Total: ${H(this.total)}</div>
              <button class="btn btn-primary" @click=${this._submit} ?disabled=${this.submitting||this.excedeLimite||this.items.length===0}>
                ${this.submitting?"Registrando...":"Registrar venta"}
              </button>
            </div>
          </div>
        </div>
      </div>
    `}}I(Z,"properties",{catalogUrl:{type:String,attribute:"catalog-url"},postUrl:{type:String,attribute:"post-url"},clientes:{state:!0},productos:{state:!0},filtro:{state:!0},clienteId:{state:!0},items:{state:!0},loading:{state:!0},error:{state:!0},submitting:{state:!0},serverErrors:{state:!0}}),I(Z,"styles",xt`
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
  `);customElements.get("lc-pos-island")||customElements.define("lc-pos-island",Z);const N=s=>{const t=Number(String(s??"").replace(",","."));return Number.isFinite(t)?t:0},C=s=>(Number(s)||0).toLocaleString("es-EC",{minimumFractionDigits:3,maximumFractionDigits:3}),M=s=>(Number(s)||0).toLocaleString("es-EC",{minimumFractionDigits:2,maximumFractionDigits:2})+"%";class G extends E{constructor(){super(),this.catalogUrl="/Despostes/CatalogoDesposteJson",this.postUrl="/Despostes/Create",this.origenes=[],this.destinos=[],this.productoOrigenId="",this.pesoOrigen="",this.observaciones="",this.cortes=[{productoDestinoId:"",tipoBodegaDestino:"Venta",pesoObtenido:""}],this.loading=!0,this.error="",this.submitting=!1,this.serverErrors=[]}connectedCallback(){super.connectedCallback(),this._load()}async _load(){this.loading=!0,this.error="";try{const t=await fetch(this.catalogUrl,{headers:{Accept:"application/json"}});if(!t.ok)throw new Error("No se pudo cargar el catálogo de desposte.");const e=await t.json();this.origenes=e.origenes||[],this.destinos=e.destinos||[],this.origenes.length===1&&(this.productoOrigenId=String(this.origenes[0].id))}catch(t){this.error=t.message||"Error cargando catálogo."}finally{this.loading=!1}}get origen(){return this.origenes.find(t=>String(t.id)===String(this.productoOrigenId))}get stockOrigen(){var t;return N((t=this.origen)==null?void 0:t.stockPorTratar)}get pesoOrigenNum(){return N(this.pesoOrigen)}get totalObtenido(){return this.cortes.reduce((t,e)=>t+N(e.pesoObtenido),0)}get merma(){return this.pesoOrigenNum-this.totalObtenido}get pctMerma(){return this.pesoOrigenNum>0?this.merma/this.pesoOrigenNum*100:0}get pctRendimiento(){return this.pesoOrigenNum>0?this.totalObtenido/this.pesoOrigenNum*100:0}get excedeOrigen(){return this.totalObtenido>this.pesoOrigenNum&&this.pesoOrigenNum>0}get mermaAlta(){return this.pesoOrigenNum>0&&this.merma>=0&&this.pctMerma>15}get pesoInsuficiente(){return this.pesoOrigenNum>0&&this.pesoOrigenNum>this.stockOrigen}_addCorte(){this.cortes=[...this.cortes,{productoDestinoId:"",tipoBodegaDestino:"Venta",pesoObtenido:""}]}_removeCorte(t){this.cortes=this.cortes.filter((e,r)=>r!==t),this.cortes.length===0&&this._addCorte()}_setCorte(t,e,r){const i=[...this.cortes];i[t]={...i[t],[e]:r},this.cortes=i}_getAntiForgery(){var t;return((t=document.querySelector('input[name="__RequestVerificationToken"]'))==null?void 0:t.value)||""}async _submit(){var e,r,i,o,n;this.serverErrors=[],this.productoOrigenId||this.serverErrors.push("Seleccione el producto origen."),this.pesoOrigenNum<=0&&this.serverErrors.push("El peso origen debe ser mayor a cero."),this.pesoInsuficiente&&this.serverErrors.push(`Stock insuficiente en PorTratar. Disponible: ${C(this.stockOrigen)}.`);const t=this.cortes.filter(a=>a.productoDestinoId&&N(a.pesoObtenido)>0);if(t.length===0&&this.serverErrors.push("Debe agregar al menos un corte con producto y peso obtenido."),this.excedeOrigen&&this.serverErrors.push("La suma de cortes supera el peso origen."),this.merma<0&&this.serverErrors.push("La merma no puede ser negativa."),this.serverErrors.length){(e=window.LaCalidadStore)==null||e.notify("warning",this.serverErrors[0]);return}this.submitting=!0;try{const a=new URLSearchParams;a.set("__RequestVerificationToken",this._getAntiForgery()),a.set("ProductoOrigenId",String(this.productoOrigenId)),a.set("PesoOrigen",String(this.pesoOrigenNum)),a.set("Observaciones",this.observaciones||""),t.forEach((g,f)=>{a.set(`Detalles[${f}].ProductoDestinoId`,String(g.productoDestinoId)),a.set(`Detalles[${f}].TipoBodegaDestino`,g.tipoBodegaDestino),a.set(`Detalles[${f}].PesoObtenido`,String(N(g.pesoObtenido)))});const c=await fetch(this.postUrl,{method:"POST",headers:{"Content-Type":"application/x-www-form-urlencoded",RequestVerificationToken:this._getAntiForgery()},body:a.toString(),redirect:"follow"});if(c.redirected){(r=window.LaCalidadStore)==null||r.notify("success",`Desposte registrado. Merma: ${C(this.merma)} (${M(this.pctMerma)}).`),this.mermaAlta&&((i=window.LaCalidadStore)==null||i.notify("warning",`Merma alta detectada: ${M(this.pctMerma)} (umbral 15%).`)),window.location.href=c.url;return}const d=await c.text(),l=[...new DOMParser().parseFromString(d,"text/html").querySelectorAll(".validation-summary-errors li, .validation-summary-errors ul li, span.field-validation-error, .text-danger li")].map(g=>g.textContent.trim()).filter(Boolean),p=[...new Set(l)];this.serverErrors=p.length?p:["No se pudo registrar el desposte. Revise los datos."],(o=window.LaCalidadStore)==null||o.notify("error",this.serverErrors[0])}catch(a){this.serverErrors=[a.message||"Error de red al registrar el desposte."],(n=window.LaCalidadStore)==null||n.notify("error",this.serverErrors[0])}finally{this.submitting=!1}}render(){if(this.loading)return u`<div class="card"><div class="body">Cargando catálogo de desposte...</div></div>`;if(this.error)return u`<div class="card"><div class="body err-box">${this.error}</div></div>`;const t=this.origen;return u`
      <div class="card">
        <div class="hd">
          <h2 class="title">Calculadora de desposte</h2>
          <p class="sub">Descuenta origen en PorTratar y registra cortes en Venta/Producción. Merma y rendimiento en tiempo real.</p>
        </div>
        <div class="body">
          <div class="grid">
            <div>
              <label>Producto origen (bodega PorTratar)</label>
              <select .value=${this.productoOrigenId} @change=${e=>this.productoOrigenId=e.target.value}>
                <option value="">Seleccione...</option>
                ${this.origenes.map(e=>u`<option value=${String(e.id)} ?selected=${String(e.id)===String(this.productoOrigenId)}>${e.descripcion} (Stock: ${C(e.stockPorTratar)})</option>`)}
              </select>
              <div class="muted" style="margin-top:.35rem;">${t?u`Stock disponible: <strong>${C(this.stockOrigen)} ${t.unidadMedida}</strong>`:"Seleccione un producto origen."}</div>
            </div>
            <div>
              <label>Peso origen</label>
              <input type="number" min="0.001" step="0.001" .value=${this.pesoOrigen} @input=${e=>this.pesoOrigen=e.target.value} placeholder="0.000" />
              ${this.pesoInsuficiente?u`<div class="muted" style="color:#b23a48;margin-top:.35rem;">Supera el stock disponible.</div>`:m}
            </div>
            <div>
              <label>Observaciones</label>
              <input type="text" .value=${this.observaciones} @input=${e=>this.observaciones=e.target.value} placeholder="Opcional" />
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
                ${this.cortes.map((e,r)=>u`
                  <tr>
                    <td>
                      <select .value=${String(e.productoDestinoId)} @change=${i=>this._setCorte(r,"productoDestinoId",i.target.value)}>
                        <option value="">Seleccione...</option>
                        ${this.destinos.map(i=>u`<option value=${String(i.id)} ?selected=${String(i.id)===String(e.productoDestinoId)}>${i.descripcion}</option>`)}
                      </select>
                    </td>
                    <td>
                      <select .value=${e.tipoBodegaDestino} @change=${i=>this._setCorte(r,"tipoBodegaDestino",i.target.value)}>
                        <option value="Venta" ?selected=${e.tipoBodegaDestino==="Venta"}>Venta</option>
                        <option value="Produccion" ?selected=${e.tipoBodegaDestino==="Produccion"}>Produccion</option>
                      </select>
                    </td>
                    <td style="max-width:160px"><input type="number" min="0.001" step="0.001" .value=${String(e.pesoObtenido)} @input=${i=>this._setCorte(r,"pesoObtenido",i.target.value)} /></td>
                    <td style="text-align:right"><button class="btn-danger" @click=${()=>this._removeCorte(r)}>Quitar</button></td>
                  </tr>`)}
              </tbody>
            </table>
          </div>

          <div class="metrics">
            <div class="metric ${this.excedeOrigen?"danger":""}"><div class="k">Total obtenido</div><div class="v">${C(this.totalObtenido)}</div></div>
            <div class="metric ${this.merma<0?"danger":this.mermaAlta?"warn":""}"><div class="k">Merma (peso)</div><div class="v">${C(this.merma)}</div></div>
            <div class="metric good"><div class="k">% Rendimiento</div><div class="v">${M(this.pctRendimiento)}</div></div>
            <div class="metric ${this.mermaAlta?"danger":this.pctMerma>0?"warn":""}"><div class="k">% Merma</div><div class="v">${M(this.pctMerma)}</div></div>
          </div>

          ${this.mermaAlta?u`<div class="warn-box">⚠ Merma alta: ${M(this.pctMerma)} (umbral 15%). Se registrará alerta operativa al guardar.</div>`:m}
          ${this.excedeOrigen?u`<div class="err-box">Los cortes superan el peso origen. Ajuste los pesos antes de continuar.</div>`:m}
          ${this.serverErrors.length?u`<div class="err-box">${this.serverErrors.map(e=>u`<div>• ${e}</div>`)}</div>`:m}

          <div class="row">
            <a href="/Despostes" class="muted" style="text-decoration:none;">← Volver a despostes</a>
            <button class="btn btn-primary" @click=${this._submit} ?disabled=${this.submitting||this.excedeOrigen||this.pesoInsuficiente||this.pesoOrigenNum<=0}>
              ${this.submitting?"Registrando...":"Registrar desposte"}
            </button>
          </div>
        </div>
      </div>
    `}}I(G,"properties",{catalogUrl:{type:String,attribute:"catalog-url"},postUrl:{type:String,attribute:"post-url"},origenes:{state:!0},destinos:{state:!0},productoOrigenId:{state:!0},pesoOrigen:{state:!0},observaciones:{state:!0},cortes:{state:!0},loading:{state:!0},error:{state:!0},submitting:{state:!0},serverErrors:{state:!0}}),I(G,"styles",xt`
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
  `);customElements.get("lc-desposte-island")||customElements.define("lc-desposte-island",G);function gt(){var o,n,a,c;_.initTheme();const s=document.getElementById("themeToggle");if(s&&!s.dataset.lcStoreBound){s.dataset.lcStoreBound="true";const d=s.cloneNode(!0);s.parentNode.replaceChild(d,s),d.addEventListener("click",()=>_.toggleTheme()),_._syncThemeToggle(_.theme)}const t=(o=document.querySelector('meta[name="lc-sucursal"]'))==null?void 0:o.content,e=(n=document.querySelector('meta[name="lc-usuario"]'))==null?void 0:n.content,r=(a=document.querySelector('meta[name="lc-rol"]'))==null?void 0:a.content;(t||e||r)&&_.setContexto({sucursalActiva:t||null,usuarioEmail:e||null,rol:r||null});const i=document.querySelector("[data-lc-flash]");if(i){const d=i.getAttribute("data-lc-flash")||"info",h=(c=i.textContent)==null?void 0:c.trim();h&&_.notify(d,h)}}document.readyState==="loading"?document.addEventListener("DOMContentLoaded",gt):gt();
