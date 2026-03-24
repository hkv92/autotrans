// File: src/main.rs (test-audio)
// Test 3 sub-module của mod-01: Audio Recording
// Áp dụng Handy patterns: channel + worker thread + rubato FFT resampler
// Chạy: cargo run -- <sub-number>
//   cargo run -- 1   → list-devices
//   cargo run -- 2   → record-wav (3 giây)
//   cargo run -- 3   → start-stop (5 giây + mic level)

use cpal::traits::{DeviceTrait, HostTrait, StreamTrait};
use cpal::{FromSample, Sample, SizedSample};
use hound;
use rubato::{FftFixedIn, Resampler};
use serde::Serialize;
use std::fs;
use std::io::{self, Write};
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{mpsc, Arc, Mutex};
use std::time::Instant;

// ============================================================
// CONSTANTS
// ============================================================
const TARGET_RATE: u32 = 16000;
const RESAMPLER_CHUNK_SIZE: usize = 1024;

// ============================================================
// STRUCTS
// ============================================================
#[derive(Debug, Serialize)]
struct AudioDevice {
    id: String,
    name: String,
    is_input: bool,
    is_default: bool,
    sample_rates: Vec<u32>,
    sample_formats: Vec<String>,
}

enum AudioChunk {
    Samples(Vec<f32>),
    EndOfStream,
}

// ============================================================
// FRAME RESAMPLER (from Handy: rubato FFT)
// ============================================================
struct FrameResampler {
    resampler: Option<FftFixedIn<f32>>,
    chunk_in: usize,
    in_buf: Vec<f32>,
}

impl FrameResampler {
    fn new(in_hz: usize, out_hz: usize) -> Self {
        let chunk_in = RESAMPLER_CHUNK_SIZE;
        let resampler = (in_hz != out_hz).then(|| {
            FftFixedIn::<f32>::new(in_hz, out_hz, chunk_in, 1, 1)
                .expect("Không tạo được resampler")
        });
        Self {
            resampler,
            chunk_in,
            in_buf: Vec::with_capacity(chunk_in),
        }
    }

    fn push(&mut self, mut src: &[f32], mut emit: impl FnMut(&[f32])) {
        if self.resampler.is_none() {
            emit(src);
            return;
        }
        while !src.is_empty() {
            let space = self.chunk_in - self.in_buf.len();
            let take = space.min(src.len());
            self.in_buf.extend_from_slice(&src[..take]);
            src = &src[take..];
            if self.in_buf.len() == self.chunk_in {
                if let Ok(out) = self.resampler.as_mut().unwrap()
                    .process(&[&self.in_buf[..]], None)
                {
                    emit(&out[0]);
                }
                self.in_buf.clear();
            }
        }
    }

    fn finish(&mut self, mut emit: impl FnMut(&[f32])) {
        if let Some(ref mut resampler) = self.resampler {
            if !self.in_buf.is_empty() {
                self.in_buf.resize(self.chunk_in, 0.0);
                if let Ok(out) = resampler.process(&[&self.in_buf[..]], None) {
                    emit(&out[0]);
                }
            }
        }
    }
}

// ============================================================
// HELPERS (from Handy patterns)
// ============================================================

/// Thử tìm config hỗ trợ 16kHz trước, fallback về default config
fn get_preferred_config(
    device: &cpal::Device,
) -> Result<cpal::SupportedStreamConfig, Box<dyn std::error::Error>> {
    let supported_configs = device.supported_input_configs()?;
    let mut best_config: Option<cpal::SupportedStreamConfigRange> = None;

    for config_range in supported_configs {
        if config_range.min_sample_rate().0 <= TARGET_RATE
            && config_range.max_sample_rate().0 >= TARGET_RATE
        {
            match best_config {
                None => best_config = Some(config_range),
                Some(ref current) => {
                    let score = |fmt: cpal::SampleFormat| match fmt {
                        cpal::SampleFormat::F32 => 4,
                        cpal::SampleFormat::I16 => 3,
                        cpal::SampleFormat::I32 => 2,
                        _ => 1,
                    };
                    if score(config_range.sample_format()) > score(current.sample_format()) {
                        best_config = Some(config_range);
                    }
                }
            }
        }
    }

    if let Some(config) = best_config {
        return Ok(config.with_sample_rate(cpal::SampleRate(TARGET_RATE)));
    }
    Ok(device.default_input_config()?)
}

/// Build input stream generic — callback chỉ gửi audio qua channel, không xử lý nặng
fn build_stream<T>(
    device: &cpal::Device,
    config: &cpal::SupportedStreamConfig,
    sample_tx: mpsc::Sender<AudioChunk>,
    channels: usize,
    stop_flag: Arc<AtomicBool>,
) -> Result<cpal::Stream, cpal::BuildStreamError>
where
    T: Sample + SizedSample + Send + 'static,
    f32: FromSample<T>,
{
    let mut output_buffer = Vec::new();
    let mut eos_sent = false;

    let stream_cb = move |data: &[T], _: &cpal::InputCallbackInfo| {
        if stop_flag.load(Ordering::Relaxed) {
            if !eos_sent {
                let _ = sample_tx.send(AudioChunk::EndOfStream);
                eos_sent = true;
            }
            return;
        }
        eos_sent = false;
        output_buffer.clear();

        if channels == 1 {
            output_buffer.extend(data.iter().map(|&s| f32::from_sample(s)));
        } else {
            for frame in data.chunks_exact(channels) {
                let mono = frame.iter().map(|&s| f32::from_sample(s)).sum::<f32>()
                    / channels as f32;
                output_buffer.push(mono);
            }
        }

        let _ = sample_tx.send(AudioChunk::Samples(output_buffer.clone()));
    };

    device.build_input_stream(
        &config.clone().into(),
        stream_cb,
        |err| eprintln!("Stream error: {}", err),
        None,
    )
}

/// Dispatch build_stream theo sample format
fn build_stream_dispatch(
    device: &cpal::Device,
    config: &cpal::SupportedStreamConfig,
    sample_tx: mpsc::Sender<AudioChunk>,
    channels: usize,
    stop_flag: Arc<AtomicBool>,
) -> Result<cpal::Stream, String> {
    match config.sample_format() {
        cpal::SampleFormat::U8 => build_stream::<u8>(device, config, sample_tx, channels, stop_flag),
        cpal::SampleFormat::I8 => build_stream::<i8>(device, config, sample_tx, channels, stop_flag),
        cpal::SampleFormat::I16 => build_stream::<i16>(device, config, sample_tx, channels, stop_flag),
        cpal::SampleFormat::I32 => build_stream::<i32>(device, config, sample_tx, channels, stop_flag),
        cpal::SampleFormat::F32 => build_stream::<f32>(device, config, sample_tx, channels, stop_flag),
        fmt => return Err(format!("Unsupported sample format: {:?}", fmt)),
    }
    .map_err(|e| format!("Build stream failed: {}", e))
}

fn main() {
    let args: Vec<String> = std::env::args().collect();
    let sub = args.get(1).map(|s| s.as_str()).unwrap_or("1");

    fs::create_dir_all("_output").expect("Không tạo được _output/");

    match sub {
        "1" => test_list_devices(),
        "2" => test_record_wav(),
        "3" => test_start_stop(),
        _ => {
            eprintln!("Dùng: cargo run -- <1|2|3>");
            std::process::exit(1);
        }
    }
}

// ============================================================
// SUB-01: LIST DEVICES (+ preferred config test)
// ============================================================
fn test_list_devices() {
    println!("=== Test 01: List Audio Devices (cpal) ===\n");

    let host = cpal::default_host();
    let mut devices_list: Vec<AudioDevice> = Vec::new();

    let default_in_name = host.default_input_device().and_then(|d| d.name().ok());
    let default_out_name = host.default_output_device().and_then(|d| d.name().ok());

    println!("Default input:  {:?}", default_in_name);
    println!("Default output: {:?}", default_out_name);

    let devices = host.devices().expect("Không lấy được danh sách devices");
    for (idx, device) in devices.enumerate() {
        let name = device.name().unwrap_or_else(|_| format!("Unknown-{}", idx));
        let is_input = device.default_input_config().is_ok();
        let is_default = default_in_name.as_ref().map_or(false, |d| d == &name)
            || default_out_name.as_ref().map_or(false, |d| d == &name);

        let mut sample_rates = Vec::new();
        let mut sample_formats = Vec::new();
        if is_input {
            if let Ok(configs) = device.supported_input_configs() {
                for cfg in configs {
                    let min = cfg.min_sample_rate().0;
                    let max = cfg.max_sample_rate().0;
                    if !sample_rates.contains(&min) { sample_rates.push(min); }
                    if !sample_rates.contains(&max) { sample_rates.push(max); }
                    let fmt = format!("{:?}", cfg.sample_format());
                    if !sample_formats.contains(&fmt) { sample_formats.push(fmt); }
                }
            }
            sample_rates.sort();
        }

        devices_list.push(AudioDevice {
            id: idx.to_string(),
            name,
            is_input,
            is_default,
            sample_rates,
            sample_formats,
        });
    }

    // Test get_preferred_config trên default input device
    let preferred_info = if let Some(device) = host.default_input_device() {
        match get_preferred_config(&device) {
            Ok(cfg) => format!(
                "rate={}Hz, channels={}, format={:?}",
                cfg.sample_rate().0, cfg.channels(), cfg.sample_format()
            ),
            Err(e) => format!("Error: {}", e),
        }
    } else {
        "No default input device".to_string()
    };

    // Ghi output
    let input_devices: Vec<&AudioDevice> = devices_list.iter().filter(|d| d.is_input).collect();
    let mut output = String::new();
    output.push_str("=== DANH SÁCH AUDIO DEVICES (cpal) ===\n\n");
    output.push_str(&format!("Host: {:?}\n", host.id()));
    output.push_str(&format!("Default input: {:?}\n", default_in_name));
    output.push_str(&format!("Tổng devices: {}\n", devices_list.len()));
    output.push_str(&format!("Input devices: {}\n", input_devices.len()));
    output.push_str(&format!("Preferred config: {}\n", preferred_info));
    output.push_str(&format!("{}\n", "-".repeat(60)));

    for dev in &input_devices {
        let default_tag = if dev.is_default { " [DEFAULT]" } else { "" };
        output.push_str(&format!("\nID: {}{}\n", dev.id, default_tag));
        output.push_str(&format!("  Tên: {}\n", dev.name));
        output.push_str(&format!("  Sample rates: {:?}\n", dev.sample_rates));
        output.push_str(&format!("  Sample formats: {:?}\n", dev.sample_formats));
    }

    output.push_str(&format!("\n{}\n", "-".repeat(60)));
    let pass = !input_devices.is_empty();
    output.push_str(&format!(
        "Kết quả: {} — {} {} input device(s)\n",
        if pass { "✅ PASS" } else { "❌ FAIL" },
        if pass { "Tìm thấy" } else { "Không tìm thấy" },
        input_devices.len()
    ));

    let json = serde_json::to_string_pretty(&input_devices).unwrap_or_default();
    output.push_str(&format!("\n--- JSON ---\n{}\n", json));

    fs::write("_output/01-list-devices.txt", &output).expect("Ghi file thất bại");
    println!("Done. {} input devices. Output: _output/01-list-devices.txt", input_devices.len());
}

// ============================================================
// SUB-02: RECORD WAV (3 giây, channel + worker + rubato)
// ============================================================
fn test_record_wav() {
    println!("=== Test 02: Record WAV (channel + rubato FFT) ===\n");

    let host = cpal::default_host();
    let device = host.default_input_device().expect("Không tìm thấy mic mặc định");
    let device_name = device.name().unwrap_or_else(|_| "Unknown".to_string());
    println!("Mic: {}", device_name);

    // Preferred config: thử 16kHz trước, fallback native
    let config = get_preferred_config(&device).expect("Không lấy được config");
    let sample_rate = config.sample_rate().0;
    let channels = config.channels() as usize;
    let sample_format = config.sample_format();
    println!("Config: {} Hz, {} ch, {:?}", sample_rate, channels, sample_format);
    println!("Target: {} Hz mono", TARGET_RATE);

    let need_resample = sample_rate != TARGET_RATE;
    if need_resample {
        println!("Resample: {} → {} (rubato FFT)", sample_rate, TARGET_RATE);
    } else {
        println!("Resample: không cần (native = target)");
    }

    // Channel: callback → worker thread
    let (sample_tx, sample_rx) = mpsc::channel::<AudioChunk>();
    let stop_flag = Arc::new(AtomicBool::new(false));

    let stream = build_stream_dispatch(&device, &config, sample_tx, channels, stop_flag.clone())
        .expect("Không tạo được stream");

    // Worker thread: nhận audio → resample → ghi WAV
    let wav_path = "_output/02-record.wav";
    let wav_path_clone = wav_path.to_string();
    let worker = std::thread::spawn(move || {
        let spec = hound::WavSpec {
            channels: 1,
            sample_rate: TARGET_RATE,
            bits_per_sample: 16,
            sample_format: hound::SampleFormat::Int,
        };
        let mut writer = hound::WavWriter::create(&wav_path_clone, spec)
            .expect("Không tạo được WAV file");
        let mut resampler = FrameResampler::new(sample_rate as usize, TARGET_RATE as usize);
        let mut total_out_samples = 0u64;

        let write_samples = |writer: &mut hound::WavWriter<std::io::BufWriter<std::fs::File>>,
                             samples: &[f32],
                             count: &mut u64| {
            for &s in samples {
                let s16 = (s.clamp(-1.0, 1.0) * 32767.0) as i16;
                let _ = writer.write_sample(s16);
                *count += 1;
            }
        };

        loop {
            match sample_rx.recv() {
                Ok(AudioChunk::Samples(data)) => {
                    resampler.push(&data, |resampled| {
                        write_samples(&mut writer, resampled, &mut total_out_samples);
                    });
                }
                Ok(AudioChunk::EndOfStream) | Err(_) => {
                    resampler.finish(|resampled| {
                        write_samples(&mut writer, resampled, &mut total_out_samples);
                    });
                    writer.finalize().expect("Finalize WAV thất bại");
                    break;
                }
            }
        }
        total_out_samples
    });

    // Ghi âm N giây
    let duration_secs = 3u64;
    println!("🎤 Ghi âm {} giây...", duration_secs);
    stream.play().expect("Không play được stream");
    std::thread::sleep(std::time::Duration::from_secs(duration_secs));

    // Dừng: set stop flag → callback gửi EndOfStream → worker kết thúc
    stop_flag.store(true, Ordering::Relaxed);
    std::thread::sleep(std::time::Duration::from_millis(200)); // đợi EOS
    drop(stream);

    let total_out_samples = worker.join().expect("Worker thread panic");
    let file_size = fs::metadata(wav_path).map(|m| m.len()).unwrap_or(0);

    let mut info = String::new();
    info.push_str("=== KẾT QUẢ GHI ÂM (channel + rubato FFT) ===\n\n");
    info.push_str(&format!("Mic: {}\n", device_name));
    info.push_str(&format!("Thời lượng: {} giây\n", duration_secs));
    info.push_str(&format!("Input: {} Hz, {} ch, {:?}\n", sample_rate, channels, sample_format));
    info.push_str(&format!("Output: {} Hz mono\n", TARGET_RATE));
    info.push_str(&format!("Resample: {} (rubato FFT, chunk={})\n",
        if need_resample { format!("{}→{}", sample_rate, TARGET_RATE) } else { "bypass".to_string() },
        RESAMPLER_CHUNK_SIZE));
    info.push_str(&format!("Pipeline: callback→channel→worker→resample→WAV\n"));
    info.push_str(&format!("Output samples: {}\n", total_out_samples));
    info.push_str(&format!("File: {} ({:.1} KB)\n", wav_path, file_size as f64 / 1024.0));
    let pass = file_size > 44;
    info.push_str(&format!(
        "\nKết quả: {} — {}\n",
        if pass { "✅ PASS" } else { "❌ FAIL" },
        if pass { "File WAV 16kHz tạo thành công" } else { "File WAV rỗng" }
    ));

    fs::write("_output/02-record-info.txt", &info).expect("Ghi file thất bại");
    println!("Done. WAV: {:.1} KB. Output: _output/02-record-info.txt", file_size as f64 / 1024.0);
}


// ============================================================
// SUB-03: START/STOP + MIC LEVEL (channel + worker + rubato)
// ============================================================
fn test_start_stop() {
    println!("=== Test 03: Start/Stop + Mic Level (channel + rubato) ===\n");

    let host = cpal::default_host();
    let device = host.default_input_device().expect("Không tìm thấy mic mặc định");
    let device_name = device.name().unwrap_or_else(|_| "Unknown".to_string());
    println!("Mic: {}", device_name);

    let config = get_preferred_config(&device).expect("Không lấy được config");
    let sample_rate = config.sample_rate().0;
    let channels = config.channels() as usize;
    let sample_format = config.sample_format();
    println!("Config: {} Hz, {} ch, {:?}", sample_rate, channels, sample_format);

    // Channel: callback → worker thread
    let (sample_tx, sample_rx) = mpsc::channel::<AudioChunk>();
    let stop_flag = Arc::new(AtomicBool::new(false));

    // Mic levels: worker cập nhật, display thread đọc
    let mic_levels: Arc<Mutex<Vec<f32>>> = Arc::new(Mutex::new(vec![0.0; 16]));
    let mic_levels_worker = mic_levels.clone();

    let stream = build_stream_dispatch(&device, &config, sample_tx, channels, stop_flag.clone())
        .expect("Không tạo được stream");

    // Worker thread: nhận audio → tính mic level + resample → ghi WAV
    let wav_path = "_output/03-start-stop.wav";
    let wav_path_clone = wav_path.to_string();
    let worker = std::thread::spawn(move || {
        let spec = hound::WavSpec {
            channels: 1,
            sample_rate: TARGET_RATE,
            bits_per_sample: 16,
            sample_format: hound::SampleFormat::Int,
        };
        let mut writer = hound::WavWriter::create(&wav_path_clone, spec)
            .expect("Không tạo được WAV file");
        let mut resampler = FrameResampler::new(sample_rate as usize, TARGET_RATE as usize);
        let mut total_out_samples = 0u64;

        loop {
            match sample_rx.recv() {
                Ok(AudioChunk::Samples(data)) => {
                    // Tính 16-band mic levels (trên mono data từ callback)
                    let chunk_size = (data.len() / 16).max(1);
                    let mut new_levels = vec![0.0f32; 16];
                    for i in 0..16 {
                        let start = i * chunk_size;
                        let end = (start + chunk_size).min(data.len());
                        if start < data.len() {
                            let chunk = &data[start..end];
                            let rms = (chunk.iter().map(|s| s * s).sum::<f32>()
                                / chunk.len() as f32)
                                .sqrt();
                            new_levels[i] = rms.min(1.0);
                        }
                    }
                    // Smooth: 70% old + 30% new
                    if let Ok(mut levels) = mic_levels_worker.lock() {
                        for i in 0..16 {
                            levels[i] = levels[i] * 0.7 + new_levels[i] * 0.3;
                        }
                    }

                    // Resample + ghi WAV
                    resampler.push(&data, |resampled| {
                        for &s in resampled {
                            let s16 = (s.clamp(-1.0, 1.0) * 32767.0) as i16;
                            let _ = writer.write_sample(s16);
                            total_out_samples += 1;
                        }
                    });
                }
                Ok(AudioChunk::EndOfStream) | Err(_) => {
                    resampler.finish(|resampled| {
                        for &s in resampled {
                            let s16 = (s.clamp(-1.0, 1.0) * 32767.0) as i16;
                            let _ = writer.write_sample(s16);
                            total_out_samples += 1;
                        }
                    });
                    writer.finalize().expect("Finalize WAV thất bại");
                    break;
                }
            }
        }
        total_out_samples
    });

    // START recording
    let duration_secs = 5u64;
    println!("▶️  START ghi âm {} giây...", duration_secs);
    stream.play().expect("Không play được stream");
    let start_time = Instant::now();
    println!("🔴 ĐANG GHI ÂM...");

    // Display thread: hiển thị mic level mỗi 200ms
    let mic_levels_display = mic_levels.clone();
    let stop_flag_display = stop_flag.clone();
    let display_handle = std::thread::spawn(move || {
        loop {
            if stop_flag_display.load(Ordering::Relaxed) {
                break;
            }
            let levels = mic_levels_display.lock().unwrap().clone();
            let bars: String = levels[..9]
                .iter()
                .map(|&l| format!("{:>2}", (l * 20.0) as usize))
                .collect::<Vec<_>>()
                .join(" ");
            let elapsed = start_time.elapsed().as_secs_f32();
            print!("\r  ⏱️ {:.1}s | Levels: [{}]", elapsed, bars);
            let _ = io::stdout().flush();
            std::thread::sleep(std::time::Duration::from_millis(200));
        }
    });

    // STOP sau N giây
    std::thread::sleep(std::time::Duration::from_secs(duration_secs));
    let duration = start_time.elapsed().as_secs_f32();
    stop_flag.store(true, Ordering::Relaxed);
    std::thread::sleep(std::time::Duration::from_millis(200));
    let _ = display_handle.join();
    let final_levels = mic_levels.lock().unwrap().clone();
    drop(stream);

    let total_out_samples = worker.join().expect("Worker thread panic");
    let file_size = fs::metadata(wav_path).map(|m| m.len()).unwrap_or(0);

    println!("\n⏹️  DỪNG. Thời lượng: {:.1}s", duration);

    let mut info = String::new();
    info.push_str("=== KẾT QUẢ START/STOP (channel + rubato FFT) ===\n\n");
    info.push_str(&format!("Mic: {}\n", device_name));
    info.push_str(&format!("Thời lượng ghi: {:.1} giây\n", duration));
    info.push_str(&format!("Input: {} Hz, {} ch, {:?}\n", sample_rate, channels, sample_format));
    info.push_str(&format!("Output: {} Hz mono\n", TARGET_RATE));
    info.push_str(&format!("Pipeline: callback→channel→worker→(mic level + resample)→WAV\n"));
    info.push_str(&format!("Output samples: {}\n", total_out_samples));
    info.push_str(&format!("File: {} ({:.1} KB)\n", wav_path, file_size as f64 / 1024.0));
    info.push_str(&format!("Mic levels cuối (9 bars): {:?}\n",
        final_levels[..9].iter().map(|l| format!("{:.3}", l)).collect::<Vec<_>>()
    ));
    let pass = file_size > 44 && duration > 0.5;
    info.push_str(&format!(
        "\nKết quả: {} — Start/stop {}, mic level {}\n",
        if pass { "✅ PASS" } else { "❌ FAIL" },
        if file_size > 44 { "hoạt động" } else { "lỗi" },
        if final_levels.iter().any(|&l| l > 0.0001) { "có dữ liệu" } else { "không có dữ liệu" }
    ));

    fs::write("_output/03-start-stop-info.txt", &info).expect("Ghi file thất bại");
    println!("Done. WAV: {:.1} KB. Output: _output/03-start-stop-info.txt", file_size as f64 / 1024.0);
}