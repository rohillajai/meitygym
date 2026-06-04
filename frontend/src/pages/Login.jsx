import { useState } from "react";
import { LogIn } from "lucide-react";
import { api } from "../api";

export function Login({ onAuthenticated, setMessage }) {
  const [form, setForm] = useState({ employeeCode: "", password: "", rememberMe: false });
  const [error, setError] = useState("");

  async function submit(event) {
    event.preventDefault();
    setError("");
    try {
      const data = await api("/auth/login", { method: "POST", body: form });
      onAuthenticated(data.user);
    } catch (err) {
      setError(err.message);
      setMessage("");
    }
  }

  return (
    <section className="auth-layout" aria-labelledby="login-title">
      <div className="auth-panel">
        <p className="eyebrow">Secure employee access</p>
        <h2 id="login-title">Sign in to GMS Portal</h2>
        {error && <div className="alert alert-danger" role="alert">{error}</div>}
        <form onSubmit={submit} className="form-grid">
          <label>
            Employee Code
            <input className="form-control" name="employeeCode" autoComplete="username" required value={form.employeeCode} onChange={(e) => setForm({ ...form, employeeCode: e.target.value })} />
          </label>
          <label>
            Password
            <input className="form-control" type="password" name="password" autoComplete="current-password" required value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} />
          </label>
          <label className="check-row">
            <input type="checkbox" checked={form.rememberMe} onChange={(e) => setForm({ ...form, rememberMe: e.target.checked })} />
            Keep me signed in on this device
          </label>
          <button className="btn btn-primary" type="submit"><LogIn size={17} aria-hidden="true" /> Sign In</button>
        </form>
      </div>
      <aside className="notice-panel" aria-labelledby="notice-title">
        <h2 id="notice-title">For authorised users</h2>
        <p>Access is limited to registered government employees, gym staff, and system administrators.</p>
        <ul>
          <li>Use your employee code as the login identifier.</li>
          <li>Do not share passwords or OTPs.</li>
          <li>Report access issues through the helpdesk contact in the footer.</li>
        </ul>
      </aside>
    </section>
  );
}
