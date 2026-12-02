"use client";

import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";
import { api, UnauthorizedError } from "@/lib/api";
import { saveSession, type Session } from "@/lib/auth";

export default function LoginPage() {
  const router = useRouter();
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const session = await api<Session>("/api/auth/login", {
        method: "POST",
        body: JSON.stringify({ username, password }),
      });
      saveSession(session);
      router.replace("/");
    } catch (e) {
      setError(
        e instanceof UnauthorizedError
          ? "Invalid username or password."
          : e instanceof Error
            ? e.message
            : "Login failed.",
      );
      setBusy(false);
    }
  }

  return (
    <form onSubmit={submit}>
      <h1>Log in</h1>
      <label htmlFor="username">Username</label>
      <input
        id="username"
        autoComplete="username"
        required
        value={username}
        onChange={(e) => setUsername(e.target.value)}
      />
      <label htmlFor="password">Password</label>
      <input
        id="password"
        type="password"
        autoComplete="current-password"
        required
        value={password}
        onChange={(e) => setPassword(e.target.value)}
      />
      {error && (
        <p role="alert" className="error">
          {error}
        </p>
      )}
      <p>
        <button type="submit" disabled={busy}>
          {busy ? "Logging in..." : "Log in"}
        </button>
      </p>
    </form>
  );
}
