import { beforeEach, describe, expect, it, vi } from 'vitest';

async function loadStore() {
  vi.resetModules();
  const mod = await import('../store/erpStore.js');
  return mod.erpStore;
}

describe('erpStore', () => {
  beforeEach(() => {
    localStorage.clear();
    document.documentElement.dataset.theme = 'light';
    delete window.LaCalidadStore;
  });

  it('cambia tema light/dark y persiste en localStorage', async () => {
    const store = await loadStore();
    store.initTheme();
    expect(store.theme).toBe('light');
    expect(document.documentElement.dataset.theme).toBe('light');

    store.toggleTheme();
    expect(store.theme).toBe('dark');
    expect(localStorage.getItem('lc-theme')).toBe('dark');
    expect(document.documentElement.dataset.theme).toBe('dark');

    store.setTheme('light');
    expect(store.theme).toBe('light');
    expect(localStorage.getItem('lc-theme')).toBe('light');
  });

  it('calcula total y activa/desactiva excedeLimiteConsumidorFinal (>50 CF, <=50 CF, >50 no CF)', async () => {
    const store = await loadStore();
    store.setConsumidorFinal(true);
    store.setCarrito([
      { productoId: 1, descripcion: 'Lomo', cantidad: 2, precioUnitario: 10 },
      { productoId: 2, descripcion: 'Costilla', cantidad: 1, precioUnitario: 5.5 }
    ], { esConsumidorFinal: true });

    expect(store.carrito.total).toBe(25.5);
    expect(store.carrito.excedeLimiteConsumidorFinal).toBe(false);

    store.addItem({ productoId: 3, descripcion: 'Picanha', cantidad: 2, precioUnitario: 15 }); // total 55.5
    expect(store.carrito.total).toBe(55.5);
    expect(store.carrito.excedeLimiteConsumidorFinal).toBe(true);

    // mismo total pero cliente identificado (no consumidor final) => no excede regla CF
    store.setConsumidorFinal(false);
    expect(store.carrito.total).toBe(55.5);
    expect(store.carrito.excedeLimiteConsumidorFinal).toBe(false);

    // vuelve a CF y baja total <= 50
    store.setConsumidorFinal(true);
    expect(store.carrito.excedeLimiteConsumidorFinal).toBe(true);
    store.removeItem(store.carrito.items.findIndex(i => i.productoId === 3));
    expect(store.carrito.total).toBe(25.5);
    expect(store.carrito.excedeLimiteConsumidorFinal).toBe(false);
  });

  it('emite y descarta notificaciones', async () => {
    const store = await loadStore();
    const events = [];
    store.subscribe('notificaciones', (d) => events.push(d.notificaciones.map(n => n.id)));

    const id1 = store.notify('success', 'Guardado');
    const id2 = store.notify('warning', 'Merma alta');
    expect(store.notificaciones).toHaveLength(2);
    expect(store.notificaciones[0]).toMatchObject({ id: id1, tipo: 'success', mensaje: 'Guardado' });
    expect(store.notificaciones[1]).toMatchObject({ id: id2, tipo: 'warning', mensaje: 'Merma alta' });

    store.dismissNotification(id1);
    expect(store.notificaciones).toHaveLength(1);
    expect(store.notificaciones[0].id).toBe(id2);
    expect(events.length).toBeGreaterThanOrEqual(2);
  });
});
