# LiveServer


<img src="docs/images/LSERVER_text.webp" alt="dotnet web server - live server" width="300"/>

![LIVE SERVER](docs/images/liveserver.png)

LiveServer is a lightweight, cross-platform HTTP server distributed as a .NET global tool. Serve static websites or browse/download files from any local directory with a single command.

## Features

- Static website serving (default) with `index.html` resolution.
- Optional SPA fallback.
- Optional directory browsing.
- File Server mode with a Vue 3 management dashboard and file browser.
- Management dashboard under `/__management/`.
- Live reload with file watching (static mode).
- JSON config file support (`liveserver.json`) and `liveserver init`.
- File Server permissions controlled by CLI flags.
- Cross-platform: Windows, Linux, macOS.

## Prerequisites

To build from source:

- .NET 10 SDK or later.
- Node.js and npm are required only to build the Vue dashboard during development or release builds. They are not required to run LiveServer.

## Installation from source

```bash
git clone https://github.com/imrostami/LiveServer.git
cd "LiveServer"
dotnet build
dotnet pack src/LiveServer/LiveServer.csproj -c Release -o ./nupkg
dotnet tool uninstall -g LiveServer
dotnet tool install -g LiveServer --add-source ./nupkg --version 1.0.0
```

Command name: `liveserver`.

Update:

```bash
dotnet tool update -g LiveServer --add-source ./nupkg --version 1.0.0
```

Uninstall:

```bash
dotnet tool uninstall -g LiveServer
```

On Windows (Git Bash), Linux, and macOS, you can do the same packaging and tool installation in one step with the included shell script:

```bash
./InstallTool.sh
```

The script uninstalls any previous `LiveServer` tool, runs `dotnet pack`, installs the new package, checks `liveserver --version`, and writes all output to `update_liveserver.log`.

## Basic usage

```bash
# Serve current directory
liveserver

# Serve a specific directory
liveserver ./dist

# Port
liveserver ./dist --port 8080

# Host
liveserver ./dist --host 0.0.0.0

# Open browser
liveserver --open
```

Positional directory and `--root` are mutually exclusive.

## Modes

### Static Website mode (default)

```bash
liveserver
liveserver ./wwwroot
liveserver ./dist --spa
liveserver ./public --browse
liveserver ./dist --watch
```

Static mode does not use the dashboard.

### File Server mode

```bash
liveserver --mode files
liveserver ./storage --mode files
liveserver ./storage --mode files --port 8080
liveserver --mode file
```

`file` is accepted as an alias for `files`.

On startup in File Server mode, LiveServer validates and serves the prebuilt dashboard assets from its installation directory, then starts ASP.NET Core and Kestrel.

## Management dashboard

Available in File Server mode at `http://localhost:<port>/__management/`. The root URL `/` redirects to the dashboard. Directory URLs such as `/photos` redirect to the dashboard Files page for that folder. Files remain served directly, with `?download` for downloads. Reserved namespace; not part of served content.

![Overview](docs/images/overview.png)

![Files](docs/images/files.png)

API endpoints (File Server mode only):

- `GET /__management/api/status`
- `GET /__management/api/info`
- `GET /__management/api/files?path=<relative path>`
- `GET /__management/api/download?path=<relative path>`

## CLI options

- `--port` Port number (default 8080)
- `--host` Host address (default localhost)
- `--root` Root directory
- `--mode` static or files (default static)
- `--open` Open browser on start
- `--browse` Enable directory browsing (static mode)
- `--spa` Enable SPA fallback
- `--quiet` Quiet mode
- `--no-color` Disable colored output
- `--watch` Enable live reload (static mode only)
- `--watch-ignore` Comma-separated ignored dirs
- `--watch-include` Comma-separated include patterns
- `--no-css-hot-reload` Disable CSS hot reload
- `--allow-download` Allow file downloads in File Server mode (default true)
- `--allow-details` Allow file details in File Server mode (default true)
- `--allow-upload` Allow file uploads in File Server mode (default false)
- `--allow-create-dir` Allow directory creation in File Server mode (default true)
- `--config` Path to a JSON config file
- `--help` Show help
- `--version` Show version

## Config file

LiveServer reads `liveserver.json` from the current directory if it exists. Use `--config <path>` to choose another file. CLI arguments override values from the config file.

Create a default config file:

```bash
liveserver init
```

Example `liveserver.json`:

```json
{
  "version": "1.0.0",
  "rootPath": "",
  "port": 8080,
  "host": "localhost",
  "mode": "static",
  "open": false,
  "browse": false,
  "spa": false,
  "quiet": false,
  "noColor": false,
  "watch": false,
  "watchIgnore": ".git,.vs,.idea,node_modules,bin,obj,dist-cache,coverage",
  "watchInclude": "*.html,*.css,*.js,*.png,*.jpg,*.jpeg,*.gif,*.svg,*.webp,*.ico,*.woff,*.woff2,*.ttf,*.json,*.map",
  "cssHotReload": true,
  "allowDownload": true,
  "allowDetails": true,
  "allowUpload": false,
  "allowCreateDir": true
}
```

If no config file and no CLI arguments are provided, defaults are used.

## Live reload (Static Mode Only) 

```bash
liveserver --watch
liveserver ./dist --watch
liveserver ./public --port 8080 --watch
liveserver --watch --watch-ignore "node_modules,bin,obj,.git"
liveserver --watch --watch-include "*.html,*.css,*.js,*.png"
liveserver --watch --no-css-hot-reload
```

Disabled by default. Only available in static mode.

## Frontend development

The Vue project lives in `frontend/` (Vue 3, TypeScript, Vite, Tailwind CSS).

```bash
# Terminal 1: run the .NET server in File Server mode
dotnet run --project src/LiveServer -- ./storage --mode files --port 8080

# Terminal 2: run Vite with HMR
cd frontend
npm run dev
```

Open `http://localhost:5173/__management/`. Vite proxies `/__management/api` requests to `http://localhost:8080`.

Production build output goes to `frontend/dist/` and is copied to `src/LiveServer/wwwroot/` during build.

## Build and package

```bash
dotnet build
dotnet test
dotnet pack src/LiveServer/LiveServer.csproj -c Release -o ./nupkg
```

The frontend is built automatically during `dotnet build` and `dotnet pack` via the MSBuild target in `src/LiveServer/LiveServer.csproj`.

## Local testing of the tool

```bash
dotnet tool install --global LiveServer --add-source ./nupkg
liveserver --version
cd /some/other/dir
liveserver
dotnet tool uninstall --global LiveServer
```

## Security notes

- File Server is read-only except for features enabled by flags.
- Path traversal (`../`, encoded) is blocked.
- Requests are confined to the configured root.
- Hidden/sensitive files are not exposed by default.
- Do not bind to `0.0.0.0` unless you intend network access; a warning is shown.

## Troubleshooting

- Port in use: choose another with `--port`.
- Directory not found: verify the path.
- Watch mode in file mode: not supported; use static mode.
- File Server mode fails during frontend setup: check the printed failing stage. Install Node.js and npm, fix the reported build error, or verify that `src/LiveServer/wwwroot/index.html` exists in a published build.

## Known limitations

- No authentication or HTTPS in the initial version.
- Live reload CSS hot reload is best-effort; falls back to full reload.
- The dashboard is available only in File Server mode.
