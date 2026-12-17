import { loadGoldenJson } from '../../../testing/golden';
import type { HealthResponse } from './health';

describe('golden health.get fixture', () => {
  it('loads the shared health.get golden fixture', () => {
    const health = loadGoldenJson<HealthResponse>('health.get');
    expect(health.status).toBe('UP');
  });

  it('matches the hand-written HealthResponse contract', () => {
    const health = loadGoldenJson<HealthResponse>('health.get');
    expect(health).toEqual({ status: 'UP' });
  });
});
