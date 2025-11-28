# Tauri Build Process and CLI Reference

## Build Process Overview

### Development Mode (`tauri dev`)

**Purpose:** Run your app with hot-reload during development

**Key Features:**
- Uses `build.devUrl` from config
- Runs `build.beforeDevCommand` 
- Hot-reload for frontend changes
- Auto-restart on Rust changes
- Web Inspector available (Ctrl+Shift+I / Cmd+Option+I)

**Configuration:**
```json
{
  "build": {
    "devUrl": "http://localhost:5173",
    "beforeDevCommand": "npm run dev"
  }
}
```

**Commands:**
```bash
npm run tauri dev
pnpm tauri dev
cargo tauri dev
```

**Options:**
- `--release` - Run in release mode
- `--no-watch` - Disable file watcher
- `--no-dev-server-wait` - Don't wait for dev server
- `--port <PORT>` - Built-in dev server port

### Production Build (`tauri build`)

**Purpose:** Build app in release mode with optimizations and create bundles

**Key Features:**
- Uses `build.frontendDist` from config
- Runs `build.beforeBuildCommand`
- Runs `build.beforeBundleCommand`
- Creates installers and bundles
- Production optimizations applied

**Configuration:**
```json
{
  "build": {
    "frontendDist": "../dist",
    "beforeBuildCommand": "npm run build"
  }
}
```

**Commands:**
```bash
npm run tauri build
pnpm tauri build
cargo tauri build
```

**Options:**
- `--debug` - Build with debug symbols
- `--target <TARGET>` - Target platform triple
- `--bundles <BUNDLES>` - Specify bundle types (deb, rpm, appimage)
- `--no-bundle` - Skip bundling step
- `--features <FEATURES>` - Cargo features to activate

## frontendDist Configuration

The `frontendDist` property tells Tauri where to find your built frontend assets.

### Path Options

**1. Relative Path (most common):**
```json
{
  "build": {
    "frontendDist": "../dist"
  }
}
```

**2. Directory with index.html:**
```json
{
  "build": {
    "frontendDist": "./src"
  }
}
```
Note: Must contain `index.html` and all referenced assets

**3. List of paths (granular control):**
```json
{
  "build": {
    "frontendDist": [
      "../dist/index.html",
      "../dist/assets"
    ]
  }
}
```

**4. Remote URL:**
```json
{
  "build": {
    "frontendDist": "https://myapp.com"
  }
}
```

## Build Commands

### beforeDevCommand

Shell command to run before `tauri dev` starts:

```json
{
  "build": {
    "beforeDevCommand": "npm run dev",
    "devUrl": "http://localhost:5173"
  }
}
```

**With options:**
```json
{
  "build": {
    "beforeDevCommand": {
      "script": "npm run dev",
      "cwd": "./frontend",
      "wait": false
    }
  }
}
```

### beforeBuildCommand

Shell command to run before `tauri build`:

```json
{
  "build": {
    "beforeBuildCommand": "npm run build"
  }
}
```

### beforeBundleCommand

Shell command to run before creating bundles:

```json
{
  "build": {
    "beforeBundleCommand": "npm run post-build"
  }
}
```

## CLI Commands Reference

### Development

```bash
# Desktop dev
npm run tauri dev

# Mobile dev
npm run tauri android dev
npm run tauri ios dev

# With options
npm run tauri dev --release
npm run tauri dev --no-watch
```

### Building

```bash
# Desktop build
npm run tauri build

# Mobile build
npm run tauri android build
npm run tauri ios build

# With options
npm run tauri build --debug
npm run tauri build --target x86_64-pc-windows-msvc
npm run tauri build --bundles deb,rpm
```

### Bundling

```bash
# Bundle already built app
npm run tauri bundle

# Specific bundle types
npm run tauri bundle --bundles deb
npm run tauri bundle --bundles rpm,appimage
```

### Project Setup

```bash
# Initialize Tauri in existing project
npm run tauri init

# Generate icons
npm run tauri icon path/to/icon.png

# Get project info
npm run tauri info
```

### Plugins

```bash
# Add plugin
npm run tauri add fs
npm run tauri add dialog

# Remove plugin
npm run tauri remove fs

# Create new plugin
npm run tauri plugin new my-plugin
```

### Permissions & Capabilities

```bash
# List available permissions
npm run tauri permission ls

# Create new permission
npm run tauri permission new my-permission

# Add permission to capability
npm run tauri permission add fs:allow-read main-capability

# Create new capability
npm run tauri capability new my-capability
```

## Build Environment Variables

Tauri sets these environment variables during builds:

- `TAURI_ENV_PLATFORM` - Target platform (windows, macos, linux, android, ios)
- `TAURI_ENV_ARCH` - Target architecture (x86_64, aarch64, etc.)
- `TAURI_ENV_FAMILY` - Platform family (unix, windows)
- `TAURI_ENV_PLATFORM_VERSION` - Platform version
- `TAURI_ENV_PLATFORM_TYPE` - Platform type (Linux, Darwin, Windows_NT)
- `TAURI_ENV_DEBUG` - true if debug build, false if release

**Use in beforeBuildCommand:**
```json
{
  "build": {
    "beforeBuildCommand": "node scripts/conditional-build.js"
  }
}
```

```js
// conditional-build.js
if (process.env.TAURI_ENV_DEBUG === 'true') {
  console.log('Building in debug mode');
} else {
  console.log('Building in release mode');
}
```

## Mobile Development

### Android

```bash
# Initialize
npm run tauri android init

# Development
npm run tauri android dev
npm run tauri android dev 'Pixel 5'
npm run tauri android dev --open  # Open Android Studio

# Build
npm run tauri android build
npm run tauri android build --target aarch64
npm run tauri android build --apk
npm run tauri android build --aab
```

### iOS

```bash
# Initialize
npm run tauri ios init

# Development
npm run tauri ios dev
npm run tauri ios dev 'iPhone 15'
npm run tauri ios dev --open  # Open Xcode

# Build
npm run tauri ios build
npm run tauri ios build --export-method app-store
```

## Bundle Configuration

### Bundle Types

**Linux:**
- `deb` - Debian package
- `rpm` - RPM package
- `appimage` - AppImage

**macOS:**
- `dmg` - Disk Image
- `app` - Application bundle

**Windows:**
- `msi` - MSI installer (WiX)
- `nsis` - NSIS installer

**Configuration:**
```json
{
  "bundle": {
    "active": true,
    "targets": ["deb", "appimage"],
    "icon": [
      "icons/32x32.png",
      "icons/128x128.png",
      "icons/icon.icns",
      "icons/icon.ico"
    ]
  }
}
```

## File Watcher

Tauri watches for file changes and auto-rebuilds.

**Disable watcher:**
```bash
npm run tauri dev --no-watch
```

**Ignore files (.taurignore):**
```
# .taurignore in src-tauri/
build/
target/
src/generated/*.rs
*.log
```

**Watch additional folders:**
```json
{
  "build": {
    "additionalWatchFolders": [
      "../shared",
      "../config"
    ]
  }
}
```

## Common Build Issues

### Assets not found in production

**Problem:** App works in dev but assets missing in build

**Solution:**
1. Verify `frontendDist` path is correct
2. Check `beforeBuildCommand` runs successfully
3. Ensure assets are in `dist/` after build
4. Check Vite's `publicDir` configuration

### Translation files missing

**Problem:** i18n files not included in bundle

**Solution:** Add to resources in config
```json
{
  "bundle": {
    "resources": [
      "lang/**/*.json",
      "translations/*"
    ]
  }
}
```

### Build fails on CI

**Problem:** Build works locally but fails on CI

**Solution:**
1. Use `--ci` flag to skip prompts
2. Set environment variables
3. Check Rust toolchain version
4. Ensure all system dependencies installed

```bash
npm run tauri build --ci
```

## Best Practices

### 1. Version Control

**DO commit:**
- `src-tauri/Cargo.lock` - Ensures deterministic builds
- `src-tauri/Cargo.toml` - Rust dependencies
- `tauri.conf.json` - Configuration
- `src-tauri/capabilities/` - Permissions

**DON'T commit:**
- `src-tauri/target/` - Build artifacts
- `node_modules/` - Node dependencies
- `dist/` - Frontend build output

### 2. Build Optimization

**Enable release optimizations:**
```toml
# src-tauri/Cargo.toml
[profile.release]
panic = "abort"
codegen-units = 1
lto = true
opt-level = "s"  # or "z" for smaller binary
strip = true
```

### 3. Testing Builds

Always test in both modes:
```bash
# Test dev mode
npm run tauri dev

# Test build mode
npm run tauri build
npm run tauri build --debug  # For debugging
```

### 4. Platform-Specific Config

Use platform-specific config files:
- `tauri.linux.conf.json`
- `tauri.windows.conf.json`
- `tauri.macos.conf.json`

```json
// tauri.windows.conf.json
{
  "bundle": {
    "windows": {
      "webviewInstallMode": {
        "type": "embedBootstrapper"
      }
    }
  }
}
```

## Troubleshooting

### 1. First build takes too long

**Expected:** Rust downloads and compiles all dependencies
**Solution:** Be patient, subsequent builds are much faster

### 2. Dev server not starting

**Check:**
```bash
# Verify dev server starts manually
npm run dev

# Check port is not in use
netstat -ano | findstr :5173  # Windows
lsof -i :5173  # macOS/Linux
```

### 3. Bundle creation fails

**Check:**
```bash
# Get detailed logs
npm run tauri build --verbose

# Check system dependencies
npm run tauri info
```

---

© 2025 Tauri Contributors. CC-BY / MIT
