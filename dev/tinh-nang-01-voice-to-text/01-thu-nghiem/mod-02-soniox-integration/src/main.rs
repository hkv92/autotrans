// File: src/main.rs (test-soniox)
// Test 3 sub-module của mod-02: Soniox Integration
// Chạy: cargo run -- <sub-number>
//   cargo run -- 1   → websocket-connect
//   cargo run -- 2   → stream-audio (5 giây)
//   cargo run -- 3   → receive-transcript (realtime tokens)

use cpal::traits::{DeviceTrait, HostTrait, StreamTrait};
use cpal::{FromSample, Sample, SizedSample};
use futures_util::{SinkExt, StreamExt};
use rubato::{FftFixedIn, Resampler};
use serde::{Deserialize, Serialize};
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::mpsc;
use std::sync::Arc;
use tokio_tungstenite::tungstenite::Message;

// ============================================================
// CONSTANTS
// ============================================================
const SONIOX_ENDPOINT: &str = "wss://stt-rt.soniox.com/transcribe-websocket";
const TARGET_SAMPLE_RATE: u32 = 16000;
const RESAMPLER_CHUNK_SIZE: usize = 1024;

// ============================================================
// SONIOX TYPES
// ============================================================
#[derive(Debug, Serialize)]
struct SonioxConfig {
    api_key: String,
    model: String,
    audio_format: String,
    sample_rate: u32,
    num_channels: u32,
    language_hints: Vec<String>,
    enable_endpoint_detection: bool,
}

#[derive(Debug, Deserialize)]
struct SonioxResponse {
    #[serde(default)]
    tokens: Vec<SonioxToken>,
    #[serde(default)]
    finished: bool,
    #[serde(default)]
    final_audio_proc_ms: Option<u64>,
    #[serde(default)]
    total_audio_proc_ms: Option<u64>,
    #[serde(default)]
    error_code: Option<u32>,
    #[serde(default)]
    error_message: Option<String>,
}

#[derive(Debug, Deserialize)]
struct SonioxToken {
    text: String,
    #[serde(default)]
    is_final: bool,
    #[serde(default)]
    start_ms: Option<u64>,
    #[serde(default)]
    end_ms: Option<u64>,
}

// ============================================================
// AUDIO TYPES (reused from mod-01)
// ============================================================
enum AudioChunk {
    Samples(Vec<f32>),
    EndOfStream,
}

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
// AUDIO HELPERS (reused from mod-01)
// ============================================================

/// Thử tìm config hỗ trợ 16kHz trước, fallback về default config
fn get_preferred_config(
    device: &cpal::Device,
) -> Result<cpal::SupportedStreamConfig, Box<dyn std::error::Error>> {
    let supported_configs = device.supported_input_configs()?;
    let mut best_config: Option<cpal::SupportedStreamConfigRange> = None;

    for config_range in supported_configs {
        if config_range.min_sample_rate().0 <= TARGET_SAMPLE_RATE
            && config_range.max_sample_rate().0 >= TARGET_SAMPLE_RATE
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
        return Ok(config.with_sample_rate(cpal::SampleRate(TARGET_SAMPLE_RATE)));
    }
    Ok(device.default_input_config()?)
}

/// Build input stream generic — callback chỉ gửi audio qua channel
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

// ============================================================
// SONIOX HELPERS
// ============================================================

/// Đọc API key từ env SONIOX_API_KEY
fn get_api_key() -> Result<String, String> {
    std::env::var("SONIOX_API_KEY")
        .map_err(|_| "Chưa set SONIOX_API_KEY. Chạy: $env:SONIOX_API_KEY=\"your-key\"".to_string())
}

/// Tạo config JSON gửi cho Soniox
fn make_soniox_config(api_key: &str) -> String {
    let config = SonioxConfig {
        api_key: api_key.to_string(),
        model: "stt-rt-v4".to_string(),
        audio_format: "pcm_s16le".to_string(),
        sample_rate: TARGET_SAMPLE_RATE,
        num_channels: 1,
        language_hints: vec!["vi".to_string()],
        enable_endpoint_detection: true,
    };
    serde_json::to_string(&config).unwrap()
}

/// Chuyển f32 mono samples → PCM s16le bytes
fn f32_to_pcm_s16le(samples: &[f32]) -> Vec<u8> {
    let mut bytes = Vec::with_capacity(samples.len() * 2);
    for &s in samples {
        let s16 = (s.clamp(-1.0, 1.0) * 32767.0) as i16;
        bytes.extend_from_slice(&s16.to_le_bytes());
    }
    bytes
}

// ============================================================
// MAIN
// ============================================================
#[tokio::main]
async fn main() {
    let args: Vec<String> = std::env::args().collect();
    let sub = args.get(1).map(|s| s.as_str()).unwrap_or("1");

    std::fs::create_dir_all("_output").expect("Không tạo được _output/");

    match sub {
        "1" => test_websocket_connect().await,
        "2" => test_stream_audio().await,
        "3" => test_receive_transcript().await,
        _ => {
            eprintln!("Dùng: cargo run -- <1|2|3>");
            std::process::exit(1);
        }
    }
}

// ============================================================
// SUB-01: WEBSOCKET CONNECT
// Kết nối tới Soniox, gửi config, nhận response đầu tiên
// ============================================================
async fn test_websocket_connect() {
    println!("=== Test 01: WebSocket Connect (Soniox) ===\n");

    // 1. Lấy API key
    let api_key = match get_api_key() {
        Ok(key) => {
            let prefix: String = key.chars().take(4).collect();
            let suffix: String = key.chars().rev().take(4).collect::<Vec<_>>().into_iter().rev().collect();
            println!("✅ API key: {}...{}", prefix, suffix);
            key
        }
        Err(e) => {
            println!("❌ {}", e);
            return;
        }
    };

    // 2. Kết nối WebSocket
    println!("Connecting to {}...", SONIOX_ENDPOINT);
    let (ws, response) = match tokio_tungstenite::connect_async(SONIOX_ENDPOINT).await {
        Ok(result) => {
            println!("✅ WebSocket connected (status: {})", result.1.status());
            result
        }
        Err(e) => {
            println!("❌ WebSocket connect failed: {}", e);
            return;
        }
    };

    let (mut write, mut read) = ws.split();

    // 3. Gửi config JSON
    let config_json = make_soniox_config(&api_key);
    let config_preview: String = config_json.chars().take(80).collect();
    println!("Sending config: {}...", config_preview);
    if let Err(e) = write.send(Message::Text(config_json)).await {
        println!("❌ Send config failed: {}", e);
        return;
    }
    println!("✅ Config sent");

    // 4. Gửi empty frame để kết thúc (không gửi audio)
    if let Err(e) = write.send(Message::Text(String::new())).await {
        println!("❌ Send empty frame failed: {}", e);
        return;
    }
    println!("✅ Empty frame sent (end stream)");

    // 5. Nhận responses
    let mut response_count = 0;
    let mut got_finished = false;
    let mut got_error = false;
    let mut error_detail = String::new();

    while let Some(msg) = read.next().await {
        match msg {
            Ok(Message::Text(text)) => {
                response_count += 1;
                println!("\n--- Response #{} ---", response_count);
                match serde_json::from_str::<SonioxResponse>(&text) {
                    Ok(resp) => {
                        if let Some(code) = resp.error_code {
                            let msg = resp.error_message.as_deref().unwrap_or("unknown");
                            println!("⚠️  Error {}: {}", code, msg);
                            error_detail = format!("{}: {}", code, msg);
                            // Error 400 "No audio" là expected vì sub-01 không gửi audio
                            if code != 400 {
                                got_error = true;
                            }
                        }
                        if resp.finished {
                            println!("✅ Finished response received");
                            println!("  final_audio_proc_ms: {:?}", resp.final_audio_proc_ms);
                            println!("  total_audio_proc_ms: {:?}", resp.total_audio_proc_ms);
                            got_finished = true;
                        }
                        if !resp.tokens.is_empty() {
                            println!("  Tokens: {}", resp.tokens.len());
                        }
                    }
                    Err(e) => {
                        let raw_preview: String = text.chars().take(200).collect();
                        println!("  Raw: {}", raw_preview);
                        println!("  Parse error: {}", e);
                    }
                }
            }
            Ok(Message::Close(frame)) => {
                println!("\n🔌 WebSocket closed: {:?}", frame);
                break;
            }
            Ok(_) => {}
            Err(e) => {
                println!("❌ Read error: {}", e);
                break;
            }
        }
    }

    // 6. Kết quả — PASS nếu kết nối được + nhận response + không có lỗi nghiêm trọng
    let pass = !got_error && response_count > 0;
    let mut info = String::new();
    info.push_str("=== KẾT QUẢ WEBSOCKET CONNECT ===\n\n");
    info.push_str(&format!("Endpoint: {}\n", SONIOX_ENDPOINT));
    info.push_str(&format!("HTTP status: {}\n", response.status()));
    info.push_str(&format!("Responses: {}\n", response_count));
    info.push_str(&format!("Finished: {}\n", got_finished));
    info.push_str(&format!("Error: {}\n", if error_detail.is_empty() { "none".to_string() } else { error_detail }));
    info.push_str(&format!("Note: Error 400 'No audio' is expected (sub-01 sends no audio)\n"));
    info.push_str(&format!("\nKết quả: {} — {}\n",
        if pass { "✅ PASS" } else { "❌ FAIL" },
        if pass { "Kết nối Soniox thành công, config accepted" } else { "Kết nối thất bại" }
    ));

    std::fs::write("_output/01-websocket-connect.txt", &info).expect("Ghi file thất bại");
    println!("\n{}", if pass { "✅ PASS" } else { "❌ FAIL" });
    println!("Output: _output/01-websocket-connect.txt");
}

// ============================================================
// SUB-02: STREAM AUDIO
// Ghi mic 5s → resample 16kHz mono → gửi PCM qua WebSocket
// ============================================================
async fn test_stream_audio() {
    println!("=== Test 02: Stream Audio to Soniox (5s) ===\n");

    let api_key = match get_api_key() {
        Ok(key) => key,
        Err(e) => { println!("❌ {}", e); return; }
    };

    // 1. Setup mic
    let host = cpal::default_host();
    let device = host.default_input_device().expect("Không tìm thấy mic");
    let device_name = device.name().unwrap_or_else(|_| "Unknown".to_string());
    println!("Mic: {}", device_name);

    let config = get_preferred_config(&device).expect("Không lấy được config");
    let sample_rate = config.sample_rate().0;
    let channels = config.channels() as usize;
    println!("Config: {} Hz, {} ch, {:?}", sample_rate, channels, config.sample_format());

    // 2. Kết nối WebSocket
    println!("Connecting to Soniox...");
    let (ws, _) = tokio_tungstenite::connect_async(SONIOX_ENDPOINT).await
        .expect("WebSocket connect failed");
    let (mut write, mut read) = ws.split();
    println!("✅ Connected");

    // 3. Gửi config
    let config_json = make_soniox_config(&api_key);
    write.send(Message::Text(config_json)).await.expect("Send config failed");
    println!("✅ Config sent");

    // 4. Setup audio pipeline: mic → channel → worker → resample → PCM buffer
    let (sample_tx, sample_rx) = mpsc::channel::<AudioChunk>();
    let stop_flag = Arc::new(AtomicBool::new(false));

    let stream = build_stream_dispatch(&device, &config, sample_tx, channels, stop_flag.clone())
        .expect("Không tạo được stream");

    // PCM buffer: worker thread ghi vào, main thread đọc ra gửi WS
    let (pcm_tx, mut pcm_rx) = tokio::sync::mpsc::channel::<Vec<u8>>(100);

    // Worker thread: nhận audio → resample → chuyển thành PCM s16le
    let worker = std::thread::spawn(move || {
        let mut resampler = FrameResampler::new(sample_rate as usize, TARGET_SAMPLE_RATE as usize);
        let mut total_samples = 0u64;

        loop {
            match sample_rx.recv() {
                Ok(AudioChunk::Samples(data)) => {
                    resampler.push(&data, |resampled| {
                        total_samples += resampled.len() as u64;
                        let pcm = f32_to_pcm_s16le(resampled);
                        let _ = pcm_tx.blocking_send(pcm);
                    });
                }
                Ok(AudioChunk::EndOfStream) | Err(_) => {
                    resampler.finish(|resampled| {
                        total_samples += resampled.len() as u64;
                        let pcm = f32_to_pcm_s16le(resampled);
                        let _ = pcm_tx.blocking_send(pcm);
                    });
                    break;
                }
            }
        }
        total_samples
    });

    // 5. Ghi âm 5 giây
    let duration_secs = 5u64;
    println!("🎤 Ghi âm {} giây...", duration_secs);
    stream.play().expect("Không play được stream");

    // Task gửi PCM qua WebSocket
    let send_task = tokio::spawn(async move {
        let mut bytes_sent = 0u64;
        let mut chunks_sent = 0u64;
        while let Some(pcm) = pcm_rx.recv().await {
            bytes_sent += pcm.len() as u64;
            chunks_sent += 1;
            if let Err(e) = write.send(Message::Binary(pcm)).await {
                println!("❌ Send audio failed: {}", e);
                break;
            }
        }
        // Gửi empty frame kết thúc
        let _ = write.send(Message::Text(String::new())).await;
        println!("✅ Audio stream ended. Sent {} chunks, {:.1} KB",
            chunks_sent, bytes_sent as f64 / 1024.0);
        (write, bytes_sent)
    });

    // Đợi hết thời gian ghi
    tokio::time::sleep(tokio::time::Duration::from_secs(duration_secs)).await;
    stop_flag.store(true, Ordering::Relaxed);
    tokio::time::sleep(tokio::time::Duration::from_millis(300)).await;
    drop(stream);

    let total_samples = worker.join().expect("Worker panic");
    let (_, bytes_sent) = send_task.await.expect("Send task panic");

    // 6. Nhận responses (đợi finished)
    println!("\nĐợi response từ Soniox...");
    let mut response_count = 0;
    let mut got_finished = false;

    while let Some(msg) = read.next().await {
        match msg {
            Ok(Message::Text(text)) => {
                response_count += 1;
                if let Ok(resp) = serde_json::from_str::<SonioxResponse>(&text) {
                    if let Some(code) = resp.error_code {
                        println!("❌ Error {}: {}",
                            code, resp.error_message.as_deref().unwrap_or("unknown"));
                    }
                    if resp.finished {
                        println!("✅ Finished (audio_proc: {:?}ms)", resp.total_audio_proc_ms);
                        got_finished = true;
                    }
                    if !resp.tokens.is_empty() {
                        let text: String = resp.tokens.iter().map(|t| t.text.as_str()).collect();
                        println!("  Transcript: {}", text);
                    }
                }
            }
            Ok(Message::Close(_)) => break,
            Err(e) => { println!("❌ Read error: {}", e); break; }
            _ => {}
        }
    }

    // 7. Kết quả
    let pass = got_finished && bytes_sent > 0;
    let mut info = String::new();
    info.push_str("=== KẾT QUẢ STREAM AUDIO ===\n\n");
    info.push_str(&format!("Mic: {}\n", device_name));
    info.push_str(&format!("Duration: {}s\n", duration_secs));
    info.push_str(&format!("Input: {} Hz, {} ch\n", sample_rate, channels));
    info.push_str(&format!("Output: {} Hz mono PCM s16le\n", TARGET_SAMPLE_RATE));
    info.push_str(&format!("Total samples: {}\n", total_samples));
    info.push_str(&format!("Bytes sent: {:.1} KB\n", bytes_sent as f64 / 1024.0));
    info.push_str(&format!("Responses: {}\n", response_count));
    info.push_str(&format!("Finished: {}\n", got_finished));
    info.push_str(&format!("\nKết quả: {} — {}\n",
        if pass { "✅ PASS" } else { "❌ FAIL" },
        if pass { "Stream audio thành công" } else { "Stream audio thất bại" }
    ));

    std::fs::write("_output/02-stream-audio.txt", &info).expect("Ghi file thất bại");
    println!("\n{}", if pass { "✅ PASS" } else { "❌ FAIL" });
    println!("Output: _output/02-stream-audio.txt");
}

// ============================================================
// SUB-03: RECEIVE TRANSCRIPT (realtime token display)
// Full pipeline: mic → resample → WS → nhận tokens realtime
// ============================================================
async fn test_receive_transcript() {
    println!("=== Test 03: Receive Transcript (Realtime) ===\n");

    let api_key = match get_api_key() {
        Ok(key) => key,
        Err(e) => { println!("❌ {}", e); return; }
    };

    // 1. Setup mic
    let host = cpal::default_host();
    let device = host.default_input_device().expect("Không tìm thấy mic");
    let device_name = device.name().unwrap_or_else(|_| "Unknown".to_string());
    println!("Mic: {}", device_name);

    let config = get_preferred_config(&device).expect("Không lấy được config");
    let sample_rate = config.sample_rate().0;
    let channels = config.channels() as usize;
    println!("Config: {} Hz, {} ch", sample_rate, channels);

    // 2. Kết nối WebSocket
    println!("Connecting to Soniox...");
    let (ws, _) = tokio_tungstenite::connect_async(SONIOX_ENDPOINT).await
        .expect("WebSocket connect failed");
    let (mut write, mut read) = ws.split();
    println!("✅ Connected");

    // 3. Gửi config
    let config_json = make_soniox_config(&api_key);
    write.send(Message::Text(config_json)).await.expect("Send config failed");
    println!("✅ Config sent");

    // 4. Audio pipeline
    let (sample_tx, sample_rx) = mpsc::channel::<AudioChunk>();
    let stop_flag = Arc::new(AtomicBool::new(false));

    let stream = build_stream_dispatch(&device, &config, sample_tx, channels, stop_flag.clone())
        .expect("Không tạo được stream");

    let (pcm_tx, mut pcm_rx) = tokio::sync::mpsc::channel::<Vec<u8>>(100);

    // Worker thread
    let worker = std::thread::spawn(move || {
        let mut resampler = FrameResampler::new(sample_rate as usize, TARGET_SAMPLE_RATE as usize);
        loop {
            match sample_rx.recv() {
                Ok(AudioChunk::Samples(data)) => {
                    resampler.push(&data, |resampled| {
                        let pcm = f32_to_pcm_s16le(resampled);
                        let _ = pcm_tx.blocking_send(pcm);
                    });
                }
                Ok(AudioChunk::EndOfStream) | Err(_) => {
                    resampler.finish(|resampled| {
                        let pcm = f32_to_pcm_s16le(resampled);
                        let _ = pcm_tx.blocking_send(pcm);
                    });
                    break;
                }
            }
        }
    });

    // 5. Ghi âm 7 giây (dài hơn để có đủ transcript)
    let duration_secs = 7u64;
    println!("🎤 Nói gì đó trong {} giây...\n", duration_secs);
    stream.play().expect("Không play được stream");

    // Task gửi audio
    let send_task = tokio::spawn(async move {
        while let Some(pcm) = pcm_rx.recv().await {
            if let Err(_) = write.send(Message::Binary(pcm)).await {
                break;
            }
        }
        let _ = write.send(Message::Text(String::new())).await;
    });

    // Task nhận transcript (chạy song song với ghi âm)
    let transcript_task = tokio::spawn(async move {
        let mut final_text = String::new();
        let mut non_final_text = String::new();
        let mut response_count = 0u32;
        let mut token_count = 0u32;
        let mut got_finished = false;

        while let Some(msg) = read.next().await {
            match msg {
                Ok(Message::Text(text)) => {
                    if let Ok(resp) = serde_json::from_str::<SonioxResponse>(&text) {
                        response_count += 1;

                        if let Some(code) = resp.error_code {
                            println!("❌ Error {}: {}",
                                code, resp.error_message.as_deref().unwrap_or("unknown"));
                            break;
                        }

                        if resp.finished {
                            got_finished = true;
                            println!("\n\n✅ Stream finished");
                            break;
                        }

                        // Xử lý tokens
                        if !resp.tokens.is_empty() {
                            token_count += resp.tokens.len() as u32;
                            non_final_text.clear();

                            for token in &resp.tokens {
                                if token.is_final {
                                    final_text.push_str(&token.text);
                                } else {
                                    non_final_text.push_str(&token.text);
                                }
                            }

                            // Hiển thị realtime: final (xanh) + non-final (xám)
                            print!("\r\x1b[2K");  // clear line
                            print!("\x1b[32m{}\x1b[0m", final_text);  // green = final
                            print!("\x1b[90m{}\x1b[0m", non_final_text);  // gray = non-final
                            use std::io::Write;
                            let _ = std::io::stdout().flush();
                        }
                    }
                }
                Ok(Message::Close(_)) => break,
                Err(e) => { println!("\n❌ Read error: {}", e); break; }
                _ => {}
            }
        }

        (final_text, non_final_text, response_count, token_count, got_finished)
    });

    // Đợi hết thời gian ghi
    tokio::time::sleep(tokio::time::Duration::from_secs(duration_secs)).await;
    stop_flag.store(true, Ordering::Relaxed);
    tokio::time::sleep(tokio::time::Duration::from_millis(300)).await;
    drop(stream);
    worker.join().expect("Worker panic");

    let _ = send_task.await;
    let (final_text, _, response_count, token_count, got_finished) =
        transcript_task.await.expect("Transcript task panic");

    // 6. Kết quả
    println!("\n");
    let pass = got_finished && !final_text.is_empty();
    let mut info = String::new();
    info.push_str("=== KẾT QUẢ RECEIVE TRANSCRIPT ===\n\n");
    info.push_str(&format!("Mic: {}\n", device_name));
    info.push_str(&format!("Duration: {}s\n", duration_secs));
    info.push_str(&format!("Responses: {}\n", response_count));
    info.push_str(&format!("Total tokens: {}\n", token_count));
    info.push_str(&format!("Final text: \"{}\"\n", final_text));
    info.push_str(&format!("Finished: {}\n", got_finished));
    info.push_str(&format!("\nKết quả: {} — {}\n",
        if pass { "✅ PASS" } else { "❌ FAIL" },
        if pass { "Nhận transcript realtime thành công" } else { "Không nhận được transcript" }
    ));

    std::fs::write("_output/03-receive-transcript.txt", &info).expect("Ghi file thất bại");
    println!("{}", if pass { "✅ PASS" } else { "❌ FAIL" });
    println!("Final: \"{}\"", final_text);
    println!("Output: _output/03-receive-transcript.txt");
}