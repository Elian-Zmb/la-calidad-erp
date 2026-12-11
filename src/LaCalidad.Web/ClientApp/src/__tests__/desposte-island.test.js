import { beforeEach, describe, expect, it, vi } from 'vitest';

function flush() { return new Promise(r => setTimeout(r, 0)); }

describe('lc-desposte-island', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    vi.restoreAllMocks();
  });

  it('calcula merma/rendimiento y muestra alerta cuando merma supera 15%', async () => {
    const catalog = {
      sucursalId: 1,
      origenes: [
        { id: 10, codigo: 'POLLO', nombre: 'Pollo entero', descripcion: 'POLLO - Pollo entero (lb)', unidadMedida: 'lb', stockPorTratar: 100 }
      ],
      destinos: [
        { id: 20, codigo: 'PECH', nombre: 'Pechuga', descripcion: 'PECH - Pechuga (lb)', unidadMedida: 'lb' },
        { id: 21, codigo: 'ALA', nombre: 'Ala', descripcion: 'ALA - Ala (lb)', unidadMedida: 'lb' }
      ]
    };

    globalThis.fetch = vi.fn(async () => ({
      ok: true,
      json: async () => catalog
    }));

    await import('../islands/lc-desposte-island.js');

    const el = document.createElement('lc-desposte-island');
    el.setAttribute('catalog-url', '/Despostes/CatalogoDesposteJson');
    document.body.appendChild(el);
    await flush();
    await el.updateComplete;

    // seleccionar origen y peso
    el.productoOrigenId = '10';
    el.pesoOrigen = '100';
    el.cortes = [
      { productoDestinoId: '20', tipoBodegaDestino: 'Venta', pesoObtenido: '40' },
      { productoDestinoId: '21', tipoBodegaDestino: 'Venta', pesoObtenido: '40' }
    ];
    await el.updateComplete;

    expect(el.totalObtenido).toBe(80);
    expect(el.merma).toBe(20);
    expect(el.pctMerma).toBeCloseTo(20, 5);
    expect(el.pctRendimiento).toBeCloseTo(80, 5);
    expect(el.mermaAlta).toBe(true);

    const text = el.shadowRoot.textContent;
    expect(text).toContain('Merma alta');
    expect(text).toContain('15%');
  });
});
