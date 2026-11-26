# Ngon Client Portal — Frontend

React 19 + TypeScript single-page app (Vite) for the Ngon Client Portal.

```bash
npm install
npm run dev     # http://localhost:5173, proxies /api to the backend
npm run build   # type-check + production build
npm run lint    # oxlint
```

The dev server proxies `/api` to the backend at `http://localhost:5080`
(configured in `vite.config.ts`). See the [root README](../README.md) for the
full stack and setup.
