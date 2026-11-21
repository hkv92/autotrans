import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import path from "path";
import { resolve } from "path";

export default defineConfig({
  plugins: [react(), tailwindcss()],
  clearScreen: false,

  resolve: {
    alias: {
      "@": path.resolve(__dirname, "./src"),
    },
  },

  build: {
    rollupOptions: {
      input: {
        main: resolve(__dirname, "index.html"),
        popup: resolve(__dirname, "popup.html"),
        overlay: resolve(__dirname, "src/overlay/index.html"),
      },
    },
  },

  server: {
    port: 1426,
    strictPort: true,
    watch: {
      ignored: ["**/src-tauri/**"],
    },
  },
});
