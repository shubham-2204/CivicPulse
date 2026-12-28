import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import type { Page } from '@playwright/test';
import type { CommunityListView } from '../../src/app/core/contracts/community';
import type { MyComplaintsView } from '../../src/app/core/contracts/complaints';
import type { ReverseGeocodeView, ZonesView } from '../../src/app/core/contracts/locations';
import type { ProfileView } from '../../src/app/core/contracts/profile';

type JsonObject = Record<string, unknown>;

export interface SessionUser {
  displayName: string;
  role: string;
  landingPath: string;
}

export interface SessionOptions {
  authenticated?: boolean;
  language?: 'en' | 'hi';
  user?: SessionUser | null;
  overrides?: JsonObject;
}

export const citizenUser: SessionUser = {
  displayName: 'Citizen',
  role: 'CITIZEN',
  landingPath: '/community',
};

export const officerUser: SessionUser = {
  displayName: 'Desk Officer',
  role: 'OFFICER',
  landingPath: '/officer/dashboard',
};

export const administratorUser: SessionUser = {
  displayName: 'Admin',
  role: 'ADMINISTRATOR',
  landingPath: '/admin/dashboard',
};

function loadGolden<T>(snapshotName: string): T {
  const fileName = snapshotName.endsWith('.json') ? snapshotName : `${snapshotName}.json`;
  const path = join(findGoldenDirectory(), fileName);
  return JSON.parse(readFileSync(path, 'utf8')) as T;
}

function findGoldenDirectory(): string {
  let directory = process.cwd();
  for (let i = 0; i < 12; i++) {
    const candidate = join(directory, 'contracts', 'golden');
    if (
      existsSync(join(directory, 'global.json')) &&
      existsSync(join(candidate, 'health.get.json'))
    ) {
      return candidate;
    }

    const parent = dirname(directory);
    if (parent === directory) {
      break;
    }
    directory = parent;
  }

  throw new Error('contracts/golden was not found above process.cwd() (looked for global.json).');
}

export function sessionBody(options: SessionOptions = {}): JsonObject {
  const user =
    options.user === undefined
      ? options.authenticated === false
        ? null
        : citizenUser
      : options.user;
  const authenticated = options.authenticated ?? user !== null;
  const snapshot = loadGolden<JsonObject>(
    authenticated ? 'session.citizen.get.json' : 'session.visitor.get.json',
  );
  const body: JsonObject = {
    ...structuredClone(snapshot),
    authenticated,
    user: authenticated ? (user ?? citizenUser) : null,
    preferences: {
      ...((snapshot.preferences as JsonObject | undefined) ?? {}),
      language: options.language ?? 'en',
    },
  };
  return options.overrides ? { ...body, ...options.overrides } : body;
}

export function catalogueBody(overrides?: JsonObject): JsonObject {
  const snapshot = structuredClone(loadGolden<JsonObject>('catalogue.get.json'));
  return overrides ? { ...snapshot, ...overrides } : snapshot;
}

export async function stubSession(page: Page, options: SessionOptions = {}): Promise<void> {
  await page.route('**/api/v1/session', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(sessionBody(options)),
    });
  });
}

const homeLocation = { lat: 26.9124, lon: 75.7873 } as const;

async function stubJson(page: Page, url: string | RegExp, body: unknown): Promise<void> {
  await page.route(url, (route) => route.fulfill({ json: body }));
}

export async function stubProfile(page: Page): Promise<void> {
  const profile = {
    displayName: citizenUser.displayName,
    email: 'citizen@example.com',
    role: 'CITIZEN',
    memberSince: '2026-01-01T00:00:00Z',
    dateOfBirth: null,
    phone: null,
    address: null,
    city: null,
    postalCode: null,
    neighbourhood: null,
    homeLatitude: homeLocation.lat,
    homeLongitude: homeLocation.lon,
    language: 'en',
    theme: 'light',
  } satisfies ProfileView;
  await stubJson(page, '**/api/v1/profile', profile);
}

export async function stubZones(page: Page): Promise<void> {
  const zones = {
    zones: [],
    other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
  } satisfies ZonesView;
  await stubJson(page, '**/api/v1/zones', zones);
}

export async function stubReverseGeocode(page: Page): Promise<void> {
  const location = {
    source: 'EXTERNAL',
    address: 'Nirman Nagar, Jaipur',
    nearestLocality: null,
    ...homeLocation,
  } satisfies ReverseGeocodeView;
  await stubJson(page, '**/api/v1/locations/reverse**', location);
}

export async function stubEmptyCommunityFeed(page: Page, radiusKm = 5): Promise<void> {
  const golden = loadGolden<CommunityListView>('community.map.get.json');
  const feed = {
    ...golden,
    area: { ...golden.area, radiusKm },
    items: [],
  } satisfies CommunityListView;
  await stubJson(page, '**/api/v1/community/feed**', feed);
}

export async function stubMyComplaints(page: Page): Promise<void> {
  const complaints = loadGolden<MyComplaintsView>('me.complaints.get.json');
  await stubJson(page, /\/api\/v1\/me\/complaints(\?.*)?$/, complaints);
}

export async function stubCatalogue(page: Page, overrides?: JsonObject): Promise<void> {
  await page.route('**/api/v1/catalogue', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(catalogueBody(overrides)),
    });
  });
}
