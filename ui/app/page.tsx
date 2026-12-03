"use client";

import Link from "next/link";
import { usePolling } from "@/lib/usePolling";
import { describe, type Alert, type MachineSummary } from "@/lib/types";

export default function Dashboard() {
  const machines = usePolling<MachineSummary[]>("/api/machines");
  const alerts = usePolling<Alert[]>("/api/alerts?status=Open");
  const error = machines.error ?? alerts.error;

  if (error) return <p role="alert" className="error">{error}</p>;
  if (!machines.data || !alerts.data) return <p className="muted">Loading...</p>;

  const open = alerts.data.map((a) => ({ ...a, rank: a.severity === "Critical" ? 0 : 1 }));
  const rows = machines.data
    .map(({ machine, latest }) => {
      const mine = open.filter((a) => a.machineId === machine.id).sort((a, b) => a.rank - b.rank);
      return { machine, status: latest?.status, worst: mine[0], more: mine.length - 1 };
    })
    .sort((a, b) => Number(!!b.worst) - Number(!!a.worst));
  const failing = rows.filter((r) => r.worst).length;

  return (
    <>
      <h1>{failing === 0 ? "All machines OK" : `${failing} ${failing === 1 ? "machine needs" : "machines need"} attention`}</h1>
      <ul className="list">
        {rows.map(({ machine, status, worst, more }) => (
          <li key={machine.id}>
            <Link href={`/alerts?machine=${machine.id}`}><strong>{machine.name}</strong></Link>
            {worst ? (
              <Link href={`/alerts/${worst.id}`} className={worst.severity === "Critical" ? "crit" : "warn"}>
                {describe(worst)}
                {more > 0 && ` (+${more} more)`}
              </Link>
            ) : (
              <span className="muted">{status === "Idle" ? "Idle" : "OK"}</span>
            )}
          </li>
        ))}
      </ul>
    </>
  );
}
