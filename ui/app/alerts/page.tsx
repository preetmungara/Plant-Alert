"use client";

import Link from "next/link";
import { useState } from "react";
import { usePolling } from "@/lib/usePolling";
import { ago, describe, type Alert } from "@/lib/types";

export default function AlertList() {
  const [all, setAll] = useState(false);
  const { data, error } = usePolling<Alert[]>(all ? "/api/alerts" : "/api/alerts?status=Open");

  return (
    <>
      <h1>Alerts</h1>
      <label>
        <input type="checkbox" checked={all} onChange={(e) => setAll(e.target.checked)} /> Show acknowledged too
      </label>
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
