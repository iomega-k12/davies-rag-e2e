import { cleanup } from '@testing-library/react';
import { afterEach, beforeEach, vi } from 'vitest';

// The simulated browser has no layout and no dialogs, so these parts are replaced by the simplest that works.
Element.prototype.scrollIntoView = () => {};
window.matchMedia ??= () => ({ matches: false });
HTMLDialogElement.prototype.showModal = function showModal() { this.open = true; };
HTMLDialogElement.prototype.close = function close() { this.open = false; };

// A test that forgets to replace the network fails instead of calling a real server.
beforeEach(() => vi.stubGlobal('fetch', vi.fn(() => { throw new Error('This test has no reply for a request.'); })));

afterEach(() => {
  cleanup();
  sessionStorage.clear();
  localStorage.clear();
});
