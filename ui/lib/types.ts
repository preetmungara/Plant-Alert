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

export type Telemetry = {
  id: number;
  machineId: number;
  timestamp: string;
  temperature: number;
  pressure: number;
  speed: number;
  status: MachineStatus;
};

export type MachineSummary = {
  machine: Machine;
  latest: Telemetry | null;
  openAlerts: number;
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

export type MaintenanceRecord = {
  id: number;
  machineId: number;
  machineName: string;
  description: string;
  performedBy: string;
  performedAt: string;
};
