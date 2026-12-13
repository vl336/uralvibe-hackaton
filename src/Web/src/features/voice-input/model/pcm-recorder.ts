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

type MicrophonePcmHandle = {
  sampleRate: number;
  stop: () => Promise<void>;
  abort: () => void;
};

async function openMicrophonePcmStream(
  onSamples: (samples: Float32Array, sourceRate: number) => void,
): Promise<MicrophonePcmHandle> {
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
      onSamples(event.inputBuffer.getChannelData(0), sourceRate);
    };

    source.connect(processor);
    processor.connect(sink);
    sink.connect(context.destination);

    return {
      sampleRate: sourceRate,
      stop: cleanup,
      abort: () => {
        void cleanup();
      },
    };
  } catch (err) {
    await cleanup();
    throw err;
  }
}

export async function startPcmStreaming(
  onChunk: (pcm16Buffer: ArrayBuffer) => void,
): Promise<PcmStreamingSession> {
  const handle = await openMicrophonePcmStream((channelData, sourceRate) => {
    const resampled = resample(channelData, sourceRate, TARGET_SAMPLE_RATE);
    const pcm = encodeLinear16(resampled);
    if (pcm.byteLength > 0) {
      onChunk(pcm.buffer as ArrayBuffer);
    }
  });

  return {
    stop: handle.stop,
    abort: handle.abort,
  };
}

export async function startPcmRecording(): Promise<PcmRecording> {
  const chunks: Float32Array[] = [];
  const handle = await openMicrophonePcmStream((channelData) => {
    chunks.push(new Float32Array(channelData));
  });

  return {
    async stop() {
      await handle.stop();
      const merged = mergeChunks(chunks);
      const resampled = resample(merged, handle.sampleRate, TARGET_SAMPLE_RATE);
      const pcm = encodeLinear16(resampled);
      return new Blob([pcm.buffer as ArrayBuffer], { type: 'audio/pcm' });
    },
    abort: handle.abort,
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
