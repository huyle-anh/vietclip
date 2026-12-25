const sentences = new Intl.Segmenter('en', {granularity: 'sentence'});

export function* chunks(text, fits) {
  for (const paragraph of text.split(/\r?\n/)) {
    let pending = '';
    for (const {segment} of sentences.segment(paragraph)) {
      let rest = segment.trim();
      const combined = (pending + ' ' + rest).trim();
      if (fits(combined)) {
        pending = combined;
        continue;
      }
      if (pending) yield pending;
      while (rest && !fits(rest)) {
        const chars = Array.from(rest);
        let low = 0, high = chars.length;
        while (high - low > 1) {
          const mid = (low + high) >> 1;
          if (fits(chars.slice(0, mid).join(''))) low = mid;
          else high = mid;
        }
        if (!low) throw Error('Token limit');
        const prefix = chars.slice(0, low).join('');
        const cut = prefix.lastIndexOf(' ') > 0 ? prefix.lastIndexOf(' ') : prefix.length;
        yield rest.slice(0, cut);
        rest = rest.slice(cut).trimStart();
      }
      pending = rest;
    }
    if (pending) yield pending;
    yield '\n';
  }
}

export function scheduler(translate, fits, reply) {
  const cache = new Map();
  let current, busy = false;
  async function drain() {
    busy = true;
    while (current) {
      const job = current;
      try {
        let result = cache.get(job.text);
        if (!result) {
          const parts = [];
          for (const piece of chunks(job.text, fits)) {
            if (current !== job) break;
            parts.push(piece === '\n' ? piece : await translate(piece));
          }
          if (current !== job) continue;
          result = parts.join(' ').replace(/ *\n */g, '\n').trim();
          if (!result) throw Error('Empty translation');
        }
        cache.delete(job.text);
        cache.set(job.text, result);
        if (cache.size > 100) cache.delete(cache.keys().next().value);
        reply({id: job.id, result});
      } catch {
        if (current === job) reply({id: job.id, error: true});
      }
      if (current === job) current = null;
    }
    busy = false;
  }
  return job => {
    current = job?.text ? job : null;
    if (!busy && current) void drain();
  };
}

export async function initialize({env, pipeline}, directory, offline, send) {
  env.cacheDir = directory;
  env.localModelPath = env.cacheDir + '/';
  const load = local_files_only => pipeline('translation', 'Xenova/opus-mt-en-vi', {
    device: 'cpu', dtype: 'q8', local_files_only,
    session_options: {intraOpNumThreads: 2}
  });
  let model;
  try {
    model = await load(true);
  } catch {
    if (offline) throw Error();
    send({status: 'download'});
    model = await load(false);
  }
  env.allowRemoteModels = false;
  const translate = async text => {
    const [output] = await model(text, {num_beams: 1, max_new_tokens: 500});
    return output.translation_text.trim();
  };
  await translate('Hello');
  return scheduler(translate, text =>
    model.tokenizer(text, {truncation: false}).input_ids.data.length <= 240, send);
}
