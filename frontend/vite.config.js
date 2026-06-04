import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// The React plugin enables the automatic JSX runtime (so components don't need
// to import React just to use JSX) and React Fast Refresh during development.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    host: "0.0.0.0"
  }
});
