# React + Node.js Migration

The project now includes a React frontend and Node.js/Express backend while retaining the earlier ASP.NET Core MVC files for reference during migration.

## New Structure

- `frontend/`: React + Vite single page app.
- `backend/`: Node.js + Express API backed by MySQL.
- `backend/src/schema.sql`: MySQL schema for the Node.js API.
- `backend/.env.example`: environment variables mapped from the earlier `appsettings.json`.

## Run Locally

```sh
npm install
cp backend/.env.example backend/.env
npm run dev:backend
npm run dev:frontend
```

The frontend runs at `http://localhost:5173` and the API runs at `http://localhost:4000`.

## UX4G and GIGW Baseline

The React app uses the official UX4G v2.0.8 CDN assets:

- `https://cdn.ux4g.gov.in/UX4G@2.0.8/css/ux4g-min.css`
- `https://cdn.ux4g.gov.in/UX4G@2.0.8/js/ux4g.min.js`

It also includes the UX4G accessibility widget:

- `https://cdn.ux4g.gov.in/accessibility-beta-v1.15/accessibility-widget.js`

Implemented GIGW-oriented foundations:

- HTML5 doctype, responsive viewport, and language attribute.
- Skip link to main content.
- Semantic `header`, `nav`, `main`, and `footer` landmarks.
- Keyboard focus styles.
- Government identity header and tricolor strip.
- Website policies, help, feedback, contact, and owner information slots.
- Server-side validation, session cookies, rate limiting, CORS, and security headers.

Remaining production compliance work:

- Replace the emblem placeholder with the approved Government of India emblem asset and usage clearance.
- Integrate MeriPehchaan if the portal is required to use national SSO.
- Complete formal accessibility testing against WCAG/GIGW checklist.
- Add published privacy policy, terms, grievance, feedback, and contact content.
- Complete security review, audit logging review, and hosting hardening before go-live.
