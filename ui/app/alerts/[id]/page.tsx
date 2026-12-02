"use client";

import Link from "next/link";
import { useParams } from "next/navigation";
import { useState, type FormEvent } from "react";
import { api, UnauthorizedError } from "@/lib/api";
import { useSession } from "@/lib/auth";
import { ago, describe, type Alert, type MaintenanceRecord } from "@/lib/types";
import { usePolling } from "@/lib/usePolling";

function message(e: unknown) {
  if (e instanceof UnauthorizedError) return "Session expired. Log in again.";
  return e instanceof Error ? e.message : "Request failed.";
}

function Maintenance({ machineId }: { machineId: number }) {
  const session = useSession();
  const { data, error, reload } = usePolling<MaintenanceRecord[]>(`/api/maintenance?machineId=${machineId}`);
  const [description, setDescription] = useState("");
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setFormError(null);
    try {
      await api<MaintenanceRecord>("/api/maintenance", {
        method: "POST",
        body: JSON.stringify({ machineId, description }),
      });
      setDescription("");
      reload();
    } catch (e) {
      setFormError(message(e));
    }
    setBusy(false);
  }

  return (
    <>
      <h2>Maintenance history</h2>
      {error && <p role="alert" className="error">{error}</p>}
      {data?.length === 0 && <p className="muted">None yet.</p>}
      <ul className="list">
        {data?.slice(0, 5).map((r) => (
          <li key={r.id}>
            {r.description}
            <span className="muted">{r.performedBy}, {ago(r.performedAt)}</span>
          </li>
        ))}
      </ul>
      {session?.role === "Supervisor" && (
        <form onSubmit={submit}>
          <label htmlFor="description">Log maintenance</label>
          <textarea id="description" required maxLength={200} rows={3} value={description} onChange={(e) => setDescription(e.target.value)} />
          {formError && <p role="alert" className="error">{formError}</p>}
          <p>
            <button type="submit" disabled={busy}>{busy ? "Saving..." : "Save"}</button>
          </p>
        </form>
      )}
    </>
  );
}

export default function AlertDetail() {
  const { id } = useParams<{ id: string }>();
  const { data: alert, setData, error } = usePolling<Alert>(`/api/alerts/${id}`);
  const [actionError, setActionError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function acknowledge() {
    setBusy(true);
    setActionError(null);
    try {
      setData(await api<Alert>(`/api/alerts/${id}/acknowledge`, { method: "POST" }));
    } catch (e) {
      setActionError(message(e));
    }
    setBusy(false);
  }

  return (
    <>
      <p>
        <Link href="/alerts">All alerts</Link>
      </p>
      {error && <p role="alert" className="error">{error}</p>}
      {!alert && !error && <p className="muted">Loading...</p>}
      {alert && (
        <>
          <h1>{alert.machineName}: {describe(alert)}</h1>
          <p>
            <span className={alert.severity === "Critical" ? "crit" : "warn"}>{alert.severity}</span>
            <span className="muted">, raised {ago(alert.createdAt)}</span>
          </p>
          {alert.status === "Open" ? (
            <button type="button" onClick={acknowledge} disabled={busy}>{busy ? "Acknowledging..." : "Acknowledge"}</button>
          ) : (
            <p>Acknowledged by {alert.acknowledgedBy}{alert.acknowledgedAt && `, ${ago(alert.acknowledgedAt)}`}</p>
          )}
          {actionError && <p role="alert" className="error">{actionError}</p>}
          <Maintenance machineId={alert.machineId} />
        </>
      )}
    </>
  );
}
