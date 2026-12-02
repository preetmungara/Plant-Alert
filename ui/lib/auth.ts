import { useSyncExternalStore } from "react";

export type Session = {
  token: string;
  username: string;
  role: "Operator" | "Supervisor";
  expiresAt: string;
};

const storageKey = "plantalert.session";
const listeners = new Set<() => void>();

function parse(raw: string | null): Session | null {
  if (!raw) return null;
  try {
    const session = JSON.parse(raw) as Session;
    return new Date(session.expiresAt) > new Date() ? session : null;
  } catch {
    return null;
  }
}

function subscribe(listener: () => void) {
  listeners.add(listener);
  window.addEventListener("storage", listener);
  return () => {
    listeners.delete(listener);
    window.removeEventListener("storage", listener);
  };
}

function notify() {
  listeners.forEach((listener) => listener());
}

export function getSession(): Session | null {
  return parse(localStorage.getItem(storageKey));
}

export function saveSession(session: Session) {
  localStorage.setItem(storageKey, JSON.stringify(session));
  notify();
}

export function clearSession() {
  localStorage.removeItem(storageKey);
  notify();
}

export function useSession(): Session | null {
  const raw = useSyncExternalStore(
    subscribe,
    () => localStorage.getItem(storageKey),
    () => null,
  );
  return parse(raw);
}
