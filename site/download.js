(() => {
  const input = document.getElementById('zip-file');
  const result = document.getElementById('zip-state');
  const expected = document.getElementById('expected').textContent.trim();
  let revision = 0;
  input.onchange = async () => {
    const version = ++revision;
    const file = input.files[0];
    if (!file) { result.value = 'Waiting for a file.'; return; }
    if (file.size > 100000000) { result.value = 'This file is larger than this release. Choose the original ZIP.'; return; }
    result.value = 'Checking the file…';
    try {
      const hash = await crypto.subtle.digest('SHA-256', await file.arrayBuffer());
      if (version !== revision) return;
      const actual = Array.from(new Uint8Array(hash), n => n.toString(16).padStart(2,'0')).join('');
      result.value = actual === expected ? 'Match. This ZIP is identical to Muzu 0.1.0 Preview 1.' :
        'Checksum mismatch. Do not run this file. Download the ZIP again from the release page.';
    } catch {
      if (version === revision) result.value = 'Unable to verify. Use HTTPS or localhost, or follow the PowerShell steps in Help.';
    }
  };
})();
