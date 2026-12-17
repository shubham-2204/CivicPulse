/**
 * Minimal Leaflet surface for component tests that import map wrappers later.
 * Real Leaflet stays out of unit tests (IMP-101).
 */
export class LeafletMapStub {
  private readonly handlers = new Map<string, Set<(...args: unknown[]) => void>>();

  setView(): this {
    return this;
  }

  on(event: string, handler: (...args: unknown[]) => void): this {
    const set = this.handlers.get(event) ?? new Set();
    set.add(handler);
    this.handlers.set(event, set);
    return this;
  }

  off(event: string, handler?: (...args: unknown[]) => void): this {
    if (!handler) {
      this.handlers.delete(event);
      return this;
    }
    this.handlers.get(event)?.delete(handler);
    return this;
  }

  remove(): void {
    this.handlers.clear();
  }
}

export function createLeafletStub(): { map: () => LeafletMapStub } {
  return {
    map: () => new LeafletMapStub(),
  };
}
