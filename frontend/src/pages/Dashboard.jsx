import { useEffect, useState } from "react";
import { IndianRupee, Users, CalendarCheck, ClipboardCheck } from "lucide-react";
import { api } from "../api";

export function Dashboard() {
  const [data, setData] = useState(null);

  useEffect(() => {
    api("/dashboard/summary").then(setData).catch(console.error);
  }, []);

  if (!data) return <div className="loading" role="status">Loading dashboard...</div>;

  const cards = [
    ["Total Members", data.totals.totalMembers, Users],
    ["Active Memberships", data.totals.activeMemberships, ClipboardCheck],
    ["Monthly Collections", `Rs. ${Number(data.totals.monthlyCollections).toLocaleString("en-IN")}`, IndianRupee],
    ["Today Attendance", data.totals.todayAttendance, CalendarCheck]
  ];

  return (
    <section className="content-section" aria-labelledby="dashboard-title">
      <p className="eyebrow">Operational overview</p>
      <h2 id="dashboard-title">Gym dashboard</h2>
      <div className="metric-grid">
        {cards.map(([label, value, Icon]) => (
          <article className="metric-card" key={label}>
            <Icon aria-hidden="true" />
            <p>{label}</p>
            <strong>{value}</strong>
          </article>
        ))}
      </div>
      <div className="split-grid">
        <section aria-labelledby="slot-load-title">
          <h3 id="slot-load-title">Slot occupancy</h3>
          <div className="table-wrap">
            <table className="table">
              <thead><tr><th>Slot</th><th>Timing</th><th>Allocated</th><th>Waitlisted</th></tr></thead>
              <tbody>{data.slots.map((slot) => (
                <tr key={slot.id}><td>{slot.name}</td><td>{slot.startTime} - {slot.endTime}</td><td>{slot.allocated || 0}/{slot.capacity}</td><td>{slot.waitlisted || 0}</td></tr>
              ))}</tbody>
            </table>
          </div>
        </section>
        <section aria-labelledby="payments-title">
          <h3 id="payments-title">Recent payments</h3>
          <div className="table-wrap">
            <table className="table">
              <thead><tr><th>Member</th><th>Plan</th><th>Amount</th><th>Status</th></tr></thead>
              <tbody>{data.recentPayments.map((payment) => (
                <tr key={payment.id}><td>{payment.employeeName}</td><td>{payment.membershipType}</td><td>Rs. {payment.amountPaid}</td><td>{payment.status}</td></tr>
              ))}</tbody>
            </table>
          </div>
        </section>
      </div>
    </section>
  );
}
