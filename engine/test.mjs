import test from 'node:test';
import assert from 'node:assert/strict';
import {setImmediate as tick} from 'node:timers/promises';
import {chunks, scheduler, initialize} from './core.mjs';

test('sentences, paragraphs, unbroken unicode and limits', () => {
  const text = 'Hello. World!\nLong word 😀😀😀😀😀😀😀😀';
  const parts = [...chunks(text, s => Array.from(s).length <= 7)];
  assert.deepEqual(parts.slice(0, 3), ['Hello.', 'World!', '\n']);
  assert.ok(parts.every(s => Array.from(s).length <= 7 && s.isWellFormed()));
  assert.equal(parts.join('').replaceAll(' ', ''), text.replaceAll(' ', '')+'\n');
});
test('replace pending work and cancel stale output', async () => {
  const out = [], calls = [];
  const submit = scheduler(async s => {calls.push(s); await tick(); return s}, () => true, r => out.push(r));
  submit({id:1,text:'a\nb'});
  submit({id:2,text:'c'});
  submit({id:3,text:'d'});
  await tick(); await tick();
  assert.deepEqual(calls, ['a','d']);
  assert.deepEqual(out, [{id:3,result:'d'}]);
  submit({id:4,text:'e'});
  submit(null);
  await tick();
  assert.equal(out.length,1);
});
test('100 recent results, errors do not poison queue', async () => {
  let calls = 0;
  const out = [];
  const submit = scheduler(async s => {calls++; if(s==='fail') throw Error(); return s}, () => true, r => out.push(r));
  for (let id=0;id<101;id++) { submit({id,text:String(id)}); await tick(); }
  for (const text of ['1','0','fail','1']) {submit({text}); await tick();}
  assert.equal(calls,103);
  assert.ok(out.at(-2).error);
  assert.equal(out.at(-1).result,'1');
});

test('download once, reload locally, translate only after network disabled', async () => {
  let cached = false;
  const frames = [];
  async function start(offline) {
    const env = {};
    async function pipeline(type, name, options) {
      assert.equal(options.dtype, 'q8');
      if (options.local_files_only && !cached) throw Error('missing');
      if (!options.local_files_only) assert.equal(offline, false);
      cached = true;
      const model = async text => {
        assert.equal(env.allowRemoteModels, false);
        return [{translation_text: text === 'Development' ? 'Sự phát triển' : 'Xin chào'}];
      };
      model.tokenizer = text => ({input_ids:{data:Array.from(text)}});
      return model;
    }
    const submit = await initialize({env,pipeline}, 'cache', offline, frame => frames.push(frame));
    submit({id:1,text:'Development'});
    await tick();
  }
  await assert.rejects(start(true));
  await start(false);
  await start(true);
  const expected = {id:1,result:'Sự phát triển'};
  assert.deepEqual(frames,[{status:'download'},expected,expected]);
});
