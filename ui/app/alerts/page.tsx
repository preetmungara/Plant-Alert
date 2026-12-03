"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { Suspense, useState } from "react";
import { usePolling } from "@/lib/usePolling";
import { ago, describe, type Alert, type MachineSummary } from "@/lib/types";

function AlertList() {
  const router = useRouter();
  const machine = useSearchParams().get("machine") ?? "";
  const [all, setAll] = useState(false);
  const [severity, setSeverity] = useState("");
  const machines = usePolling<MachineSummary[]>("/api/machines");
  const query = new URLSearchParams();
  if (!all) query.set("status", "Open");
  if (machine) query.set("machineId", machine);
  const { data: loaded, error } = usePolling<Alert[]>(`/api/alerts?${query}`);
  const data = loaded && (severity ? loaded.filter((a) => a.severity === severity) : loaded);

  return (
    <>
      <h1>Alerts</h1>
      <div className="filters">
        <label>
          Machine
          <select value={machine} onChange={(e) => router.replace(e.target.value ? `/alerts?machine=${e.target.value}` : "/alerts")}>
            <option value="">All machines</option>
            {machines.data?.map(({ machine: m }) => (
              <option key={m.id} value={m.id}>{m.name}</option>
            ))}
          </select>
        </label>
        <label>
          Severity
          <select value={severity} onChange={(e) => setSeverity(e.target.value)}>
            <option value="">All severities</option>
            <option value="Critical">Critical</option>
            <option value="Warning">Warning</option>
          </select>
        </label>
        <label>
          <input type="checkbox" checked={all} onChange={(e) => setAll(e.target.checked)} /> Show acknowledged too
        </label>
      </div>
      {error && <p role="alert" className="error">{error}</p>}
      {!data && !error && <p className="muted">Loading...</p>}
      {data && data.length === 0 && <p className="muted">No alerts.</p>}
      {data && data.length > 0 && (
        <table>
          <thead>
            <tr>
              <th scope="col">Machine</th>
              <th scope="col">Problem</th>
              <th scope="col">Severity</th>
              <th scope="col">When</th>
            </tr>
          </thead>
          <tbody>
            {data.map((a) => (
              <tr key={a.id}>
                <td>{a.machineName}</td>
                <td>
                  <Link href={`/alerts/${a.id}`}>{describe(a)}</Link>
                </td>
                <td className={a.status === "Acknowledged" ? "muted" : a.severity === "Critical" ? "crit" : "warn"}>
                  {a.status === "Acknowledged" ? "Acknowledged" : a.severity}
                </td>
                <td className="muted">{ago(a.createdAt)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  );
}

export default function AlertsPage() {
  return (
    <Suspense>
      <AlertList />
    </Suspense>
  );
}
