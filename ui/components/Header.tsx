"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { clearSession, useSession } from "@/lib/auth";

export default function Header() {
  const session = useSession();
  const router = useRouter();

  if (!session) return null;

  function logout() {
    clearSession();
    router.replace("/login");
  }

  return (
    <header className="header">
      <strong>Plant Alert</strong>
      <nav aria-label="Main" className="nav">
        <Link href="/">Dashboard</Link>
        <Link href="/alerts">Alerts</Link>
        {session.role === "Supervisor" && <Link href="/machines">Machines</Link>}
      </nav>
      <span className="muted">
        {session.username} ({session.role})
      </span>
      <button type="button" onClick={logout}>
        Log out
      </button>
    </header>
  );
}
