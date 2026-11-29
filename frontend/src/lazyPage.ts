import { lazy, type ComponentType } from 'react';

const RELOAD_KEY = 'dollarshark-reloaded-for-new-version';

function readFlag(): boolean {
  try { return sessionStorage.getItem(RELOAD_KEY) === '1'; } catch { return false; }
}
function writeFlag(value: boolean) {
  try {
    if (value) sessionStorage.setItem(RELOAD_KEY, '1');
    else sessionStorage.removeItem(RELOAD_KEY);
  } catch { /* storage unavailable (private mode): fine */ }
}

/**
 * React.lazy for pages: each page downloads only when it's first opened.
 * After a deploy, an already-open tab may ask for an old file that no longer exists; then reload once to get the new version.
 */
// eslint-disable-next-line @typescript-eslint/no-explicit-any
export function lazyPage<T extends ComponentType<any>>(load: () => Promise<{ default: T }>) {
  return lazy(async () => {
    try {
      const module = await load();
      writeFlag(false);
      return module;
    } catch (error) {
      if (!readFlag()) {
        writeFlag(true);
        window.location.reload();
        return new Promise<{ default: T }>(() => { /* the page is reloading */ });
      }
      throw error;
    }
  });
}
