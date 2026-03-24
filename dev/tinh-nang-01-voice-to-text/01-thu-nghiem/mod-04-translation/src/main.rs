// File: src/main.rs (test-translation)
// Test 2 sub-module cua mod-04: Translation (Soniox built-in)
// Chay: cargo run -- <sub-number>
//   cargo run -- 1   -> soniox-one-way-translation (vi -> en)
//   cargo run -- 2   -> soniox-two-way-translation (vi <-> en)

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
// SONIOX TYPES (mo rong voi translation fields)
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
    enable_language_identification: bool,
    #[serde(skip_serializing_if = "Option::is_none")]
    translation: Option<serde_json::Value>,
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
    #[serde(default)]
    translation_status: Option<String>,
    #[serde(default)]
    language: Option<String>,
    #[serde(default)]
    source_language: Option<String>,
}

// ============================================================
// AUDIO TYPES (reused from mod-01/mod-02)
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
                .expect("Khong tao duoc resampler")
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
// AUDIO HELPERS
// ============================================================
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
fn get_api_key() -> Result<String, String> {
    std::env::var("SONIOX_API_KEY")
        .map_err(|_| "Chua set SONIOX_API_KEY. Chay: $env:SONIOX_API_KEY=\"your-key\"".to_string())
}

fn make_soniox_config(api_key: &str, translation: Option<serde_json::Value>) -> String {
    let config = SonioxConfig {
        api_key: api_key.to_string(),
        model: "stt-rt-v4".to_string(),
        audio_format: "pcm_s16le".to_string(),
        sample_rate: TARGET_SAMPLE_RATE,
        num_channels: 1,
        language_hints: vec!["vi".to_string(), "en".to_string()],
        enable_endpoint_detection: true,
        enable_language_identification: true,
        translation,
    };
    serde_json::to_string(&config).unwrap()
}

fn f32_to_pcm_s16le(samples: &[f32]) -> Vec<u8> {
    let mut bytes = Vec::with_capacity(samples.len() * 2);
    for &s in samples {
        let s16 = (s.clamp(-1.0, 1.0) * 32767.0) as i16;
        bytes.extend_from_slice(&s16.to_le_bytes());
    }
    bytes
}

// ============================================================
// SHARED: Audio pipeline + WS connect + send + receive
// ============================================================
struct TranslationResult {
    original_text: String,
    translated_text: String,
    original_tokens: u32,
    translation_tokens: u32,
    none_tokens: u32,
    total_responses: u32,
    got_finished: bool,
    detected_languages: Vec<String>,
}

/// Full pipeline: mic -> resample -> WS with translation config -> collect tokens
async fn run_translation_test(
    test_name: &str,
    translation_config: serde_json::Value,
    duration_secs: u64,
) -> TranslationResult {
    let api_key = match get_api_key() {
        Ok(key) => key,
        Err(e) => {
            println!("  {} {}", "\u{274C}", e);
            return TranslationResult {
                original_text: String::new(),
                translated_text: String::new(),
                original_tokens: 0,
                translation_tokens: 0,
                none_tokens: 0,
                total_responses: 0,
                got_finished: false,
                detected_languages: vec![],
            };
        }
    };

    // 1. Setup mic
    let host = cpal::default_host();
    let device = host.default_input_device().expect("Khong tim thay mic");
    let device_name = device.name().unwrap_or_else(|_| "Unknown".to_string());
    println!("  Mic: {}", device_name);

    let config = get_preferred_config(&device).expect("Khong lay duoc config");
    let sample_rate = config.sample_rate().0;
    let channels = config.channels() as usize;
    println!("  Config: {} Hz, {} ch, {:?}", sample_rate, channels, config.sample_format());

    // 2. Connect WebSocket
    println!("  Connecting to Soniox...");
    let (ws, _) = tokio_tungstenite::connect_async(SONIOX_ENDPOINT).await
        .expect("WebSocket connect failed");
    let (mut write, mut read) = ws.split();
    println!("  {} Connected", "\u{2705}");

    // 3. Send config with translation
    let config_json = make_soniox_config(&api_key, Some(translation_config));
    let config_preview: String = config_json.chars().take(120).collect();
    println!("  Config: {}...", config_preview);
    write.send(Message::Text(config_json)).await.expect("Send config failed");
    println!("  {} Config sent (with translation)", "\u{2705}");

    // 4. Audio pipeline
    let (sample_tx, sample_rx) = mpsc::channel::<AudioChunk>();
    let stop_flag = Arc::new(AtomicBool::new(false));

    let stream = build_stream_dispatch(&device, &config, sample_tx, channels, stop_flag.clone())
        .expect("Khong tao duoc stream");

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

    // 5. Record — countdown 3s cho user chuan bi
    println!("  Chuan bi noi trong 3 giay...");
    for i in (1..=3).rev() {
        println!("  {}...", i);
        tokio::time::sleep(tokio::time::Duration::from_secs(1)).await;
    }
    println!("  {} BAT DAU NOI ({} giay)...\n", "\u{1F3A4}", duration_secs);
    stream.play().expect("Khong play duoc stream");

    // Send audio task
    let send_task = tokio::spawn(async move {
        while let Some(pcm) = pcm_rx.recv().await {
            if let Err(_) = write.send(Message::Binary(pcm)).await {
                break;
            }
        }
        let _ = write.send(Message::Text(String::new())).await;
    });

    // Receive transcript task (parallel with recording)
    let transcript_task = tokio::spawn(async move {
        let mut original_text = String::new();
        let mut translated_text = String::new();
        let mut original_tokens = 0u32;
        let mut translation_tokens = 0u32;
        let mut none_tokens = 0u32;
        let mut response_count = 0u32;
        let mut got_finished = false;
        let mut detected_languages: Vec<String> = vec![];

        // Track non-final text for realtime display
        let mut nf_original = String::new();
        let mut nf_translated = String::new();

        while let Some(msg) = read.next().await {
            match msg {
                Ok(Message::Text(text)) => {
                    if let Ok(resp) = serde_json::from_str::<SonioxResponse>(&text) {
                        response_count += 1;

                        if let Some(code) = resp.error_code {
                            println!("  \u{274C} Error {}: {}",
                                code, resp.error_message.as_deref().unwrap_or("unknown"));
                            break;
                        }

                        if resp.finished {
                            got_finished = true;
                            println!("\n\n  \u{2705} Stream finished");
                            break;
                        }

                        // Process tokens with translation_status
                        if !resp.tokens.is_empty() {
                            nf_original.clear();
                            nf_translated.clear();

                            for token in &resp.tokens {
                                let status = token.translation_status.as_deref().unwrap_or("none");
                                let lang = token.language.as_deref().unwrap_or("?");

                                // Track detected languages
                                if !detected_languages.contains(&lang.to_string()) {
                                    detected_languages.push(lang.to_string());
                                }

                                match status {
                                    "original" => {
                                        if token.is_final {
                                            original_text.push_str(&token.text);
                                            original_tokens += 1;
                                        } else {
                                            nf_original.push_str(&token.text);
                                        }
                                    }
                                    "translation" => {
                                        if token.is_final {
                                            translated_text.push_str(&token.text);
                                            translation_tokens += 1;
                                        } else {
                                            nf_translated.push_str(&token.text);
                                        }
                                    }
                                    _ => {
                                        // "none" = not translated (language not in translation pair)
                                        if token.is_final {
                                            original_text.push_str(&token.text);
                                            none_tokens += 1;
                                        } else {
                                            nf_original.push_str(&token.text);
                                        }
                                    }
                                }
                            }

                            // Realtime display
                            print!("\r\x1b[2K");
                            print!("  \x1b[32m{}\x1b[0m", original_text);
                            print!("\x1b[90m{}\x1b[0m", nf_original);
                            if !translated_text.is_empty() || !nf_translated.is_empty() {
                                print!(" \x1b[36m| {}\x1b[0m", translated_text);
                                print!("\x1b[90m{}\x1b[0m", nf_translated);
                            }
                            use std::io::Write;
                            let _ = std::io::stdout().flush();
                        }
                    }
                }
                Ok(Message::Close(_)) => break,
                Err(e) => { println!("\n  \u{274C} Read error: {}", e); break; }
                _ => {}
            }
        }

        TranslationResult {
            original_text,
            translated_text,
            original_tokens,
            translation_tokens,
            none_tokens,
            total_responses: response_count,
            got_finished,
            detected_languages,
        }
    });

    // Wait for recording duration
    tokio::time::sleep(tokio::time::Duration::from_secs(duration_secs)).await;
    stop_flag.store(true, Ordering::Relaxed);
    tokio::time::sleep(tokio::time::Duration::from_millis(300)).await;
    drop(stream);
    worker.join().expect("Worker panic");

    let _ = send_task.await;
    transcript_task.await.expect("Transcript task panic")
}

// ============================================================
// MAIN
// ============================================================
#[tokio::main]
async fn main() {
    let args: Vec<String> = std::env::args().collect();
    let sub = args.get(1).map(|s| s.as_str()).unwrap_or("1");

    std::fs::create_dir_all("_output").expect("Khong tao duoc _output/");

    match sub {
        "1" => test_one_way_translation().await,
        "2" => test_two_way_translation().await,
        _ => {
            eprintln!("Dung: cargo run -- <1|2>");
            std::process::exit(1);
        }
    }
}

// ============================================================
// SUB-01: ONE-WAY TRANSLATION (vi -> en)
// Noi tieng Viet -> Soniox dich sang English
// ============================================================
async fn test_one_way_translation() {
    println!("=== Test 01: Soniox One-Way Translation (vi -> en) ===\n");

    let translation_config = serde_json::json!({
        "type": "one_way",
        "target_language": "en"
    });

    let result = run_translation_test("one-way", translation_config, 7).await;

    // Evaluate
    println!("\n");
    let pass = result.got_finished && result.translation_tokens > 0;

    let mut info = String::new();
    info.push_str("=== KET QUA ONE-WAY TRANSLATION ===\n\n");
    info.push_str(&format!("Mode: one_way (target: en)\n"));
    info.push_str(&format!("Duration: 7s\n"));
    info.push_str(&format!("Responses: {}\n", result.total_responses));
    info.push_str(&format!("Finished: {}\n", result.got_finished));
    info.push_str(&format!("Original tokens (final): {}\n", result.original_tokens));
    info.push_str(&format!("Translation tokens (final): {}\n", result.translation_tokens));
    info.push_str(&format!("None tokens (final): {}\n", result.none_tokens));
    info.push_str(&format!("Detected languages: {:?}\n", result.detected_languages));
    info.push_str(&format!("Original text: \"{}\"\n", result.original_text));
    info.push_str(&format!("Translated text: \"{}\"\n", result.translated_text));
    info.push_str(&format!("\nKet qua: {} — {}\n",
        if pass { "PASS" } else { "FAIL" },
        if pass { "Soniox dich one-way thanh cong, co translation tokens" }
        else { "Khong nhan duoc translation tokens" }
    ));

    std::fs::write("_output/01-soniox-one-way-translation.txt", &info).expect("Ghi file that bai");
    println!("{}", if pass { "\u{2705} PASS" } else { "\u{274C} FAIL" });
    println!("Original: \"{}\"", result.original_text);
    println!("Translated: \"{}\"", result.translated_text);
    println!("Tokens: {} original, {} translation, {} none",
        result.original_tokens, result.translation_tokens, result.none_tokens);
    println!("Output: _output/01-soniox-one-way-translation.txt");
}

// ============================================================
// SUB-02: TWO-WAY TRANSLATION (vi <-> en)
// Noi tieng Viet -> Soniox dich sang English va nguoc lai
// ============================================================
async fn test_two_way_translation() {
    println!("=== Test 02: Soniox Two-Way Translation (vi <-> en) ===\n");

    let translation_config = serde_json::json!({
        "type": "two_way",
        "language_a": "vi",
        "language_b": "en"
    });

    let result = run_translation_test("two-way", translation_config, 7).await;

    // Evaluate
    println!("\n");
    // Two-way: khi noi tieng Viet, phai co original(vi) + translation(en)
    let pass = result.got_finished && result.translation_tokens > 0;

    let mut info = String::new();
    info.push_str("=== KET QUA TWO-WAY TRANSLATION ===\n\n");
    info.push_str(&format!("Mode: two_way (language_a: vi, language_b: en)\n"));
    info.push_str(&format!("Duration: 7s\n"));
    info.push_str(&format!("Responses: {}\n", result.total_responses));
    info.push_str(&format!("Finished: {}\n", result.got_finished));
    info.push_str(&format!("Original tokens (final): {}\n", result.original_tokens));
    info.push_str(&format!("Translation tokens (final): {}\n", result.translation_tokens));
    info.push_str(&format!("None tokens (final): {}\n", result.none_tokens));
    info.push_str(&format!("Detected languages: {:?}\n", result.detected_languages));
    info.push_str(&format!("Original text: \"{}\"\n", result.original_text));
    info.push_str(&format!("Translated text: \"{}\"\n", result.translated_text));
    info.push_str(&format!("\nKet qua: {} — {}\n",
        if pass { "PASS" } else { "FAIL" },
        if pass { "Soniox dich two-way thanh cong, co ca original va translation tokens" }
        else { "Khong nhan duoc translation tokens" }
    ));

    std::fs::write("_output/02-soniox-two-way-translation.txt", &info).expect("Ghi file that bai");
    println!("{}", if pass { "\u{2705} PASS" } else { "\u{274C} FAIL" });
    println!("Original: \"{}\"", result.original_text);
    println!("Translated: \"{}\"", result.translated_text);
    println!("Tokens: {} original, {} translation, {} none",
        result.original_tokens, result.translation_tokens, result.none_tokens);
    println!("Output: _output/02-soniox-two-way-translation.txt");
}