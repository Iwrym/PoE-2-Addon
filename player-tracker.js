// Standalone simulated tracking provider. It emits coordinates only; it has
// no access to the map geometry or game process.
export function startSimulatedPlayer(onPosition, { intervalMs = 90 } = {}) {
  let tick = 0;
  let previous;
  const timer = setInterval(() => {
    tick += 0.027;
    const x = 501 + Math.sin(tick) * 10;
    const y = 352 + Math.cos(tick * 0.8) * 7;
    const heading = previous ? Math.atan2(y - previous.y, x - previous.x) * 180 / Math.PI : -90;
    onPosition({ x, y, heading });
    previous = { x, y };
  }, intervalMs);
  return () => clearInterval(timer);
}

// Reads the base application's same-origin, read-only local player endpoint.
// Polls sequentially so slow client ticks never pile up overlapping requests.
export function startPoe2Player(onPosition, { intervalMs = 100 } = {}) {
  let stopped = false;
  let timer;
  let previous;
  const poll = async () => {
    try {
      const response = await fetch('/player', { cache: 'no-store' });
      if (!response.ok) throw new Error(`Local API returned ${response.status}`);
      const player = await response.json();
      if (player.inGame) {
        const sameArea = previous?.areaHash === player.areaHash;
        const heading = sameArea && (player.x !== previous.x || player.y !== previous.y)
          ? Math.atan2(player.y - previous.y, player.x - previous.x) * 180 / Math.PI
          : previous?.heading ?? -90;
        onPosition({ x: player.x, y: player.y, areaHash: player.areaHash, heading });
        previous = { x: player.x, y: player.y, areaHash: player.areaHash, heading };
      }
    } catch {
      // A temporary loading transition is normal. The UI retains its latest position.
    }
    if (!stopped) timer = setTimeout(poll, intervalMs);
  };
  void poll();
  return () => { stopped = true; clearTimeout(timer); };
}
