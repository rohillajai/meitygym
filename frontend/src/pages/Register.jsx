import { useState } from "react";
import { UserPlus } from "lucide-react";
import { api } from "../api";

const initial = {
  employeeCode: "",
  employeeName: "",
  email: "",
  mobileNumber: "",
  password: "",
  designation: "",
  ministryDepartment: "",
  division: "",
  address: "",
  gender: "",
  dateOfBirth: "",
  emergencyContactName: "",
  emergencyContactPhone: "",
  consentAccepted: false
};

export function Register({ setView, setMessage }) {
  const [form, setForm] = useState(initial);
  const [error, setError] = useState("");

  function update(field, value) {
    setForm({ ...form, [field]: value });
  }

  async function submit(event) {
    event.preventDefault();
    setError("");
    try {
      const data = await api("/auth/register", { method: "POST", body: form });
      setMessage(data.message);
      setView("login");
    } catch (err) {
      setError(err.message);
    }
  }

  return (
    <section className="content-section" aria-labelledby="register-title">
      <p className="eyebrow">Member onboarding</p>
      <h2 id="register-title">Register for gym membership</h2>
      {error && <div className="alert alert-danger" role="alert">{error}</div>}
      <form className="form-grid two-column" onSubmit={submit}>
        <Input label="Employee Code" value={form.employeeCode} onChange={(v) => update("employeeCode", v)} />
        <Input label="Employee Name" value={form.employeeName} onChange={(v) => update("employeeName", v)} />
        <Input label="Email" type="email" value={form.email} onChange={(v) => update("email", v)} />
        <Input label="Mobile Number" value={form.mobileNumber} onChange={(v) => update("mobileNumber", v)} />
        <Input label="Password" type="password" value={form.password} onChange={(v) => update("password", v)} />
        <Input label="Designation" value={form.designation} onChange={(v) => update("designation", v)} />
        <Input label="Ministry / Department" value={form.ministryDepartment} onChange={(v) => update("ministryDepartment", v)} />
        <Input label="Division" value={form.division} onChange={(v) => update("division", v)} />
        <Input label="Gender" value={form.gender} onChange={(v) => update("gender", v)} />
        <Input label="Date of Birth" type="date" value={form.dateOfBirth} onChange={(v) => update("dateOfBirth", v)} />
        <Input label="Emergency Contact Name" value={form.emergencyContactName} onChange={(v) => update("emergencyContactName", v)} />
        <Input label="Emergency Contact Phone" value={form.emergencyContactPhone} onChange={(v) => update("emergencyContactPhone", v)} />
        <label className="span-all">
          Address
          <textarea className="form-control" required rows="3" value={form.address} onChange={(e) => update("address", e.target.value)} />
        </label>
        <label className="check-row span-all">
          <input type="checkbox" checked={form.consentAccepted} onChange={(e) => update("consentAccepted", e.target.checked)} />
          I consent to the processing of my submitted details for gym membership administration.
        </label>
        <button className="btn btn-primary span-all" type="submit"><UserPlus size={17} aria-hidden="true" /> Submit Registration</button>
      </form>
    </section>
  );
}

function Input({ label, value, onChange, type = "text" }) {
  return (
    <label>
      {label}
      <input className="form-control" type={type} required value={value} onChange={(event) => onChange(event.target.value)} />
    </label>
  );
}
