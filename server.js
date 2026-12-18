// Company-owned demo server. Uses only built-in Node.js modules.
const http=require('node:http');
const fs=require('node:fs');
const path=require('node:path');
const port=Number(process.env.PORT)||4173;
const files={'/':'index.html','/index.html':'index.html','/styles.css':'styles.css','/app.js':'app.js'};
const types={'.html':'text/html; charset=utf-8','.css':'text/css; charset=utf-8','.js':'text/javascript; charset=utf-8'};
http.createServer((req,res)=>{const pathname=new URL(req.url,'http://localhost').pathname;const file=files[pathname];if(!file){res.writeHead(404);return res.end('Not found')}fs.readFile(path.join(__dirname,file),(err,data)=>{if(err){res.writeHead(500);return res.end('Unable to load demo')}res.writeHead(200,{'Content-Type':types[path.extname(file)],'X-Content-Type-Options':'nosniff','Cache-Control':'no-cache'});res.end(data)})}).listen(port,'127.0.0.1',()=>console.log(`Loop demo: http://localhost:${port}`));
