import { useEffect, useState } from "react";
import { Check, X } from "lucide-react";
import { api } from "../api";

export function PendingPayments({ setMessage }) {
  const [payments, setPayments] = useState([]);
  const [remarks, setRemarks] = useState({});

  async function load() {
    const data = await api("/staff/payments/pending");
    setPayments(data.payments);
  }

  useEffect(() => {
    load().catch(console.error);
  }, []);

  async function decide(membershipId, action) {
    const data = await api(`/staff/payments/${membershipId}/${action}`, {
      method: "POST",
      body: { remarks: remarks[membershipId] || "" }
    });
    setMessage(data.message);
    await load();
  }

  return (
    <section className="content-section" aria-labelledby="pending-title">
      <p className="eyebrow">Staff workflow</p>
      <h2 id="pending-title">Pending payment verification</h2>
      <div className="table-wrap">
        <table className="table action-table">
          <thead>
            <tr><th>Member</th><th>Plan</th><th>UTR</th><th>Amount</th><th>Remarks</th><th>Action</th></tr>
          </thead>
          <tbody>
            {payments.map((payment) => (
              <tr key={payment.paymentId}>
                <td><strong>{payment.employeeName}</strong><br /><span>{payment.gymNumber}</span></td>
                <td>{payment.membershipType}</td>
                <td>{payment.utrNumber}</td>
                <td>Rs. {payment.amountPaid}</td>
                <td><input className="form-control" value={remarks[payment.membershipId] || ""} onChange={(e) => setRemarks({ ...remarks, [payment.membershipId]: e.target.value })} /></td>
                <td className="button-pair">
                  <button className="btn btn-success btn-sm" type="button" onClick={() => decide(payment.membershipId, "approve")}><Check size={16} aria-hidden="true" /> Approve</button>
                  <button className="btn btn-danger btn-sm" type="button" onClick={() => decide(payment.membershipId, "reject")}><X size={16} aria-hidden="true" /> Reject</button>
                </td>
              </tr>
            ))}
            {!payments.length && <tr><td colSpan="6">No pending payments.</td></tr>}
          </tbody>
        </table>
      </div>
    </section>
  );
}
