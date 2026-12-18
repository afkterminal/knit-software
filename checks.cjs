// Domain and rendering smoke checks; browser layout still needs visual review.
const fs = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const elements = new Map();
const handlers = {};
const local = new Map();
const makeElement = () => ({innerHTML:'',textContent:'',classList:{add(){},remove(){},toggle(){}},addEventListener(name,fn){this[name]=fn},click(){},dataset:{},value:''});
const context = vm.createContext({
  console, structuredClone, Date, JSON, Math, Number, String, Array, Object,
  setTimeout:()=>0,clearTimeout(){},Blob,URL,
  document:{querySelector(s){if(s==='#texture')return null;if(!elements.has(s))elements.set(s,makeElement());return elements.get(s)},querySelectorAll(){return []},addEventListener(name,fn){handlers[name]=fn},createElement:makeElement},
  localStorage:{getItem:k=>local.get(k)||null,setItem:(k,v)=>local.set(k,v)},
  window:{addEventListener(){},print(){}},location:{protocol:'file:'},navigator:{onLine:false},confirm:()=>true,
});
vm.runInContext(fs.readFileSync('app.js','utf8'),context);
const run=s=>vm.runInContext(s,context);
assert.equal(run('counts().stitches'),118);
assert.equal(run('counts().rows'),186);
assert.equal(run('validate(JSON.parse(JSON.stringify(project))).chart.length'),384);
for(const expression of ['{...project,width:-1}','{...project,gaugeRows:0}','{...project,neck:project.width}','{...project,schemaVersion:99}','{...project,chart:[1]}','{...project,color:999}'])assert.throws(()=>run(`validate(${expression})`));
assert.ok(run('overview()').includes('Parametric preview'));
assert.ok(run('measurements()').includes('118'));
assert.ok(run('stitchEditor()').includes('data-cell="383"'));
assert.ok(!run('techpack()').includes('<input'));
assert.ok(run('production()').includes('not generate SINTRAL'));
run('project.name="<img src=x onerror=alert(1)>"');
assert.ok(!run('overview()').includes('<img src=x'));
run('project=structuredClone(initial); project.width=60; markDirty(); save()');
assert.equal(JSON.parse(local.get('loop-project-v1')).width,60);
assert.equal(JSON.parse(local.get('loop-history-v1')).length,1);
run('project=validate(JSON.parse(localStorage.getItem(STORAGE)))');
assert.equal(run('counts().stitches'),132);
run('var captured=[]; download=(name,text,type)=>captured.push({name,text,type}); exportCSV(); exportJSON()');
assert.equal(run('captured[0].text.split("\\r\\n").length'),6);
assert.equal(run('JSON.parse(captured[1].text).width'),60);
run('project=structuredClone(initial)');
const click=handlers.click;
click({target:{closest(){return {dataset:{cell:'0'},style:{},setAttribute(){}}}}});
assert.equal(run('project.chart[0]'),1);
assert.ok(run('dirty'));
console.log('Passed domain, validation, HTML generation, save/reload, CSV/JSON export and chart-edit smoke checks.');
