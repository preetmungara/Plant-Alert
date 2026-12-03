export type MachineStatus = "Running" | "Idle" | "Fault";
export type Metric = "Temperature" | "Pressure" | "Speed";
export type AlertSeverity = "Warning" | "Critical";
export type AlertStatus = "Open" | "Acknowledged";

export const units: Record<Metric, string> = {
  Temperature: "°C",
  Pressure: "bar",
  Speed: "rpm",
};

export type Machine = {
  id: number;
  name: string;
  type: string;
  minTemperature: number;
  maxTemperature: number;
  minPressure: number;
  maxPressure: number;
  minSpeed: number;
  maxSpeed: number;
};

export type MachineSummary = {
  machine: Machine;
  latest: { status: MachineStatus } | null;
};

export type Alert = {
  id: number;
  machineId: number;
  machineName: string;
  metric: Metric;
  value: number;
  limit: number;
  severity: AlertSeverity;
  status: AlertStatus;
  createdAt: string;
  acknowledgedBy: string | null;
  acknowledgedAt: string | null;
};

export function describe(a: Alert) {
  return `${a.metric} ${a.value} ${units[a.metric]}, limit ${a.limit}`;
}

export function ago(iso: string) {
  const minutes = Math.max(0, Math.round((Date.now() - new Date(iso).getTime()) / 60000));
  if (minutes < 1) return "just now";
  if (minutes < 60) return `${minutes} min ago`;
  const hours = Math.round(minutes / 60);
  return hours < 24 ? `${hours} h ago` : new Date(iso).toLocaleDateString();
}

export type MaintenanceRecord = {
  id: number;
  description: string;
  performedBy: string;
  performedAt: string;
};
