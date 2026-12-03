import { getSession } from "./auth";

export const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5117";

export class UnauthorizedError extends Error {}

async function request<T>(path: string, init: RequestInit): Promise<T> {
  const token = getSession()?.token;
  const response = await fetch(`${apiUrl}${path}`, {
    ...init,
    cache: "no-store",
    headers: {
      ...(init.body ? { "Content-Type": "application/json" } : {}),
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
  });

  if (response.status === 401) throw new UnauthorizedError("Unauthorized");
  if (response.status === 403) throw new Error("You do not have permission for this action.");
  if (!response.ok) {
    const text = (await response.text()).replace(/^"|"$/g, "");
    throw new Error(text || `Request failed (${response.status})`);
  }
  return response.json() as Promise<T>;
}

const inflight = new Map<string, Promise<unknown>>();

export function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  if (init.method && init.method !== "GET") return request<T>(path, init);
  const pending = inflight.get(path) as Promise<T> | undefined;
  if (pending) return pending;
  const call = request<T>(path, init).finally(() => inflight.delete(path));
  inflight.set(path, call);
  return call;
}
