"use client";

import { useRef, useState, type FormEvent } from "react";
import { api } from "@/lib/api";
import { useSession } from "@/lib/auth";
import { units, type Machine, type MachineSummary, type Metric } from "@/lib/types";
import { usePolling } from "@/lib/usePolling";

const metrics: Metric[] = ["Temperature", "Pressure", "Speed"];
const empty: Record<string, string> = { name: "", type: "" };
metrics.forEach((m) => {
  empty[`min${m}`] = "";
  empty[`max${m}`] = "";
});

export default function Machines() {
  const session = useSession();
  const { data, error, reload } = usePolling<MachineSummary[]>("/api/machines");
  const [editing, setEditing] = useState<number | null>(null);
  const [form, setForm] = useState(empty);
  const [formError, setFormError] = useState<string | null>(null);
  const dialog = useRef<HTMLDialogElement>(null);

  if (session && session.role !== "Supervisor") return <p className="muted">Supervisors only.</p>;

  const set = (key: string, value: string) => setForm((f) => ({ ...f, [key]: value }));

  function open(machine?: Machine) {
    setEditing(machine?.id ?? null);
    setForm(machine ? Object.fromEntries(Object.keys(empty).map((key) => [key, String(machine[key as keyof Machine])])) : empty);
    setFormError(null);
    dialog.current?.showModal();
  }

  function close() {
    dialog.current?.close();
    setEditing(null);
  }

  async function submit(event: FormEvent) {
    event.preventDefault();
    const body = Object.fromEntries(Object.entries(form).map(([key, value]) => [key, key === "name" || key === "type" ? value : Number(value)]));
    try {
      await api<Machine>(editing ? `/api/machines/${editing}` : "/api/machines", { method: editing ? "PUT" : "POST", body: JSON.stringify(body) });
      close();
      reload();
    } catch (e) {
      setFormError(e instanceof Error ? e.message : "Request failed.");
    }
  }

  async function retire(machine: Machine) {
    if (!confirm(`Retire ${machine.name}? Its history is kept.`)) return;
    try {
      await api<Machine>(`/api/machines/${machine.id}`, { method: "DELETE" });
      reload();
    } catch (e) {
      alert(e instanceof Error ? e.message : "Request failed.");
    }
  }

  return (
    <>
      <h1>Machines</h1>
      <p>
        <button type="button" onClick={() => open()}>Add machine</button>
      </p>
      {error && <p role="alert" className="error">{error}</p>}
      {!data && !error && <p className="muted">Loading...</p>}
      {data && (
        <table>
          <thead>
            <tr>
              <th scope="col">Name</th>
              <th scope="col">Type</th>
              {metrics.map((m) => (
                <th key={m} scope="col">{m} ({units[m]})</th>
              ))}
              <th scope="col"></th>
            </tr>
          </thead>
          <tbody>
            {data.map(({ machine }) => (
              <tr key={machine.id}>
                <td>{machine.name}</td>
                <td>{machine.type}</td>
                {metrics.map((m) => (
                  <td key={m}>{machine[`min${m}` as keyof Machine]} to {machine[`max${m}` as keyof Machine]}</td>
                ))}
                <td>
                  <button type="button" onClick={() => open(machine)}>Edit</button> <button type="button" onClick={() => retire(machine)}>Retire</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <dialog ref={dialog} aria-label={editing ? "Edit machine" : "Add machine"}>
        <form onSubmit={submit}>
          <h2>{editing ? "Edit machine" : "Add machine"}</h2>
          <label htmlFor="name">Name</label>
          <input id="name" required maxLength={50} value={form.name} onChange={(e) => set("name", e.target.value)} />
          <label htmlFor="type">Type</label>
          <input id="type" required maxLength={50} value={form.type} onChange={(e) => set("type", e.target.value)} />
          <table>
            <thead>
              <tr>
                <th scope="col">Limit</th>
                <th scope="col">Min</th>
                <th scope="col">Max</th>
              </tr>
            </thead>
            <tbody>
              {metrics.map((m) => (
                <tr key={m}>
                  <td>{m} ({units[m]})</td>
                  <td><input type="number" step="any" required aria-label={`${m} minimum`} value={form[`min${m}`]} onChange={(e) => set(`min${m}`, e.target.value)} /></td>
                  <td><input type="number" step="any" required aria-label={`${m} maximum`} value={form[`max${m}`]} onChange={(e) => set(`max${m}`, e.target.value)} /></td>
                </tr>
              ))}
            </tbody>
          </table>
          {formError && <p role="alert" className="error">{formError}</p>}
          <p>
            <button type="submit">Save</button> <button type="button" onClick={close}>Cancel</button>
          </p>
        </form>
      </dialog>
    </>
  );
}
