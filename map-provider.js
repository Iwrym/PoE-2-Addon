// Geometry source adapter. Replace or extend this registry without changing
// the independently implemented player tracking provider.
const providers = {
  demo: () => ({
    visible: true,
    name: 'The Sunken Archive',
    badge: 'DEMO',
    area: 'The Drowned Reliquary',
    size: '~1,180 × 840 units',
    seed: 'SIM-7F2A-91',
    status: 'SIMULATED',
    revealed: '42%',
    unexplored: '58%'
  }),
  empty: () => ({
    visible: false,
    name: 'Unmapped Area',
    badge: 'EMPTY',
    area: 'No geometry loaded',
    size: '—',
    seed: '—',
    status: 'EMPTY',
    revealed: '0%',
    unexplored: '100%'
  })
};

export function createGeometryProvider(registry = providers) {
  return {
    async load(id) {
      if (id === 'poe2radar') {
        const responses = await Promise.all([
          fetch('/terrain', { cache: 'no-store' }),
          fetch('/state', { cache: 'no-store' }),
          fetch('/entities?limit=2000', { cache: 'no-store' }),
          fetch('/landmarks', { cache: 'no-store' })
        ]);
        for (const response of responses) {
          if (!response.ok) throw new Error(`Local API returned ${response.status}`);
        }
        const [terrain, state, entities, landmarks] = await Promise.all(responses.map(r => r.json()));
        if (!terrain.available) throw new Error('Terrain is unavailable; enter a game area first');
        if (Number(terrain.areaHash) !== Number(state.areaHash)) {
          throw new Error('Area changed while loading; retrying with a fresh snapshot');
        }
        return {
          live: true,
          visible: false,
          name: state.areaName || 'Path of Exile 2 area',
          badge: 'LIVE GRID',
          area: state.areaName || state.areaCode || 'Unknown area',
          areaAct: state.areaAct,
          size: `${terrain.width} × ${terrain.height} grid cells`,
          seed: `AREA ${terrain.areaHash}`,
          status: 'CLIENT GRID · VALIDATION PENDING',
          revealed: 'Unknown',
          unexplored: 'Unknown',
          width: terrain.width,
          height: terrain.height,
          areaHash: terrain.areaHash,
          player: terrain.player,
          walkable: terrain.walkable,
          exits: entities.filter(e => e.category === 'Transition'),
          landmarks
        };
      }
      const provider = registry[id] || registry.empty;
      return provider();
    }
  };
}
