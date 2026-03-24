use cpal::traits::{DeviceTrait, HostTrait, StreamTrait};
use cpal::{FromSample, Sample, SizedSample};
use rubato::{FftFixedIn, Resampler};
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{mpsc, Arc};

use super::types::{AudioChunk, MicDevice};

pub const TARGET_RATE: u32 = 16000;
const CHUNK_SIZE: usize = 1024;

// ============================================================
// FrameResampler: rubato FFT wrapper
// ============================================================

pub struct FrameResampler {
    resampler: Option<FftFixedIn<f32>>,
    chunk_in: usize,
    in_buf: Vec<f32>,
}

impl FrameResampler {
    pub fn new(in_hz: usize, out_hz: usize) -> Self {
        let resampler = (in_hz != out_hz).then(|| {
            FftFixedIn::<f32>::new(in_hz, out_hz, CHUNK_SIZE, 1, 1)
                .expect("Khong tao duoc resampler")
        });
        Self {
            resampler,
            chunk_in: CHUNK_SIZE,
            in_buf: Vec::with_capacity(CHUNK_SIZE),
        }
    }

    pub fn push(&mut self, mut src: &[f32], mut emit: impl FnMut(&[f32])) {
        if self.resampler.is_none() {
            emit(src);
            return;
        }
        while !src.is_empty() {
            let take = (self.chunk_in - self.in_buf.len()).min(src.len());
            self.in_buf.extend_from_slice(&src[..take]);
            src = &src[take..];
            if self.in_buf.len() == self.chunk_in {
                if let Ok(out) = self
                    .resampler
                    .as_mut()
                    .unwrap()
                    .process(&[&self.in_buf[..]], None)
                {
                    emit(&out[0]);
                }
                self.in_buf.clear();
            }
        }
    }

    pub fn finish(&mut self, mut emit: impl FnMut(&[f32])) {
        if let Some(ref mut r) = self.resampler {
            if !self.in_buf.is_empty() {
                self.in_buf.resize(self.chunk_in, 0.0);
                if let Ok(out) = r.process(&[&self.in_buf[..]], None) {
                    (emit)(&out[0]);
                }
            }
        }
    }
}

// ============================================================
// Mic helpers
// ============================================================

/// Liet ke tat ca mic devices
pub fn list_devices() -> Vec<MicDevice> {
    let host = cpal::default_host();
    let default_name = host
        .default_input_device()
        .and_then(|d| d.name().ok())
        .unwrap_or_default();

    let mut devices = Vec::new();
    if let Ok(input_devices) = host.input_devices() {
        for device in input_devices {
            if let Ok(name) = device.name() {
                devices.push(MicDevice {
                    is_default: name == default_name,
                    name,
                });
            }
        }
    }
    devices
}

/// Lay device theo ten, None = default
pub fn get_device(name: Option<&str>) -> Result<cpal::Device, String> {
    let host = cpal::default_host();
    match name {
        Some(target) => {
            if let Ok(devices) = host.input_devices() {
                for device in devices {
                    if device.name().ok().as_deref() == Some(target) {
                        return Ok(device);
                    }
                }
            }
            Err(format!("Khong tim thay mic: {}", target))
        }
        None => host
            .default_input_device()
            .ok_or_else(|| "Khong tim thay mic mac dinh".to_string()),
    }
}

/// Chon config tot nhat cho device (uu tien F32, ho tro 16kHz)
pub fn get_preferred_config(
    device: &cpal::Device,
) -> Result<cpal::SupportedStreamConfig, String> {
    let supported = device
        .supported_input_configs()
        .map_err(|e| e.to_string())?;
    let mut best: Option<cpal::SupportedStreamConfigRange> = None;
    for range in supported {
        if range.min_sample_rate().0 <= TARGET_RATE
            && range.max_sample_rate().0 >= TARGET_RATE
        {
            let better = best.as_ref().map_or(true, |cur| {
                let score = |f: cpal::SampleFormat| match f {
                    cpal::SampleFormat::F32 => 4,
                    cpal::SampleFormat::I16 => 3,
                    cpal::SampleFormat::I32 => 2,
                    _ => 1,
                };
                score(range.sample_format()) > score(cur.sample_format())
            });
            if better {
                best = Some(range);
            }
        }
    }
    if let Some(cfg) = best {
        return Ok(cfg.with_sample_rate(cpal::SampleRate(TARGET_RATE)));
    }
    device.default_input_config().map_err(|e| e.to_string())
}

// ============================================================
// Stream builders
// ============================================================

fn build_stream<T>(
    device: &cpal::Device,
    config: &cpal::SupportedStreamConfig,
    tx: mpsc::Sender<AudioChunk>,
    channels: usize,
    stop: Arc<AtomicBool>,
) -> Result<cpal::Stream, cpal::BuildStreamError>
where
    T: Sample + SizedSample + Send + 'static,
    f32: FromSample<T>,
{
    let mut buf = Vec::new();
    let mut eos = false;
    device.build_input_stream(
        &config.clone().into(),
        move |data: &[T], _: &cpal::InputCallbackInfo| {
            if stop.load(Ordering::Relaxed) {
                if !eos {
                    let _ = tx.send(AudioChunk::EndOfStream);
                    eos = true;
                }
                return;
            }
            eos = false;
            buf.clear();
            if channels == 1 {
                buf.extend(data.iter().map(|&s| f32::from_sample(s)));
            } else {
                for frame in data.chunks_exact(channels) {
                    buf.push(
                        frame.iter().map(|&s| f32::from_sample(s)).sum::<f32>() / channels as f32,
                    );
                }
            }
            let _ = tx.send(AudioChunk::Samples(buf.clone()));
        },
        |e| log::error!("[voice] Stream error: {}", e),
        None,
    )
}

/// Tao input stream voi dung sample format
pub fn build_stream_dispatch(
    device: &cpal::Device,
    config: &cpal::SupportedStreamConfig,
    tx: mpsc::Sender<AudioChunk>,
    channels: usize,
    stop: Arc<AtomicBool>,
) -> Result<cpal::Stream, String> {
    match config.sample_format() {
        cpal::SampleFormat::U8 => build_stream::<u8>(device, config, tx, channels, stop),
        cpal::SampleFormat::I8 => build_stream::<i8>(device, config, tx, channels, stop),
        cpal::SampleFormat::I16 => build_stream::<i16>(device, config, tx, channels, stop),
        cpal::SampleFormat::I32 => build_stream::<i32>(device, config, tx, channels, stop),
        cpal::SampleFormat::F32 => build_stream::<f32>(device, config, tx, channels, stop),
        fmt => return Err(format!("Unsupported sample format: {:?}", fmt)),
    }
    .map_err(|e| format!("Build stream failed: {}", e))
}

// ============================================================
// PCM conversion
// ============================================================

/// Convert f32 samples thanh PCM s16le bytes
pub fn f32_to_pcm_s16le(samples: &[f32]) -> Vec<u8> {
    let mut bytes = Vec::with_capacity(samples.len() * 2);
    for &s in samples {
        bytes.extend_from_slice(&((s.clamp(-1.0, 1.0) * 32767.0) as i16).to_le_bytes());
    }
    bytes
}

