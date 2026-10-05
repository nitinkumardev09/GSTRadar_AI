async function inspect() {
  const r = await fetch('http://localhost:1016/bundle.js');
  const t = await r.text();
  const start = t.indexOf('./src/pages/Home.mujs');
  const homeCode = t.substring(start, start + 70000);
  const lines = homeCode.split('\n');
  for (let i = 1180; i < lines.length; i++) {
    console.log(`${i}: ${lines[i]}`);
  }
}
inspect();
