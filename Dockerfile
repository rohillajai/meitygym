# syntax=docker/dockerfile:1
# Container image for the GoI Gym Management System (Node.js/Express + React/Vite).
# Builds the React frontend and runs the Express API, which also serves the built SPA.

# ---- Build stage: install all deps and build the frontend ----
FROM node:20-alpine AS build
WORKDIR /app

# Install workspace dependencies first (better layer caching)
COPY package.json package-lock.json ./
COPY backend/package.json ./backend/
COPY frontend/package.json ./frontend/
RUN npm ci

# Copy sources and build the frontend bundle
COPY . ./
RUN npm run build

# ---- Runtime stage: production deps only ----
FROM node:20-alpine AS final
ENV NODE_ENV=production
WORKDIR /app

# Production dependencies for the workspaces
COPY package.json package-lock.json ./
COPY backend/package.json ./backend/
COPY frontend/package.json ./frontend/
RUN npm ci --omit=dev

# Application code + the built frontend from the build stage
COPY backend ./backend
COPY --from=build /app/frontend/dist ./frontend/dist

# The Express server binds to $PORT (Railway/Render inject it); falls back to 4000.
# It serves the API under /api and the React SPA for all other routes.
EXPOSE 4000
WORKDIR /app/backend
CMD ["node", "src/server.js"]
