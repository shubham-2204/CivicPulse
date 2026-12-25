import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import type { Page } from '@playwright/test';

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

export async function stubCatalogue(page: Page, overrides?: JsonObject): Promise<void> {
  await page.route('**/api/v1/catalogue', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(catalogueBody(overrides)),
    });
  });
}
