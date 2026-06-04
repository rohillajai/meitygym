import { useEffect, useState } from "react";
import { Save } from "lucide-react";
import { api } from "../api";

const emptySlot = { name: "", startTime: "", endTime: "", capacity: 50, waitlistCapacity: 10, isActive: true };

export function SlotManagement({ role, setMessage }) {
  const [slots, setSlots] = useState([]);
  const [form, setForm] = useState(emptySlot);

  async function load() {
    const data = await api("/staff/slots");
    setSlots(data.slots);
  }

  useEffect(() => {
    load().catch(console.error);
  }, []);

  async function choose(slotId) {
    const data = await api(`/member/slots/${slotId}`, { method: "POST" });
    setMessage(data.message);
    await load();
  }

  async function save(event) {
    event.preventDefault();
    const data = await api("/staff/slots", {
      method: "POST",
      body: { ...form, capacity: Number(form.capacity), waitlistCapacity: Number(form.waitlistCapacity) }
    });
    setMessage(data.message);
    setForm(emptySlot);
    await load();
  }

  return (
    <section className="content-section" aria-labelledby="slots-title">
      <p className="eyebrow">Capacity planning</p>
      <h2 id="slots-title">{role === "Member" ? "Select gym slot" : "Manage gym slots"}</h2>
      <div className="slot-grid">
        {slots.map((slot) => (
          <article className="slot-card" key={slot.id}>
            <div>
              <h3>{slot.name}</h3>
              <p>{slot.startTime} - {slot.endTime}</p>
            </div>
            <meter min="0" max={slot.capacity} value={slot.allocated || 0}>{slot.allocated || 0} of {slot.capacity}</meter>
            <p>{slot.allocated || 0}/{slot.capacity} allocated, {slot.waitlisted || 0} waitlisted</p>
            {role === "Member" && <button className="btn btn-primary btn-sm" type="button" onClick={() => choose(slot.id)}>Select Slot</button>}
            {role !== "Member" && <button className="btn btn-outline-primary btn-sm" type="button" onClick={() => setForm({
              id: slot.id,
              name: slot.name,
              startTime: slot.startTime,
              endTime: slot.endTime,
              capacity: slot.capacity,
              waitlistCapacity: slot.waitlistCapacity,
              isActive: Boolean(slot.isActive)
            })}>Edit</button>}
          </article>
        ))}
      </div>
      {role !== "Member" && (
        <form className="form-grid two-column slot-form" onSubmit={save}>
          <h3 className="span-all">Slot configuration</h3>
          <Input label="Name" value={form.name} onChange={(value) => setForm({ ...form, name: value })} />
          <Input label="Start Time" type="time" value={form.startTime} onChange={(value) => setForm({ ...form, startTime: value })} />
          <Input label="End Time" type="time" value={form.endTime} onChange={(value) => setForm({ ...form, endTime: value })} />
          <Input label="Capacity" type="number" value={form.capacity} onChange={(value) => setForm({ ...form, capacity: value })} />
          <Input label="Waitlist Capacity" type="number" value={form.waitlistCapacity} onChange={(value) => setForm({ ...form, waitlistCapacity: value })} />
          <label className="check-row">
            <input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} />
            Active
          </label>
          <button className="btn btn-primary span-all" type="submit"><Save size={17} aria-hidden="true" /> Save Slot</button>
        </form>
      )}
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
