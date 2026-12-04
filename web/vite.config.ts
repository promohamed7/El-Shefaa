import { fileURLToPath, URL } from "node:url";
import { defineConfig, loadEnv } from "vite";
import react from "@vitejs/plugin-react";

// In development the API is proxied, so the app calls relative URLs and needs no CORS setup.
// In production set VITE_API_URL to the API origin (for example https://wasla-api.azurewebsites.net).
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "");
  const target = env.API_PROXY_TARGET || "http://localhost:5000";
  return {
    plugins: [react()],
    resolve: {
      alias: {
        "@": fileURLToPath(new URL("./src", import.meta.url)),
        "@brand": fileURLToPath(new URL("../brand/wasla", import.meta.url)),
      },
    },
    build: {
      // The entry chunk is React, React Router and React Query (about 155 kB gzipped); every area of the app and
      // the SignalR client are separate chunks loaded on demand.
      chunkSizeWarningLimit: 560,
    },
    server: {
      port: 5173,
      fs: { allow: [".."] },
      proxy: {
        "/api": { target, changeOrigin: true },
        "/hubs": { target, changeOrigin: true, ws: true },
      },
    },
  };
});
