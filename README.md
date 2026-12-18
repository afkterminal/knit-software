# Loop knitwear studio demo

## Windows app launcher

Double-click **`LoopStudio.exe`** to start the app in your default browser. The executable contains all three application files and runs offline, without Node.js, installation or administrator access. It requires Windows with .NET Framework 4.x (normally available on Windows 10/11) and a modern browser such as Edge or Chrome.

The launcher serves embedded files only on `http://127.0.0.1:4174/`. It stays in the Windows notification area: right-click its icon to **Open Loop Studio** or **Quit Loop Studio**. Launching the executable again reopens the running app. Closing the browser tab does not stop the launcher. Save your work before quitting.

Browser data stays on this computer, in this browser profile. The launcher uses a different browser origin from `localhost:4173` and direct file access: export JSON from your previous demo and import it into the launcher to transfer existing work. It does not upload or synchronize projects.

`LoopStudio.exe` is an unsigned demo build. Its complete C# source and build script are in `launcher/`. Rebuild after changing the web application files:

```powershell
node .\launcher\build.cjs
```

Node.js is needed only by this development build script, not to run the executable.

To run the embedded-server self-test without opening the browser or tray UI:

```powershell
$testReport = Join-Path $env:TEMP 'loop-launcher-test.txt'
$testProcess = Start-Process -FilePath '.\LoopStudio.exe' -ArgumentList '--self-test', ('"' + $testReport + '"') -WindowStyle Hidden -Wait -PassThru
Get-Content -LiteralPath $testReport
if ($testProcess.ExitCode -ne 0) { throw 'Launcher self-test failed' }
```

## Browser-only startup

Open `index.html` directly in Microsoft Edge or Chrome on Windows. The application needs no installation, internet connection, external fonts, libraries, or cloud services.

For local browser serving, run `node server.js` (or `npm start`) and open http://localhost:4173. The server binds only to the local computer. The same three static application files can be hosted on a company web server for online access. This demo has no shared backend, authentication, multiuser synchronization, or machine connection. Online and offline copies do not synchronize automatically.

## Try it

1. Change the color, size, and stitch structure in Design overview.
2. Edit the base measurements and finished swatch gauge in Measurements & sizing. Review calculated counts and the sample size grading.
3. Paint a colorwork repeat in Stitch editor and export it as SVG.
4. Edit the yarn in Yarn library.
5. Save project, reload, and confirm the local data persists.
6. Export tech pack, then Print / Save as PDF. Export editable JSON to transfer the project to another computer or keep a backup. Measurement CSV is also available.
7. Import a previously exported project with the upload icon beside Save project.

## Important demo boundaries

- Designed for discussion with a 10–20-person team; it does not implement concurrent users.
- Data is stored in this browser on this device. Browser cleanup can remove it. Export JSON backups. Direct file browser storage behavior varies; use the local server if local persistence is unavailable.
- History records save events, not restorable revision snapshots.
- Selected base size anchors sample grade rules. They are illustrative and require technical fit approval.
- Counts use finished gauge: width × stitch gauge / 10, rounded to an even count; length × row gauge / 10, rounded to whole rows. No extra shrinkage, edge, seam or shaping allowance is applied.
- Flats and textures are illustrative previews, not production patterns or physically simulated fabrics. The neckline and body/sleeve dimensions affect the flat; rib depth is currently a specification value only.
- The colorwork reference is separate from the selected base stitch structure. It is not compiled into knitting instructions.
- STOLL model, controller, gauge and available programming interfaces remain unknown. There is no SINTRAL, JAC, SET or executable knitout exporter. Never send demo outputs directly to a machine.
- The tech pack is a development draft. Yarn consumption, costing and approvals remain to be completed.

## Maintenance

`app.js`: application state, schema validation, calculations, rendering and exports.
`styles.css`: responsive layout and print styling.
`server.js`: optional local static server, built-in Node modules only.

Run `npm test` (or `node checks.cjs`) for domain, validation, rendering, save/reload, export and chart-edit smoke checks. Run `npm run check` for JavaScript syntax checks. These checks use a minimal DOM stub; they do not verify browser layout, actual browser downloads or the print dialog.

The web application has no third-party libraries or assets. The optional executable uses Windows .NET Framework libraries; the optional development server uses Node.js. All application and launcher source is present here; no third-party code license is applied to the company's authored code. Project schema version is 1. Before a production release, separate domain calculations from rendering, add immutable revisions, automated domain/import/export tests, access controls, and documented backup/restore procedures.

STOLL reference: https://www.stoll.com/en/products-and-solutions/software/create-family/kinnovation-create-plus/
