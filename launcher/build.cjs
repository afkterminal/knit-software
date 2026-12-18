// Development-only build tool. Running LoopStudio.exe does not require Node.js.
const { spawnSync } = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
if (process.platform !== 'win32') throw new Error('Build the launcher on Windows with .NET Framework 4.x installed.');
const root = path.resolve(__dirname, '..');
const windows = process.env.WINDIR || 'C:\\Windows';
const compiler = ['Framework64', 'Framework'].map(folder => path.join(windows, 'Microsoft.NET', folder, 'v4.0.30319', 'csc.exe')).find(file => fs.existsSync(file));
if (!compiler) throw new Error('The .NET Framework 4.x C# compiler is required.');
const output = path.join(root, 'LoopStudio.exe');
const args = ['/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/warnaserror+', `/out:${output}`, '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll', ...['index.html', 'app.js', 'styles.css'].map(file => `/resource:${path.join(root, file)},Loop.${file}`), path.join(__dirname, 'LoopStudio.cs')];
const result = spawnSync(compiler, args, { stdio: 'inherit', windowsHide: true });
if (result.error) throw result.error;
if (result.status !== 0) process.exit(result.status || 1);
console.log(`Built ${output} (${fs.statSync(output).size} bytes)`);
console.log(`SHA256 ${crypto.createHash('sha256').update(fs.readFileSync(output)).digest('hex')}`);
