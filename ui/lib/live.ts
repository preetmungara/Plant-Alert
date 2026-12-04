import { fetchEventSource } from "@microsoft/fetch-event-source";
import { apiUrl } from "./api";
import { getSession } from "./auth";

class Unauthorized extends Error {}

const listeners = new Set<() => void>();
let stream: AbortController | null = null;

function connect() {
  stream = new AbortController();
  fetchEventSource(`${apiUrl}/api/events`, {
    headers: { Authorization: `Bearer ${getSession()?.token ?? ""}` },
    signal: stream.signal,
    openWhenHidden: true,
    onopen: async (response) => {
      if (response.status === 401) throw new Unauthorized();
    },
    onmessage: (message) => {
      if (message.event === "changed") listeners.forEach((notify) => notify());
    },
    onerror: (error) => {
      if (error instanceof Unauthorized) throw error;
    },
  }).catch(() => {});
}

export function onChange(listener: () => void) {
  listeners.add(listener);
  if (!stream) connect();
  return () => {
    listeners.delete(listener);
    if (listeners.size === 0) {
      stream?.abort();
      stream = null;
    }
  };
}
