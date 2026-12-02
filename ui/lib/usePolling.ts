import { useRouter } from "next/navigation";
import { useCallback, useEffect, useState } from "react";
import { api, UnauthorizedError } from "./api";

export function usePolling<T>(path: string | null, intervalMs = 10000) {
  const router = useRouter();
  const [data, setData] = useState<T | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [tick, setTick] = useState(0);

  useEffect(() => {
    if (!path) return;
    let active = true;

    const load = async () => {
      try {
        const result = await api<T>(path);
        if (active) {
          setData(result);
          setError(null);
        }
      } catch (e) {
        if (!active) return;
        if (e instanceof UnauthorizedError) router.replace("/login");
        else setError(e instanceof Error ? e.message : "Request failed.");
      }
    };

    void load();
    const timer = setInterval(load, intervalMs);
    return () => {
      active = false;
      clearInterval(timer);
    };
  }, [path, intervalMs, router, tick]);

  const reload = useCallback(() => setTick((t) => t + 1), []);
  return { data, setData, error, reload };
}
