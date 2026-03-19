# Tauri Rust Documentation Collection

This folder contains essential Tauri v2 documentation for building professional desktop applications with Rust and web technologies.

## 📚 Documentation Files

### Getting Started
- **01-develop.md** - Development workflow, dev server setup, mobile development
- **02-create-project.md** - Project scaffolding with `create-tauri-app` and manual setup

### Communication Between Frontend and Backend
- **03-calling-rust.md** - Commands, async operations, channels, state management
- **04-calling-frontend.md** - Events, channels, evaluating JavaScript from Rust

### Window and UI
- **05-window-customization.md** - Custom titlebars, transparent windows, drag regions

### Assets and Resources
- **06-resources-embedding.md** - Bundling additional files, resource resolution, permissions

### Configuration and Build
- **07-build-process.md** - Production builds, frontendDist, bundling process
- **08-config-reference.md** - Full configuration schema (tauri.conf.json)

## 🎯 Quick Reference

### Development Commands

```bash
# Desktop development
npm run tauri dev
pnpm tauri dev
cargo tauri dev

# Mobile development
npm run tauri [android|ios] dev
```

### Build Commands

```bash
# Desktop build
npm run tauri build
pnpm tauri build
cargo tauri build

# Mobile build
npm run tauri [android|ios] build
```

### Configuration Files

- `tauri.conf.json` - Main configuration
- `src-tauri/Cargo.toml` - Rust dependencies
- `src-tauri/capabilities/*.json` - Permissions and capabilities

## 🔑 Key Concepts

### frontendDist
The directory containing your built frontend assets (usually `dist/`):
```json
{
  "build": {
    "frontendDist": "../dist"
  }
}
```

### Resources
Additional files to bundle with your app:
```json
{
  "bundle": {
    "resources": [
      "assets/*",
      "lang/**/*.json"
    ]
  }
}
```

### Commands
Type-safe communication from frontend to Rust:
```rust
#[tauri::command]
fn greet(name: String) -> String {
  format!("Hello, {}!", name)
}
```

### Events
Dynamic communication between frontend and Rust:
```rust
app.emit("download-progress", progress).unwrap();
```

## 🔧 Common Patterns

### Dev vs Build Mode

**Dev Mode:**
- Uses `devUrl` and `beforeDevCommand`
- Hot reload enabled
- Development server runs

**Build Mode:**
- Uses `frontendDist`
- Assets are bundled into binary
- Production optimizations applied

### Asset Loading

**Development:**
```json
{
  "build": {
    "devUrl": "http://localhost:5173",
    "beforeDevCommand": "pnpm dev"
  }
}
```

**Production:**
```json
{
  "build": {
    "frontendDist": "../dist",
    "beforeBuildCommand": "pnpm build"
  }
}
```

## 📖 Best Practices

1. **Always commit `Cargo.lock`** - Ensures deterministic builds
2. **Don't commit `target/` folder** - Build artifacts should be gitignored
3. **Use resources for large files** - Don't inline big assets
4. **Type-safe commands** - Use serde for serialization
5. **Permissions first** - Configure capabilities before using plugins
6. **Test in build mode** - Dev mode behavior can differ from production

## 🐛 Common Issues

### Icons/Assets Not Loading in Build Mode
- Check `frontendDist` path is correct
- Ensure `beforeBuildCommand` runs successfully
- Verify assets are in `dist/` after build
- Check Vite's `publicDir` configuration

### Translation/i18n Not Working
- Add translation files to `resources`
- Use `resolveResource()` API to get paths
- Configure fs plugin permissions

### Window Not Draggable
- Add `data-tauri-drag-region` attribute
- Enable `core:window:allow-start-dragging` permission

## 🔗 External Resources

- [Official Tauri Docs](https://v2.tauri.app)
- [Tauri GitHub](https://github.com/tauri-apps/tauri)
- [Tauri Discord](https://discord.com/invite/tauri)
- [Awesome Tauri](https://github.com/tauri-apps/awesome-tauri)

## 📝 License

These docs are compiled from official Tauri documentation.
© 2025 Tauri Contributors. CC-BY / MIT

---

**Last Updated:** 2025-11-28
**Tauri Version:** v2.0+
