import { useEffect, useState } from "react";
import { BadgeCheck, CreditCard, QrCode } from "lucide-react";
import { api } from "../api";

export function MemberProfile({ setMessage }) {
  const [profile, setProfile] = useState(null);
  const [payment, setPayment] = useState({ membershipType: "Monthly", utrNumber: "", bankName: "", amountPaid: "", paymentDate: "" });
  const [receipt, setReceipt] = useState(null);

  useEffect(() => {
    api("/member/profile").then(setProfile).catch(console.error);
  }, []);

  async function submitPayment(event) {
    event.preventDefault();
    const body = new FormData();
    Object.entries(payment).forEach(([key, value]) => body.append(key, value));
    body.append("receipt", receipt);
    const data = await api("/member/payments", { method: "POST", body });
    setMessage(data.message);
  }

  if (!profile) return <div className="loading" role="status">Loading profile...</div>;

  return (
    <section className="content-section" aria-labelledby="profile-title">
      <p className="eyebrow">Member services</p>
      <h2 id="profile-title">My gym profile</h2>
      <div className="split-grid">
        <article className="info-panel">
          <BadgeCheck aria-hidden="true" />
          <h3>{profile.member.employee_name}</h3>
          <p>{profile.member.gym_number}</p>
          <dl>
            <dt>Department</dt><dd>{profile.member.ministry_department}</dd>
            <dt>Division</dt><dd>{profile.member.division}</dd>
            <dt>Designation</dt><dd>{profile.member.designation}</dd>
          </dl>
        </article>
        <article className="info-panel">
          <QrCode aria-hidden="true" />
          <h3>Digital pass</h3>
          {profile.pass ? <p>Valid until {profile.pass.validity_date}</p> : <p>No active pass available.</p>}
        </article>
      </div>
      <section aria-labelledby="payment-form-title">
        <h3 id="payment-form-title">Submit offline payment</h3>
        <form className="form-grid two-column" onSubmit={submitPayment}>
          <label>Plan
            <select className="form-select" value={payment.membershipType} onChange={(e) => setPayment({ ...payment, membershipType: e.target.value })}>
              <option>Monthly</option><option>Quarterly</option><option>HalfYearly</option><option>Annual</option>
            </select>
          </label>
          <label>UTR / Transaction Number
            <input className="form-control" required value={payment.utrNumber} onChange={(e) => setPayment({ ...payment, utrNumber: e.target.value })} />
          </label>
          <label>Bank Name
            <input className="form-control" required value={payment.bankName} onChange={(e) => setPayment({ ...payment, bankName: e.target.value })} />
          </label>
          <label>Amount Paid
            <input className="form-control" type="number" required value={payment.amountPaid} onChange={(e) => setPayment({ ...payment, amountPaid: e.target.value })} />
          </label>
          <label>Payment Date
            <input className="form-control" type="date" required value={payment.paymentDate} onChange={(e) => setPayment({ ...payment, paymentDate: e.target.value })} />
          </label>
          <label>Receipt
            <input className="form-control" type="file" accept=".pdf,.jpg,.jpeg,.png" required onChange={(e) => setReceipt(e.target.files[0])} />
          </label>
          <button className="btn btn-primary span-all" type="submit"><CreditCard size={17} aria-hidden="true" /> Submit Payment</button>
        </form>
      </section>
    </section>
  );
}
