"use client";

import Link from "next/link";
import Badge from "@/components/Badge";
import { usePolling } from "@/lib/usePolling";
import { units, type Machine, type MachineSummary, type Telemetry } from "@/lib/types";

function readings(machine: Machine, latest: Telemetry | null) {
  return [
    { label: "Temperature", unit: units.Temperature, value: latest?.temperature, min: machine.minTemperature, max: machine.maxTemperature },
    { label: "Pressure", unit: units.Pressure, value: latest?.pressure, min: machine.minPressure, max: machine.maxPressure },
    { label: "Speed", unit: units.Speed, value: latest?.speed, min: machine.minSpeed, max: machine.maxSpeed },
  ];
}

export default function Dashboard() {
  const { data, error } = usePolling<MachineSummary[]>("/api/machines");

  return (
    <>
      <h1>Machine dashboard</h1>
      {error && (
        <p role="alert" className="error">
          {error}
        </p>
      )}
      {!data && !error && <p className="muted">Loading...</p>}
      <div className="grid">
        {data?.map(({ machine, latest, openAlerts }) => (
          <section key={machine.id} className="card" aria-labelledby={`machine-${machine.id}`}>
            <div className="card-head">
              <h2 id={`machine-${machine.id}`}>{machine.name}</h2>
              {latest ? <Badge text={latest.status} /> : <span className="badge">No data</span>}
            </div>
            <p className="muted">{machine.type}</p>
            <ul className="metrics">
              {readings(machine, latest).map((r) => {
                const outOfRange = r.value !== undefined && (r.value < r.min || r.value > r.max);
                return (
                  <li key={r.label}>
                    <span>{r.label}</span>
                    <span className={outOfRange ? "bad" : undefined}>
                      {r.value === undefined ? "-" : `${r.value} ${r.unit}`}
                      {outOfRange && " (out of range)"}
                      <span className="muted">
                        {" "}
                        [{r.min}-{r.max}]
                      </span>
                    </span>
                  </li>
                );
              })}
            </ul>
            <p>
              <Link href="/alerts">
                {openAlerts} open {openAlerts === 1 ? "alert" : "alerts"}
              </Link>
            </p>
            {latest && <p className="muted">Updated {new Date(latest.timestamp).toLocaleTimeString()}</p>}
          </section>
        ))}
      </div>
    </>
  );
}
