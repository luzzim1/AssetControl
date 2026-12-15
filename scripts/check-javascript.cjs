const fs = require('node:fs'),
  path = require('node:path'),
  vm = require('node:vm');
const root = path.resolve(__dirname, '../src/AssetControl.API/wwwroot/js');
let count = 0;

function check(dir) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const file = path.join(dir, entry.name);

    if (entry.isDirectory()) check(file);
    else if (file.endsWith('.js')) {
      new vm.SourceTextModule(fs.readFileSync(file, 'utf8'), { identifier: file });
      count++;
    }
  }
}

check(root);
console.log(`PASS: ${count} JavaScript modules parsed.`);
