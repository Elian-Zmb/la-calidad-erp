import { beforeEach, describe, expect, it, vi } from 'vitest';

async function freshStore() {
  vi.resetModules();
  const mod = await import('../store/erpStore.js');
  return mod.erpStore;
}

function mount(html) {
  const host = document.createElement('div');
  host.innerHTML = html;
  document.body.appendChild(host);
  return host;
}

describe('Web Components', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    localStorage.clear();
    document.documentElement.dataset.theme = 'light';
  });

  it('lc-stock-badge renderiza Agotado, Stock bajo y Óptimo', async () => {
    await import('../components/lc-stock-badge.js');

    const host = mount(`
      <lc-stock-badge id="a" cantidad="0" minimo="5" unidad="kg"></lc-stock-badge>
      <lc-stock-badge id="b" cantidad="3" minimo="5" unidad="kg"></lc-stock-badge>
      <lc-stock-badge id="c" cantidad="10" minimo="5" unidad="kg"></lc-stock-badge>
    `);

    const a = host.querySelector('#a');
    const b = host.querySelector('#b');
    const c = host.querySelector('#c');

    expect(a.shadowRoot.textContent).toContain('Agotado');
    expect(b.shadowRoot.textContent).toContain('Stock bajo');
    expect(c.shadowRoot.textContent).toContain('Óptimo');
  });

  it('lc-kpi-card renderiza titulo, valor y subtitulo en Shadow DOM', async () => {
    await import('../components/lc-kpi-card.js');
    const host = mount(`<lc-kpi-card titulo="Ventas" valor="$120.00" subtitulo="Hoy" acento="gold"></lc-kpi-card>`);
    const el = host.querySelector('lc-kpi-card');
    const text = el.shadowRoot.textContent;
    expect(text).toContain('Ventas');
    expect(text).toContain('$120.00');
    expect(text).toContain('Hoy');
  });

  it('lc-ticket-preview reacciona al carrito del store y muestra advertencia cuando excede límite CF', async () => {
    const store = await freshStore();
    await import('../components/lc-ticket-preview.js');

    const host = mount(`<lc-ticket-preview></lc-ticket-preview>`);
    const el = host.querySelector('lc-ticket-preview');

    store.setConsumidorFinal(true);
    store.setCarrito([
      { productoId: 1, descripcion: 'Lomo fino', cantidad: 2, precioUnitario: 10 }
    ], { esConsumidorFinal: true });
    await Promise.resolve();

    const text1 = el.shadowRoot.textContent;
    expect(text1).toContain('Lomo fino');
    expect(text1.includes('$20.00') || text1.includes('$20,00')).toBe(true);
    expect(text1).not.toContain('supera el límite de $50.00');

    store.addItem({ productoId: 2, descripcion: 'Picanha', cantidad: 2, precioUnitario: 20 }); // total 60
    await Promise.resolve();

    expect(el.shadowRoot.textContent).toContain('Picanha');
    expect(el.shadowRoot.textContent).toContain('supera el límite de $50.00');
  });
});
