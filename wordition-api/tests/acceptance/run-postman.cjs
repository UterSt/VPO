const newman = require('newman');
const fs = require('node:fs');
const path = require('node:path');
const folder = path.resolve(__dirname, '../../docs/lab4/evidence/postman');
fs.mkdirSync(folder, { recursive: true });
newman.run({ collection: require('./wordition.postman_collection.json'), environment: require('./local.postman_environment.json'),
  reporters: ['cli'], timeoutRequest: 15000, insecure: false }, (err, summary) => {
  if (err) { console.error(err.message); process.exitCode = 2; return; }
  // Do not export Newman summary's headers, cookies, environment or issued JWTs.
  const results = summary.run.executions.map(x => ({ name: x.item.name, method: x.request.method,
    status: x.response?.code, responseTimeMs: x.response?.responseTime,
    assertions: (x.assertions || []).map(a => ({ name: a.assertion, passed: !a.error, error: a.error?.message })),
    requestError: x.requestError?.message }));
  const output = { started: summary.run.timings.started, completed: summary.run.timings.completed,
    stats: summary.run.stats, results, failed: summary.run.failures.length };
  fs.writeFileSync(path.join(folder, 'results.json'), JSON.stringify(output, null, 2));
  const esc = x => String(x ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
  fs.writeFileSync(path.join(folder,'index.html'), `<!doctype html><meta charset="utf-8"><title>Wordition Postman</title><style>body{font:15px Arial;padding:30px}table{border-collapse:collapse;width:100%}td,th{border:1px solid #aaa;padding:8px;text-align:left}.bad{background:#ffe8e8}</style><h1>Postman / Newman: actual results</h1><p>${results.length} requests; ${output.failed} failures. Local API and real PostgreSQL; deterministic translation HTTP fixture.</p><table><tr><th>Request</th><th>HTTP</th><th>ms</th><th>Assertions</th></tr>${results.map(x=>`<tr class="${x.assertions.some(a=>!a.passed)?'bad':''}"><td>${esc(x.name)}</td><td>${x.status}</td><td>${x.responseTimeMs}</td><td>${x.assertions.map(a=>esc((a.passed?'PASS ':'FAIL ')+a.name+(a.error?': '+a.error:''))).join('<br>')}</td></tr>`).join('')}</table>`);
  process.exitCode = output.failed ? 1 : 0;
});
