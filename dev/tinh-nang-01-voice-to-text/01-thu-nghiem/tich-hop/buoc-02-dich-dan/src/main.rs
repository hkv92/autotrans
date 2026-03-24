// Bước 2 tích hợp: Mic → Soniox (+ Translation) → Transcript + Dịch → Clipboard → Ctrl+V
// Ghép mod-01 (audio) + mod-02 (soniox) + mod-04 (translation) + mod-03 (paste)
// Chạy: cargo run
// Yêu cầu: $env:SONIOX_API_KEY="your-key"

use arboard::Clipboard;
use cpal::traits::{DeviceTrait, HostTrait, StreamTrait};
use cpal::{FromSample, Sample, SizedSample};
use enigo::{Direction, Enigo, Key, Keyboard, Settings};
use futures_util::{SinkExt, StreamExt};
use rubato::{FftFixedIn, Resampler};
use serde::{Deserialize, Serialize};
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{mpsc, Arc};
use tokio_tungstenite::tungstenite::Message;

// ============================================================
// CONSTANTS
// ============================================================
const SONIOX_WS: &str = "wss://stt-rt.soniox.com/transcribe-websocket";
const TARGET_RATE: u32 = 16000;
const CHUNK_SIZE: usize = 1024;

// ============================================================
// TYPES
// ============================================================
enum AudioChunk {
    Samples(Vec<f32>),
    EndOfStream,
}

#[derive(Serialize)]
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

#[derive(Deserialize)]
struct SonioxResponse {
    #[serde(default)]
    tokens: Vec<SonioxToken>,
    #[serde(default)]
    finished: bool,
    #[serde(default)]
    error_code: Option<u32>,
    #[serde(default)]
    error_message: Option<String>,
}

#[derive(Deserialize)]
struct SonioxToken {
    text: String,
    #[serde(default)]
    is_final: bool,
    #[serde(default)]
    translation_status: Option<String>,
}

// ============================================================
// AUDIO: Resampler (rubato FFT)
// ============================================================
struct FrameResampler {
    resampler: Option<FftFixedIn<f32>>,
    chunk_in: usize,
    in_buf: Vec<f32>,
}

impl FrameResampler {
    fn new(in_hz: usize, out_hz: usize) -> Self {
        let resampler = (in_hz != out_hz).then(|| {
            FftFixedIn::<f32>::new(in_hz, out_hz, CHUNK_SIZE, 1, 1)
                .expect("Khong tao duoc resampler")
        });
        Self { resampler, chunk_in: CHUNK_SIZE, in_buf: Vec::with_capacity(CHUNK_SIZE) }
    }

    fn push(&mut self, mut src: &[f32], mut emit: impl FnMut(&[f32])) {
        if self.resampler.is_none() { emit(src); return; }
        while !src.is_empty() {
            let take = (self.chunk_in - self.in_buf.len()).min(src.len());
            self.in_buf.extend_from_slice(&src[..take]);
            src = &src[take..];
            if self.in_buf.len() == self.chunk_in {
                if let Ok(out) = self.resampler.as_mut().unwrap().process(&[&self.in_buf[..]], None) {
                    emit(&out[0]);
                }
                self.in_buf.clear();
            }
        }
    }

    fn finish(&mut self, mut emit: impl FnMut(&[f32])) {
        if let Some(ref mut r) = self.resampler {
            if !self.in_buf.is_empty() {
                self.in_buf.resize(self.chunk_in, 0.0);
                if let Ok(out) = r.process(&[&self.in_buf[..]], None) { (emit)(&out[0]); }
            }
        }
    }
}

// ============================================================
// AUDIO: Mic setup
// ============================================================
fn get_preferred_config(device: &cpal::Device) -> Result<cpal::SupportedStreamConfig, String> {
    let supported = device.supported_input_configs().map_err(|e| e.to_string())?;
    let mut best: Option<cpal::SupportedStreamConfigRange> = None;
    for range in supported {
        if range.min_sample_rate().0 <= TARGET_RATE && range.max_sample_rate().0 >= TARGET_RATE {
            let better = best.as_ref().map_or(true, |cur| {
                let score = |f: cpal::SampleFormat| match f {
                    cpal::SampleFormat::F32 => 4, cpal::SampleFormat::I16 => 3,
                    cpal::SampleFormat::I32 => 2, _ => 1,
                };
                score(range.sample_format()) > score(cur.sample_format())
            });
            if better { best = Some(range); }
        }
    }
    if let Some(cfg) = best {
        return Ok(cfg.with_sample_rate(cpal::SampleRate(TARGET_RATE)));
    }
    device.default_input_config().map_err(|e| e.to_string())
}

fn build_stream<T>(
    device: &cpal::Device, config: &cpal::SupportedStreamConfig,
    tx: mpsc::Sender<AudioChunk>, channels: usize, stop: Arc<AtomicBool>,
) -> Result<cpal::Stream, cpal::BuildStreamError>
where T: Sample + SizedSample + Send + 'static, f32: FromSample<T> {
    let mut buf = Vec::new();
    let mut eos = false;
    device.build_input_stream(&config.clone().into(), move |data: &[T], _: &cpal::InputCallbackInfo| {
        if stop.load(Ordering::Relaxed) {
            if !eos { let _ = tx.send(AudioChunk::EndOfStream); eos = true; }
            return;
        }
        eos = false;
        buf.clear();
        if channels == 1 {
            buf.extend(data.iter().map(|&s| f32::from_sample(s)));
        } else {
            for frame in data.chunks_exact(channels) {
                buf.push(frame.iter().map(|&s| f32::from_sample(s)).sum::<f32>() / channels as f32);
            }
        }
        let _ = tx.send(AudioChunk::Samples(buf.clone()));
    }, |e| eprintln!("Stream error: {}", e), None)
}

fn build_stream_dispatch(
    device: &cpal::Device, config: &cpal::SupportedStreamConfig,
    tx: mpsc::Sender<AudioChunk>, channels: usize, stop: Arc<AtomicBool>,
) -> Result<cpal::Stream, String> {
    match config.sample_format() {
        cpal::SampleFormat::U8  => build_stream::<u8>(device, config, tx, channels, stop),
        cpal::SampleFormat::I8  => build_stream::<i8>(device, config, tx, channels, stop),
        cpal::SampleFormat::I16 => build_stream::<i16>(device, config, tx, channels, stop),
        cpal::SampleFormat::I32 => build_stream::<i32>(device, config, tx, channels, stop),
        cpal::SampleFormat::F32 => build_stream::<f32>(device, config, tx, channels, stop),
        fmt => return Err(format!("Unsupported: {:?}", fmt)),
    }.map_err(|e| format!("Build stream failed: {}", e))
}

// ============================================================
// SONIOX: Helpers
// ============================================================
fn f32_to_pcm_s16le(samples: &[f32]) -> Vec<u8> {
    let mut bytes = Vec::with_capacity(samples.len() * 2);
    for &s in samples {
        bytes.extend_from_slice(&((s.clamp(-1.0, 1.0) * 32767.0) as i16).to_le_bytes());
    }
    bytes
}

fn get_api_key() -> Result<String, String> {
    std::env::var("SONIOX_API_KEY")
        .map_err(|_| "Chua set SONIOX_API_KEY. Chay: $env:SONIOX_API_KEY=\"your-key\"".into())
}

fn make_soniox_config(api_key: &str) -> String {
    serde_json::to_string(&SonioxConfig {
        api_key: api_key.to_string(),
        model: "stt-rt-v4".to_string(),
        audio_format: "pcm_s16le".to_string(),
        sample_rate: TARGET_RATE,
        num_channels: 1,
        language_hints: vec!["vi".to_string(), "en".to_string()],
        enable_endpoint_detection: true,
        enable_language_identification: true,
        translation: Some(serde_json::json!({
            "type": "one_way",
            "target_language": "en"
        })),
    }).unwrap()
}

// ============================================================
// PASTE: Clipboard + Ctrl+V
// ============================================================
fn paste_text(text: &str) -> Result<(), String> {
    // 1. Set clipboard
    let mut clip = Clipboard::new().map_err(|e| format!("Clipboard init: {}", e))?;
    clip.set_text(text).map_err(|e| format!("Clipboard set: {}", e))?;
    println!("[paste] Clipboard set: \"{}\"", text);

    // 2. Nho delay de clipboard san sang
    std::thread::sleep(std::time::Duration::from_millis(100));

    // 3. Simulate Ctrl+V
    let mut enigo = Enigo::new(&Settings::default())
        .map_err(|e| format!("Enigo init: {}", e))?;

    enigo.key(Key::Control, Direction::Press)
        .map_err(|e| format!("Press Ctrl: {}", e))?;
    std::thread::sleep(std::time::Duration::from_millis(50));

    enigo.key(Key::Unicode('v'), Direction::Click)
        .map_err(|e| format!("Click V: {}", e))?;
    std::thread::sleep(std::time::Duration::from_millis(50));

    enigo.key(Key::Control, Direction::Release)
        .map_err(|e| format!("Release Ctrl: {}", e))?;
    std::thread::sleep(std::time::Duration::from_millis(50));

    println!("[paste] Ctrl+V sent");
    Ok(())
}

// ============================================================
// MAIN: Mic → Soniox (+ Translation) → Transcript + Dịch → Paste
// ============================================================
#[tokio::main]
async fn main() {
    println!("=== Buoc 2: Mic -> Soniox + Translation -> Paste ===\n");

    // 1. API key
    let api_key = match get_api_key() {
        Ok(k) => { println!("[ok] API key loaded"); k }
        Err(e) => { println!("[loi] {}", e); return; }
    };

    // 2. Setup mic
    let host = cpal::default_host();
    let device = host.default_input_device().expect("Khong tim thay mic");
    let name = device.name().unwrap_or_else(|_| "Unknown".into());
    let config = get_preferred_config(&device).expect("Khong lay duoc config");
    let rate = config.sample_rate().0;
    let ch = config.channels() as usize;
    println!("[mic] {} — {}Hz {}ch {:?}", name, rate, ch, config.sample_format());

    // 3. Connect Soniox
    println!("[ws] Ket noi Soniox...");
    let (ws, _) = tokio_tungstenite::connect_async(SONIOX_WS).await
        .expect("WebSocket connect failed");
    let (mut ws_write, mut ws_read) = ws.split();
    println!("[ws] Da ket noi");

    // 4. Send config (with translation)
    let config_json = make_soniox_config(&api_key);
    ws_write.send(Message::Text(config_json)).await
        .expect("Send config failed");
    println!("[ws] Config sent (with translation: one_way vi->en)");

    // 5. Audio pipeline: mic → channel → worker → resample → PCM
    let (sample_tx, sample_rx) = mpsc::channel::<AudioChunk>();
    let stop = Arc::new(AtomicBool::new(false));
    let stream = build_stream_dispatch(&device, &config, sample_tx, ch, stop.clone())
        .expect("Khong tao duoc stream");

    let (pcm_tx, mut pcm_rx) = tokio::sync::mpsc::channel::<Vec<u8>>(100);

    let worker = std::thread::spawn(move || {
        let mut resampler = FrameResampler::new(rate as usize, TARGET_RATE as usize);
        let mut total: u64 = 0;
        loop {
            match sample_rx.recv() {
                Ok(AudioChunk::Samples(data)) => {
                    resampler.push(&data, |out| {
                        total += out.len() as u64;
                        let _ = pcm_tx.blocking_send(f32_to_pcm_s16le(out));
                    });
                }
                Ok(AudioChunk::EndOfStream) | Err(_) => {
                    resampler.finish(|out| {
                        total += out.len() as u64;
                        let _ = pcm_tx.blocking_send(f32_to_pcm_s16le(out));
                    });
                    break;
                }
            }
        }
        total
    });

    // 6. Ghi am 7 giay
    let dur = 7u64;
    println!("\n[rec] Noi gi do trong {} giay...\n", dur);
    stream.play().expect("Khong play duoc");

    // Task gui PCM qua WS
    let send_task = tokio::spawn(async move {
        let mut sent: u64 = 0;
        while let Some(pcm) = pcm_rx.recv().await {
            sent += pcm.len() as u64;
            if ws_write.send(Message::Binary(pcm)).await.is_err() { break; }
        }
        let _ = ws_write.send(Message::Text(String::new())).await;
        sent
    });

    // Task nhan transcript + translation
    let recv_task = tokio::spawn(async move {
        let mut original_text = String::new();
        let mut translated_text = String::new();
        let mut original_tokens: u32 = 0;
        let mut translation_tokens: u32 = 0;
        let mut tokens_total: u32 = 0;
        let mut finished = false;

        let mut nf_original = String::new();
        let mut nf_translated = String::new();

        while let Some(Ok(Message::Text(text))) = ws_read.next().await {
            if let Ok(resp) = serde_json::from_str::<SonioxResponse>(&text) {
                if let Some(code) = resp.error_code {
                    println!("\n[loi] Soniox error {}: {}",
                        code, resp.error_message.as_deref().unwrap_or("?"));
                    break;
                }
                if resp.finished { finished = true; break; }
                if !resp.tokens.is_empty() {
                    tokens_total += resp.tokens.len() as u32;
                    nf_original.clear();
                    nf_translated.clear();

                    for t in &resp.tokens {
                        let status = t.translation_status.as_deref().unwrap_or("none");
                        match status {
                            "original" | "none" => {
                                if t.is_final {
                                    original_text.push_str(&t.text);
                                    original_tokens += 1;
                                } else {
                                    nf_original.push_str(&t.text);
                                }
                            }
                            "translation" => {
                                if t.is_final {
                                    translated_text.push_str(&t.text);
                                    translation_tokens += 1;
                                } else {
                                    nf_translated.push_str(&t.text);
                                }
                            }
                            _ => {
                                if t.is_final { original_text.push_str(&t.text); }
                                else { nf_original.push_str(&t.text); }
                            }
                        }
                    }

                    // Realtime display: original | translated
                    print!("\r\x1b[2K\x1b[32m{}\x1b[90m{}\x1b[0m", original_text, nf_original);
                    if !translated_text.is_empty() || !nf_translated.is_empty() {
                        print!(" \x1b[36m| {}\x1b[90m{}\x1b[0m", translated_text, nf_translated);
                    }
                    use std::io::Write;
                    let _ = std::io::stdout().flush();
                }
            }
        }
        (original_text, translated_text, original_tokens, translation_tokens, tokens_total, finished)
    });

    // Doi het thoi gian
    tokio::time::sleep(tokio::time::Duration::from_secs(dur)).await;
    stop.store(true, Ordering::Relaxed);
    tokio::time::sleep(tokio::time::Duration::from_millis(300)).await;
    drop(stream);

    let total_samples = worker.join().expect("Worker panic");
    let bytes_sent = send_task.await.expect("Send panic");
    let (original_text, translated_text, original_tokens, translation_tokens, tokens_total, finished)
        = recv_task.await.expect("Recv panic");

    // 7. Paste text — dùng bản dịch nếu có, ngược lại dùng transcript gốc
    let paste_result = if !translated_text.trim().is_empty() {
        println!("\n\n[paste] Dung ban dich: \"{}\"", translated_text);
        paste_text(&translated_text)
    } else if !original_text.trim().is_empty() {
        println!("\n\n[paste] Khong co ban dich, dung transcript goc: \"{}\"", original_text);
        paste_text(&original_text)
    } else {
        println!("\n\n[paste] Khong co text de paste");
        Err("Khong co text".into())
    };
    let paste_ok = paste_result.is_ok();
    if let Err(ref e) = paste_result {
        println!("[loi] Paste that bai: {}", e);
    }

    // 8. Ket qua
    println!("\n=== KET QUA ===");
    println!("Mic: {}", name);
    println!("Audio: {}Hz {}ch -> {}Hz mono", rate, ch, TARGET_RATE);
    println!("Samples: {} | Sent: {:.1}KB", total_samples, bytes_sent as f64 / 1024.0);
    println!("Tokens: {} total ({} original, {} translation) | Finished: {}",
        tokens_total, original_tokens, translation_tokens, finished);
    println!("Original: \"{}\"", original_text);
    println!("Translated: \"{}\"", translated_text);
    println!("Paste: {}", if paste_ok { "OK" } else { "FAIL" });

    let pass = finished && !original_text.is_empty() && translation_tokens > 0 && paste_ok;
    println!("\n{}", if pass {
        ">>> PASS — Mic -> Soniox -> Translation -> Paste thanh cong"
    } else {
        ">>> FAIL — Xem chi tiet o tren"
    });

    // Ghi output
    std::fs::create_dir_all("_output").ok();
    let mut info = format!("=== BUOC 2: MIC -> SONIOX + TRANSLATION -> PASTE ===\n\n");
    info.push_str(&format!("Mic: {}\nInput: {}Hz {}ch\nOutput: {}Hz mono PCM s16le\n",
        name, rate, ch, TARGET_RATE));
    info.push_str(&format!("Samples: {}\nBytes sent: {:.1}KB\n", total_samples, bytes_sent as f64 / 1024.0));
    info.push_str(&format!("Tokens: {} total ({} original, {} translation)\nFinished: {}\n",
        tokens_total, original_tokens, translation_tokens, finished));
    info.push_str(&format!("Original text: \"{}\"\n", original_text));
    info.push_str(&format!("Translated text: \"{}\"\n", translated_text));
    info.push_str(&format!("Paste: {}\n\n", if paste_ok { "OK" } else { "FAIL" }));
    info.push_str(&format!("Ket qua: {}\n", if pass { "PASS" } else { "FAIL" }));
    std::fs::write("_output/buoc-02-result.txt", &info).ok();
}