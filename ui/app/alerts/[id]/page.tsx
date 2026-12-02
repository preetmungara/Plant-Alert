"use client";

import Link from "next/link";
import { useParams } from "next/navigation";
import { useState, type FormEvent } from "react";
import Badge from "@/components/Badge";
import { api, UnauthorizedError } from "@/lib/api";
import { useSession } from "@/lib/auth";
import { units, type Alert, type MaintenanceRecord } from "@/lib/types";
import { usePolling } from "@/lib/usePolling";

function message(e: unknown) {
  if (e instanceof UnauthorizedError) return "Session expired. Log in again.";
  return e instanceof Error ? e.message : "Request failed.";
}

function MaintenancePanel({ machineId }: { machineId: number }) {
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
    <section aria-labelledby="maintenance-heading">
      <h2 id="maintenance-heading">Maintenance records</h2>
      {error && (
        <p role="alert" className="error">
          {error}
        </p>
      )}
      {data && data.length === 0 && <p className="muted">No maintenance recorded for this machine.</p>}
      {data && data.length > 0 && (
        <ul>
          {data.map((r) => (
            <li key={r.id}>
              {r.description}{" "}
              <span className="muted">
                - {r.performedBy}, {new Date(r.performedAt).toLocaleString()}
              </span>
            </li>
          ))}
        </ul>
      )}
      {session?.role === "Supervisor" ? (
        <form onSubmit={submit}>
          <label htmlFor="description">Log maintenance</label>
          <textarea
            id="description"
            required
            maxLength={200}
            rows={3}
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
          {formError && (
            <p role="alert" className="error">
              {formError}
            </p>
          )}
          <p>
            <button type="submit" disabled={busy}>
              {busy ? "Saving..." : "Save record"}
            </button>
          </p>
        </form>
      ) : (
        <p className="muted">Only supervisors can log maintenance.</p>
      )}
    </section>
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
        <Link href="/alerts">&larr; All alerts</Link>
      </p>
      <h1>Alert #{id}</h1>
      {error && (
        <p role="alert" className="error">
          {error}
        </p>
      )}
      {!alert && !error && <p className="muted">Loading...</p>}
      {alert && (
        <>
          <dl className="details">
            <dt>Machine</dt>
            <dd>{alert.machineName}</dd>
            <dt>Metric</dt>
            <dd>{alert.metric}</dd>
            <dt>Value</dt>
            <dd>
              {alert.value} {units[alert.metric]} (limit {alert.limit})
            </dd>
            <dt>Severity</dt>
            <dd>
              <Badge text={alert.severity} />
            </dd>
            <dt>Status</dt>
            <dd>
              <Badge text={alert.status} />
            </dd>
            <dt>Raised</dt>
            <dd>{new Date(alert.createdAt).toLocaleString()}</dd>
            {alert.acknowledgedBy && (
              <>
                <dt>Acknowledged</dt>
                <dd>
                  by {alert.acknowledgedBy}
                  {alert.acknowledgedAt && ` at ${new Date(alert.acknowledgedAt).toLocaleString()}`}
                </dd>
              </>
            )}
          </dl>
          {alert.status === "Open" && (
            <button type="button" onClick={acknowledge} disabled={busy}>
              {busy ? "Acknowledging..." : "Acknowledge"}
            </button>
          )}
          {actionError && (
            <p role="alert" className="error">
              {actionError}
            </p>
          )}
          <MaintenancePanel machineId={alert.machineId} />
        </>
      )}
    </>
  );
}
