"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { api } from "@/lib/api";
import { useSession } from "@/lib/auth";
import { describe, type Alert } from "@/lib/types";

type Toast = { key: number; tone: "crit" | "warn"; label: string; text: string; href: string };

let nextKey = 0;

const visibleMs = 8000;
const maxToasts = 3;

export default function Toasts() {
  const token = useSession()?.token;
  const [toasts, setToasts] = useState<Toast[]>([]);

  useEffect(() => {
    if (!token) return;
    let seen: Set<number> | null = null;

    const show = (added: Toast[]) => {
      setToasts((current) => [...current, ...added]);
      setTimeout(() => setToasts((current) => current.filter((t) => !added.includes(t))), visibleMs);
    };

    const check = async () => {
      try {
        const open = await api<Alert[]>("/api/alerts?status=Open");
        document.title = open.length ? `(${open.length}) Plant Alert` : "Plant Alert";
        const before = seen;
        seen = new Set(open.map((a) => a.id));
        if (!before) {
          if (open.length) show([{ key: nextKey++, tone: "warn", label: "Open alerts", text: `${open.length} waiting for you`, href: "/alerts" }]);
          return;
        }
        const fresh = open
          .filter((a) => !before.has(a.id))
          .sort((a, b) => Number(b.severity === "Critical") - Number(a.severity === "Critical"));
        const added: Toast[] = fresh.slice(0, maxToasts).map((a) => ({
          key: nextKey++,
          tone: a.severity === "Critical" ? "crit" : "warn",
          label: a.severity,
          text: `${a.machineName}: ${describe(a)}`,
          href: `/alerts/${a.id}`,
        }));
        if (fresh.length > maxToasts) {
          added.push({ key: nextKey++, tone: "warn", label: "More", text: `+${fresh.length - maxToasts} more new alerts`, href: "/alerts" });
        }
        if (added.length) show(added);
      } catch {}
    };

    void check();
    const timer = setInterval(check, 10000);
    return () => {
      clearInterval(timer);
      document.title = "Plant Alert";
    };
  }, [token]);

  return (
    <div className="toasts" aria-live="polite">
      {toasts.map((t) => (
        <Link key={t.key} href={t.href} className={`toast ${t.tone}`}>
          <strong className={t.tone}>{t.label}</strong> {t.text}
        </Link>
      ))}
    </div>
  );
}
