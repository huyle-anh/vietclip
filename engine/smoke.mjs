import {spawn} from 'node:child_process';
import {createInterface} from 'node:readline';
import {mkdtemp, rm} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import assert from 'node:assert/strict';

const cache = await mkdtemp(join(tmpdir(), 'vietclip-'));
async function run(offline) {
  const child = spawn(process.execPath, ['worker.mjs', cache, ...(offline ? ['--offline'] : [])],
    {cwd: process.argv[2], stdio: ['pipe','pipe','inherit'], timeout: 600000});
  const closed = new Promise(resolve => child.on('close', resolve));
  try {
    let start;
    for await (const line of createInterface({input: child.stdout})) {
      const frame = JSON.parse(line);
      if (frame.status === 'download' && !offline) continue;
      if (frame.status === 'ready') {
        start = performance.now();
        child.stdin.write(JSON.stringify({id: 1, text: 'Development'}) + '\n');
        continue;
      }
      assert.equal(frame.id, 1);
      assert.ok(frame.result?.trim());
      console.log({offline, elapsedMs: performance.now()-start, result:frame.result});
      return frame.result;
    }
    throw Error('No translation');
  } finally {
    child.kill();
    await closed;
  }
}
try {
  const first = await run(false);
  assert.equal(await run(true), first);
} finally {
  await rm(cache, {recursive:true, force:true});
}
