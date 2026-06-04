import React, { useEffect, useMemo, useState } from "react";
import { createRoot } from "react-dom/client";
import {
  Activity,
  CalendarClock,
  CheckCircle2,
  ClipboardList,
  CreditCard,
  Dumbbell,
  FileText,
  LogOut,
  Menu,
  ShieldCheck,
  UserRound
} from "lucide-react";
import { api } from "./api";
import { Dashboard } from "./pages/Dashboard";
import { Login } from "./pages/Login";
import { MemberProfile } from "./pages/MemberProfile";
import { PendingPayments } from "./pages/PendingPayments";
import { Register } from "./pages/Register";
import { SlotManagement } from "./pages/SlotManagement";
import "./styles.css";

const navByRole = {
  Admin: [
    { id: "dashboard", label: "Dashboard", icon: Activity },
    { id: "payments", label: "Verify Payments", icon: CreditCard },
    { id: "slots", label: "Slots", icon: CalendarClock },
    { id: "compliance", label: "Compliance", icon: ShieldCheck }
  ],
  Staff: [
    { id: "dashboard", label: "Dashboard", icon: Activity },
    { id: "payments", label: "Verify Payments", icon: CreditCard },
    { id: "slots", label: "Slots", icon: CalendarClock },
    { id: "compliance", label: "Compliance", icon: ShieldCheck }
  ],
  Member: [
    { id: "profile", label: "My Profile", icon: UserRound },
    { id: "slots", label: "My Slot", icon: CalendarClock },
    { id: "compliance", label: "Policies", icon: FileText }
  ]
};

function App() {
  const [user, setUser] = useState(null);
  const [view, setView] = useState("login");
  const [message, setMessage] = useState("");
  const [menuOpen, setMenuOpen] = useState(false);

  useEffect(() => {
    api("/auth/me").then(({ user }) => {
      setUser(user);
      if (user) setView(user.role === "Member" ? "profile" : "dashboard");
    }).catch(() => {});
  }, []);

  const navItems = useMemo(() => user ? navByRole[user.role] || [] : [], [user]);

  async function logout() {
    await api("/auth/logout", { method: "POST" });
    setUser(null);
    setView("login");
  }

  function onAuthenticated(nextUser) {
    setUser(nextUser);
    setView(nextUser.role === "Member" ? "profile" : "dashboard");
  }

  return (
    <div className="app-shell">
      <a className="skip-link" href="#main-content">Skip to main content</a>
      <div className="top-stripe" aria-hidden="true" />
      <header className="site-header">
        <div className="container header-grid">
          <div className="brand-lockup">
            <div className="emblem" aria-label="Government of India emblem placeholder">IN</div>
            <div>
              <p className="eyebrow">Government of India</p>
              <h1>National Gym Management System</h1>
              <p className="hindi-title" lang="hi">राष्ट्रीय जिम प्रबंधन प्रणाली</p>
            </div>
          </div>
          <div className="header-actions" aria-label="Header utilities">
            <a href="#policies" className="utility-link">Website Policies</a>
            <a href="#contact" className="utility-link">Contact</a>
            {user && <span className="role-badge">{user.role}</span>}
          </div>
        </div>
      </header>

      <nav className="portal-nav" aria-label="Primary navigation">
        <div className="container nav-row">
          <button className="nav-toggle" type="button" aria-expanded={menuOpen} onClick={() => setMenuOpen(!menuOpen)}>
            <Menu size={18} aria-hidden="true" /> Menu
          </button>
          <div className={`nav-links ${menuOpen ? "is-open" : ""}`}>
            {user ? navItems.map((item) => {
              const Icon = item.icon;
              return (
                <button key={item.id} className={view === item.id ? "nav-link active" : "nav-link"} type="button" onClick={() => setView(item.id)}>
                  <Icon size={17} aria-hidden="true" /> {item.label}
                </button>
              );
            }) : (
              <>
                <button className={view === "login" ? "nav-link active" : "nav-link"} type="button" onClick={() => setView("login")}>Sign In</button>
                <button className={view === "register" ? "nav-link active" : "nav-link"} type="button" onClick={() => setView("register")}>Register</button>
              </>
            )}
          </div>
          {user && (
            <button className="btn btn-sm btn-outline-light" type="button" onClick={logout}>
              <LogOut size={16} aria-hidden="true" /> Logout
            </button>
          )}
        </div>
      </nav>

      <main id="main-content" className="container main-content" tabIndex="-1">
        {message && <div className="alert alert-success" role="status">{message}</div>}
        {!user && view === "login" && <Login onAuthenticated={onAuthenticated} setMessage={setMessage} />}
        {!user && view === "register" && <Register setView={setView} setMessage={setMessage} />}
        {user && view === "dashboard" && <Dashboard />}
        {user && view === "profile" && <MemberProfile setMessage={setMessage} />}
        {user && view === "payments" && <PendingPayments setMessage={setMessage} />}
        {user && view === "slots" && <SlotManagement role={user.role} setMessage={setMessage} />}
        {view === "compliance" && <Compliance />}
      </main>

      <footer className="site-footer" id="contact">
        <div className="container footer-grid">
          <div>
            <strong>National Gym Management System</strong>
            <p>Designed, developed, and hosted by MeitY, Government of India.</p>
          </div>
          <ul id="policies" aria-label="Website policy links">
            <li><a href="#policies">Privacy Policy</a></li>
            <li><a href="#policies">Terms and Conditions</a></li>
            <li><a href="#policies">Help</a></li>
            <li><a href="#policies">Feedback</a></li>
          </ul>
        </div>
      </footer>
    </div>
  );
}

function Compliance() {
  return (
    <section className="content-section">
      <div className="section-heading">
        <ShieldCheck aria-hidden="true" />
        <div>
          <p className="eyebrow">GIGW and UX4G readiness</p>
          <h2>Compliance baseline</h2>
        </div>
      </div>
      <div className="checklist-grid">
        {[
          ["UX4G Design System", "UX4G 2.0.8 CSS and JS are loaded from the official CDN."],
          ["Accessibility Widget", "UX4G accessibility widget v1.15 is included for text and contrast controls."],
          ["Semantic Landmarks", "Header, navigation, main content, and footer landmarks are present."],
          ["Keyboard Access", "Skip link, visible focus states, and button semantics are used throughout."],
          ["Content Ownership", "Policy, contact, help, feedback, and owner information slots are present."],
          ["Security Defaults", "Node backend uses Helmet, session cookies, CORS credentials, rate limits, and server-side validation."]
        ].map(([title, body]) => (
          <article className="check-card" key={title}>
            <CheckCircle2 aria-hidden="true" />
            <div>
              <h3>{title}</h3>
              <p>{body}</p>
            </div>
          </article>
        ))}
      </div>
    </section>
  );
}

createRoot(document.getElementById("root")).render(<App />);
