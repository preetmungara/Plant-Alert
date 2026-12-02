"use client";

import Link from "next/link";
import { useState } from "react";
import Badge from "@/components/Badge";
import { usePolling } from "@/lib/usePolling";
import { units, type Alert } from "@/lib/types";

export default function AlertList() {
  const [status, setStatus] = useState("Open");
  const { data, error } = usePolling<Alert[]>(status ? `/api/alerts?status=${status}` : "/api/alerts");

  return (
    <>
      <h1>Alerts</h1>
      <div className="toolbar">
        <label htmlFor="status">Status</label>
        <select id="status" value={status} onChange={(e) => setStatus(e.target.value)}>
          <option value="Open">Open</option>
          <option value="Acknowledged">Acknowledged</option>
          <option value="">All</option>
        </select>
      </div>
      {error && (
        <p role="alert" className="error">
          {error}
        </p>
      )}
      {!data && !error && <p className="muted">Loading...</p>}
      {data && data.length === 0 && <p className="muted">No alerts.</p>}
      {data && data.length > 0 && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th scope="col">Alert</th>
                <th scope="col">Machine</th>
                <th scope="col">Metric</th>
                <th scope="col">Value / limit</th>
                <th scope="col">Severity</th>
                <th scope="col">Status</th>
                <th scope="col">Raised</th>
              </tr>
            </thead>
            <tbody>
              {data.map((a) => (
                <tr key={a.id}>
                  <td>
                    <Link href={`/alerts/${a.id}`}>#{a.id}</Link>
                  </td>
                  <td>{a.machineName}</td>
                  <td>{a.metric}</td>
                  <td>
                    {a.value} / {a.limit} {units[a.metric]}
                  </td>
                  <td>
                    <Badge text={a.severity} />
                  </td>
                  <td>
                    <Badge text={a.status} />
                  </td>
                  <td>{new Date(a.createdAt).toLocaleString()}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  );
}
