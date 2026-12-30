// Zips a .app bundle keeping Unix permission bits, so the Mac keeps the binaries executable after unzip.
const archiver = require('archiver'); const fs = require('fs'); const path = require('path');
const [,, src, out] = process.argv;
const archive = archiver('zip', { zlib: { level: 6 } });
archive.on('error', e => { console.error(e); process.exit(1); });
const dst = fs.createWriteStream(out); dst.on('close', () => console.log(out, archive.pointer() + ' bytes'));
archive.pipe(dst);
function walk(dir, name) {
  for (const ent of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, ent.name), rel = name + '/' + ent.name;
    if (ent.isDirectory()) { archive.append(null, { name: rel + '/', type: 'directory', mode: 0o755 }); walk(full, rel); }
    else {
      const exe = /\.(dylib)$/.test(ent.name) || /^(PixelReef|createdump)$/.test(ent.name);
      archive.append(fs.createReadStream(full), { name: rel, mode: exe ? 0o755 : 0o644 });
    }
  }
}
archive.append(null, { name: 'PixelReef.app/', type: 'directory', mode: 0o755 });
walk(src, 'PixelReef.app');
archive.finalize();
