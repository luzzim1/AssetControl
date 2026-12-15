const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const { execFileSync } = require('node:child_process');

const patterns = {
  PrivateKey: /-----BEGIN (?:RSA |EC |OPENSSH |ENCRYPTED )?PRIVATE KEY-----/,
  ProviderToken: /(?:gh[pousr]_[A-Za-z0-9]{30,512}|github_pat_[A-Za-z0-9_]{30,512}|AKIA[A-Z0-9]{16}|sk-[A-Za-z0-9_-]{32,512})/,
  CredentialInUrl: /https?:\/\/[^\s/:"<>]+:[^\s/@"<>]+@/i,
  JwtLiteral: /\beyJ[A-Za-z0-9_-]{8,4096}\.[A-Za-z0-9_-]{8,4096}\.[A-Za-z0-9_-]{16,4096}\b/,
  SigningKeyLiteral: /["'](?:Jwt:SigningKey|SigningKey)["']\s*:\s*["'][A-Za-z0-9+/=_-]{32,512}["']/,
};

function inspect(text) {
  return Object.entries(patterns).filter(([, pattern]) => pattern.test(text)).map(([category]) => category);
}

function isBinaryArtifact(bytes) {
  const prefix = bytes.subarray(0, 4).toString('hex');
  const utf16 = prefix.startsWith('fffe') || prefix.startsWith('feff');

  return prefix.startsWith('4d5a') || prefix === '7f454c46' || prefix === '504b0304'
    || (bytes.includes(0) && !utf16);
}

if (process.argv.includes('--self-test')) {
  assert.ok(inspect('ghp_' + 'a'.repeat(36)).includes('ProviderToken'));
  assert.ok(inspect('-----BEGIN ' + 'PRIVATE KEY-----').includes('PrivateKey'));
  assert.ok(inspect('https://' + 'example:canary-password@example.test').includes('CredentialInUrl'));
  assert.equal(inspect('fixture.Password; RandomNumberGenerator.GetBytes(64)').length, 0);
  assert.ok(isBinaryArtifact(Buffer.from([0x4d, 0x5a, 0x00, 0x00])));
  assert.ok(isBinaryArtifact(Buffer.from([0x7f, 0x45, 0x4c, 0x46])));
  assert.ok(isBinaryArtifact(Buffer.from([0x50, 0x4b, 0x03, 0x04])));
  assert.equal(isBinaryArtifact(Buffer.from('public source text')), false);
  console.log('PASS: publication scanner canaries and safe source samples.');
  process.exit(0);
}

const root = process.cwd();
const findings = [];
const files = execFileSync('git', ['ls-files', '--cached', '--others', '--exclude-standard', '-z'], { encoding: 'utf8' })
  .split('\0').filter(Boolean);
const forbiddenFile = /(?:^|\/)(?:\.env(?:\.|$)|secrets\.json$|appsettings\.Local\.json$|(?:\.local|\.vs|bin|obj|node_modules|TestResults)\/)|\.(?:pfx|p12|key|pem|bak|bkp|mdf|ldf|log|trx|dll|exe|pdb|nupkg|snupkg|msi|msix|cab|zip|7z|tar|gz|so|dylib|lib|a)$/i;

for (const file of new Set(files)) {
  const absolute = path.join(root, file);
  if (!fs.existsSync(absolute) || !fs.statSync(absolute).isFile()) continue;
  if (forbiddenFile.test(file) && path.basename(file) !== '.env.example')
    findings.push({ category: 'SensitiveFileCandidate', location: file });
  for (const category of inspect(file)) findings.push({ category, location: file });
  const bytes = fs.readFileSync(absolute);
  if (isBinaryArtifact(bytes)) findings.push({ category: 'BinaryArtifact', location: file });
  for (const category of inspect(bytes.toString('utf8'))) findings.push({ category, location: file });
}

if (process.argv.includes('--history')) {
  const objects = execFileSync('git', ['cat-file', '--batch-all-objects', '--batch-check=%(objectname) %(objecttype) %(objectsize)'], { encoding: 'utf8' })
    .trim().split('\n').filter(line => / (?:blob|commit|tag) /.test(line)).map(line => line.split(' ')[0]);
  if (objects.length) {
    const batch = execFileSync('git', ['cat-file', '--batch'], {
      input: objects.join('\n') + '\n', maxBuffer: 128 * 1024 * 1024,
    });
    let offset = 0;
    for (const hash of objects) {
      const end = batch.indexOf(10, offset);
      const size = Number(batch.subarray(offset, end).toString('utf8').split(' ')[2]);
      const bytes = batch.subarray(end + 1, end + size + 1);
      if (isBinaryArtifact(bytes)) findings.push({ category: 'BinaryArtifact', location: `GitBlob:${hash}` });
      for (const category of inspect(bytes.toString('utf8')))
        findings.push({ category, location: `GitBlob:${hash}` });
      offset = end + size + 2;
    }
  }
}

for (const finding of findings) console.error(`${finding.category}: ${finding.location}`);
console.log(`Publication guard: ${files.length} file candidates, ${findings.length} findings. Values are never emitted.`);
process.exitCode = findings.length ? 1 : 0;
