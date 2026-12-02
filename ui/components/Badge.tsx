const tones: Record<string, string> = {
  Running: "ok",
  Fault: "crit",
  Critical: "crit",
  Warning: "warn",
  Open: "warn",
  Acknowledged: "ok",
};

export default function Badge({ text }: { text: string }) {
  return <span className={`badge ${tones[text] ?? ""}`}>{text}</span>;
}
