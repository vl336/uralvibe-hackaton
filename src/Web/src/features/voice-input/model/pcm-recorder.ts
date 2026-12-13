const TARGET_SAMPLE_RATE = 16_000;
const BUFFER_SIZE = 4096;

export type PcmRecording = {
  stop: () => Promise<Blob>;
  abort: () => void;
};

export type PcmStreamingSession = {
  stop: () => Promise<void>;
  abort: () => void;
};

type AudioWindow = Window & {
  webkitAudioContext?: typeof AudioContext;
};

export async function startPcmStreaming(
  onChunk: (pcm16Buffer: ArrayBuffer) => void,
): Promise<PcmStreamingSession> {
  if (!navigator.mediaDevices?.getUserMedia) {
    throw new Error('Браузер не поддерживает запись с микрофона.');
  }

  const AudioCtx = window.AudioContext ?? (window as AudioWindow).webkitAudioContext;
  if (!AudioCtx) {
    throw new Error('Браузер не поддерживает обработку звука.');
  }

  const stream = await navigator.mediaDevices.getUserMedia({
    audio: {
      channelCount: 1,
      echoCancellation: true,
      noiseSuppression: true,
    },
  });

  let context: AudioContext | null = null;
  let source: MediaStreamAudioSourceNode | null = null;
  let processor: ScriptProcessorNode | null = null;
  let sink: GainNode | null = null;
  let closed = false;

  async function cleanup() {
    if (closed) return;
    closed = true;
    if (processor) {
      processor.onaudioprocess = null;
      processor.disconnect();
    }
    source?.disconnect();
    sink?.disconnect();
    for (const track of stream.getTracks()) {
      track.stop();
    }
    if (context && context.state !== 'closed') {
      await context.close().catch(() => undefined);
    }
  }

  try {
    context = new AudioCtx();
    if (context.state === 'suspended') {
      await context.resume();
    }

    const sourceRate = context.sampleRate;
    source = context.createMediaStreamSource(stream);
    processor = context.createScriptProcessor(BUFFER_SIZE, 1, 1);
    sink = context.createGain();
    sink.gain.value = 0;

    processor.onaudioprocess = (event) => {
      if (closed) return;
      const channelData = event.inputBuffer.getChannelData(0);
      const resampled = resample(channelData, sourceRate, TARGET_SAMPLE_RATE);
      const pcm = encodeLinear16(resampled);
      if (pcm.byteLength > 0) {
        onChunk(pcm.buffer as ArrayBuffer);
      }
    };

    source.connect(processor);
    processor.connect(sink);
    sink.connect(context.destination);
  } catch (err) {
    await cleanup();
    throw err;
  }

  return {
    async stop() {
      await cleanup();
    },
    abort() {
      void cleanup();
    },
  };
}

export async function startPcmRecording(): Promise<PcmRecording> {
  if (!navigator.mediaDevices?.getUserMedia) {
    throw new Error('Браузер не поддерживает запись с микрофона.');
  }

  const AudioCtx = window.AudioContext ?? (window as AudioWindow).webkitAudioContext;
  if (!AudioCtx) {
    throw new Error('Браузер не поддерживает обработку звука.');
  }

  const stream = await navigator.mediaDevices.getUserMedia({
    audio: {
      channelCount: 1,
      echoCancellation: true,
      noiseSuppression: true,
    },
  });

  let context: AudioContext | null = null;
  let source: MediaStreamAudioSourceNode | null = null;
  let processor: ScriptProcessorNode | null = null;
  let sink: GainNode | null = null;
  const chunks: Float32Array[] = [];
  let closed = false;

  async function cleanup() {
    if (closed) return;
    closed = true;
    if (processor) {
      processor.onaudioprocess = null;
      processor.disconnect();
    }
    source?.disconnect();
    sink?.disconnect();
    for (const track of stream.getTracks()) {
      track.stop();
    }
    if (context && context.state !== 'closed') {
      await context.close().catch(() => undefined);
    }
  }

  try {
    context = new AudioCtx();
    if (context.state === 'suspended') {
      await context.resume();
    }

    source = context.createMediaStreamSource(stream);
    processor = context.createScriptProcessor(BUFFER_SIZE, 1, 1);
    sink = context.createGain();
    sink.gain.value = 0;

    processor.onaudioprocess = (event) => {
      if (closed) return;
      const channelData = event.inputBuffer.getChannelData(0);
      chunks.push(new Float32Array(channelData));
    };

    source.connect(processor);
    processor.connect(sink);
    sink.connect(context.destination);
  } catch (err) {
    await cleanup();
    throw err;
  }

  return {
    async stop() {
      const sampleRate = context?.sampleRate ?? TARGET_SAMPLE_RATE;
      await cleanup();
      const merged = mergeChunks(chunks);
      const resampled = resample(merged, sampleRate, TARGET_SAMPLE_RATE);
      const pcm = encodeLinear16(resampled);
      return new Blob([pcm.buffer as ArrayBuffer], { type: 'audio/pcm' });
    },
    abort() {
      void cleanup();
    },
  };
}

function mergeChunks(chunks: readonly Float32Array[]): Float32Array {
  let totalLength = 0;
  for (const chunk of chunks) {
    totalLength += chunk.length;
  }

  const result = new Float32Array(totalLength);
  let offset = 0;
  for (const chunk of chunks) {
    result.set(chunk, offset);
    offset += chunk.length;
  }
  return result;
}

function resample(samples: Float32Array, sourceRate: number, targetRate: number): Float32Array {
  if (sourceRate === targetRate || samples.length === 0) {
    return samples;
  }

  const ratio = sourceRate / targetRate;
  const targetLength = Math.max(1, Math.round(samples.length / ratio));
  const result = new Float32Array(targetLength);

  if (sourceRate > targetRate) {
    for (let i = 0; i < targetLength; i++) {
      const start = Math.floor(i * ratio);
      const end = Math.min(samples.length, Math.floor((i + 1) * ratio));
      let sum = 0;
      let count = 0;
      for (let j = start; j < end; j++) {
        sum += samples[j];
        count++;
      }
      result[i] = count > 0 ? sum / count : samples[Math.min(start, samples.length - 1)];
    }
    return result;
  }

  for (let i = 0; i < targetLength; i++) {
    const position = i * ratio;
    const left = Math.min(samples.length - 1, Math.floor(position));
    const right = Math.min(samples.length - 1, left + 1);
    const weight = position - left;
    result[i] = samples[left] * (1 - weight) + samples[right] * weight;
  }

  return result;
}

function encodeLinear16(samples: Float32Array): Int16Array {
  const pcm = new Int16Array(samples.length);
  for (let i = 0; i < samples.length; i++) {
    const clamped = Math.max(-1, Math.min(1, samples[i]));
    pcm[i] = clamped < 0 ? Math.round(clamped * 0x8000) : Math.round(clamped * 0x7fff);
  }
  return pcm;
}
