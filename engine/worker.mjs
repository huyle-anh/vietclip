import {createInterface} from 'node:readline';
import {initialize} from './core.mjs';

const send = data => process.stdout.write(JSON.stringify(data) + '\n');
console.log = console.warn = console.error = () => {};
let enqueue;
const input = createInterface({input: process.stdin});
input.on('close', () => process.exit(0));
input.on('line', line => {
  try {
    enqueue?.(JSON.parse(line));
  } catch {
    return;
  }
});

try {
  enqueue = await initialize(await import('@huggingface/transformers'), process.argv[2],
    process.argv.includes('--offline'), send);
  send({status: 'ready'});
} catch {
  send({status: 'failed'});
  input.close();
}
