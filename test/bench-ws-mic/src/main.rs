/// bench-ws-mic v3: Tim nguyen nhan WS 700ms - TLS session, Schannel, cold vs warm
///
/// Chay: cargo run -- <SONIOX_API_KEY>

use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::Arc;
use std::time::{Duration, Instant};

use cpal::traits::{DeviceTrait, HostTrait, StreamTrait};
use tokio_tungstenite::tungstenite::Message;

const SONIOX_WS: &str = "wss://stt-rt.soniox.com/transcribe-websocket";

#[tokio::main]
async fn main() {
    let api_key = std::env::args().nth(1).unwrap_or_default();
    if api_key.is_empty() {
        eprintln!("Usage: cargo run -- <SONIOX_API_KEY>");
        std::process::exit(1);
    }

    println!("╔══════════════════════════════════════════════════════════╗");
    println!("║   BENCH v3: Tim nguyen nhan TLS 700ms                   ║");
    println!("╚══════════════════════════════════════════════════════════╝");
    println!();

    // ── [1] 10 lan lien tiep - xem co warm up khong ─────────────
    println!("─── [1] WS native-tls: 10 lan lien tiep (khoang cach 50ms) ───");
    println!("    Muc dich: neu lan 1 cham, lan 2+ nhanh -> TLS session resumption hoat dong");
    let mut times_close = Vec::new();
    for i in 1..=10 {
        let t0 = Instant::now();
        match tokio_tungstenite::connect_async(SONIOX_WS).await {
            Ok((mut ws, _)) => {
                let elapsed = t0.elapsed();
                print!("  Lan {:2}: {}ms", i, elapsed.as_millis());
                times_close.push(elapsed);
                let _ = ws.close(None).await;
                if i == 1 { println!("  ← cold start"); } 
                else if elapsed.as_millis() < 200 { println!("  ← NHANH (session reuse?)"); }
                else { println!(); }
            }
            Err(e) => println!("  Lan {:2}: THAT BAI — {}", i, e),
        }
        tokio::time::sleep(Duration::from_millis(50)).await;
    }
    let avg1 = avg(&times_close);
    let min1 = min_ms(&times_close);
    let first = times_close.first().map(|d| d.as_millis()).unwrap_or(0);
    let rest_avg = if times_close.len() > 1 {
        avg(&times_close[1..])
    } else { 0 };
    println!("  Lan 1 (cold): {}ms", first);
    println!("  Lan 2-10 avg: {}ms", rest_avg);
    println!("  Tong avg: {}ms  |  Min: {}ms", avg1, min1);
    println!();

    // ── [2] Khoang cach dai hon - TLS ticket het han? ────────────
    println!("─── [2] WS sau khi de idle 10 giay (TLS ticket con song?) ───");
    println!("    Doi 10 giay...");
    tokio::time::sleep(Duration::from_secs(10)).await;
    let mut times_after_idle = Vec::new();
    for i in 1..=3 {
        let t0 = Instant::now();
        match tokio_tungstenite::connect_async(SONIOX_WS).await {
            Ok((mut ws, _)) => {
                let elapsed = t0.elapsed();
                println!("  Lan {}: {}ms", i, elapsed.as_millis());
                times_after_idle.push(elapsed);
                let _ = ws.close(None).await;
            }
            Err(e) => println!("  Lan {}: THAT BAI — {}", i, e),
        }
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    let avg_idle = avg(&times_after_idle);
    println!("  Avg sau idle 10s: {}ms", avg_idle);
    println!();

    // ── [3] rustls voi session cache tuong minh ──────────────────
    println!("─── [3] rustls voi ClientConfig duoc tai su dung (1 config, nhieu connect) ───");
    println!("    Muc dich: TLS session cache chi hoat dong khi dung CUNG 1 config object");
    let shared_rustls_config = Arc::new(rustls_config());
    let mut times_shared = Vec::new();
    for i in 1..=8 {
        let t0 = Instant::now();
        let connector = tokio_tungstenite::Connector::Rustls(shared_rustls_config.clone());
        let req = tokio_tungstenite::tungstenite::client::IntoClientRequest::into_client_request(SONIOX_WS).unwrap();
        match tokio_tungstenite::connect_async_tls_with_config(req, None, false, Some(connector)).await {
            Ok((mut ws, _)) => {
                let elapsed = t0.elapsed();
                print!("  Lan {:2}: {}ms", i, elapsed.as_millis());
                times_shared.push(elapsed);
                let _ = ws.close(None).await;
                if i == 1 { println!("  ← cold"); }
                else if elapsed.as_millis() < 200 { println!("  ← NHANH (session cache hit!)"); }
                else { println!(); }
            }
            Err(e) => println!("  Lan {:2}: THAT BAI — {}", i, e),
        }
        tokio::time::sleep(Duration::from_millis(50)).await;
    }
    let first_shared = times_shared.first().map(|d| d.as_millis()).unwrap_or(0);
    let rest_shared = if times_shared.len() > 1 { avg(&times_shared[1..]) } else { 0 };
    println!("  Lan 1 (cold): {}ms", first_shared);
    println!("  Lan 2+ avg:   {}ms", rest_shared);
    println!();

    // ── [4] Mic open - phan tich cold vs warm ───────────────────
    println!("─── [4] Mic: cold vs warm (giu stream song vs tao moi) ───");
    println!("  --- Cold (tao moi moi lan) ---");
    let mut mic_cold = Vec::new();
    for i in 1..=5 {
        let t = bench_mic_open_cold();
        print!("  Lan {}: {}ms", i, t.as_millis());
        if i == 1 { println!("  ← cold"); } else { println!(); }
        mic_cold.push(t);
        std::thread::sleep(Duration::from_millis(300));
    }
    println!("  Avg cold: {}ms  |  Min: {}ms", avg(&mic_cold), min_ms(&mic_cold));
    println!();

    // Warm mic: giu stream song, chi "start" lai
    println!("  --- Warm (giu stream song nhu Always-On) ---");
    let host = cpal::default_host();
    let device = host.default_input_device().expect("No mic");
    let config = device.default_input_config().expect("No config");
    let stop_warm = Arc::new(AtomicBool::new(false));
    let stop_w2 = stop_warm.clone();
    // Mo stream 1 lan, giu song
    let stream_warm = device.build_input_stream(
        &config.into(),
        move |_: &[f32], _| { if stop_w2.load(Ordering::Relaxed) { return; } },
        |e| eprintln!("[warm mic] {}", e),
        None,
    ).expect("Build warm stream failed");
    stream_warm.play().expect("Play warm failed");
    std::thread::sleep(Duration::from_millis(200)); // doi stream on dinh

    let mut mic_warm = Vec::new();
    for i in 1..=5 {
        // "start" = chi mat thoi gian gui signal, stream da san sang
        let t0 = std::time::Instant::now();
        // Simulate: flip atomic flag (tuong duong start() trong Always-On)
        stop_warm.store(false, Ordering::Relaxed);
        // Khong can doi gi ca - stream da dang chay
        let elapsed = t0.elapsed();
        println!("  Lan {}: {}ms  ← warm (stream da mo san)", i, elapsed.as_millis());
        mic_warm.push(elapsed);
        std::thread::sleep(Duration::from_millis(50));
    }
    stop_warm.store(true, Ordering::Relaxed);
    drop(stream_warm);
    println!("  Avg warm: {}ms  (virtually 0 - stream always open)", avg(&mic_warm));
    println!();

    // ── Tong ket va quyet dinh cuoi cung ────────────────────────
    println!("═══════════════════════════════════════════════════════════");
    println!("TONG KET DIEU TRA:");
    println!();

    let tls_cold = first as u64;
    let tls_warm = rest_avg;
    let mic_cold_min = min_ms(&mic_cold);

    println!("  WS (native-tls):");
    println!("    Cold connect (lan dau): {}ms", tls_cold);
    println!("    Warm connect (lan sau): {}ms", tls_warm);
    let tls_speedup = tls_cold.saturating_sub(tls_warm);
    if tls_speedup > 50 {
        println!("    → TLS session resumption CO HOAT DONG (nhanh hon {}ms)", tls_speedup);
    } else {
        println!("    → TLS session resumption KHONG co hieu qua dang ke");
    }
    println!();
    println!("  rustls voi shared config:");
    println!("    Cold: {}ms  |  Warm: {}ms", first_shared, rest_shared);
    let rustls_speedup = (first_shared as u64).saturating_sub(rest_shared);
    if rustls_speedup > 50 {
        println!("    → rustls session cache CO HOAT DONG (nhanh hon {}ms)", rustls_speedup);
    } else {
        println!("    → rustls session cache KHONG co hieu qua");
    }
    println!();
    println!("  Mic:");
    println!("    Cold (tao moi): {}ms min", mic_cold_min);
    println!("    Warm (always-on): ~0ms");
    println!();

    // Quyet dinh
    println!("─── QUYET DINH CUOI CUNG ───");
    println!();

    let best_ws_achievable = tls_warm.min(rest_shared);
    
    // Kịch bản 1: pre-connect (giu WS song)
    let scenario_preconnect = 0u64; // WS da san sang
    // Kịch bản 2: song song
    let scenario_parallel = tls_warm.max(mic_cold_min);
    // Kịch bản 3: pre-connect + warm mic
    let scenario_both = 0u64; // ca 2 deu san sang

    println!("  Hien tai (tuan tu, cold):  ~{}ms", tls_cold + mic_cold_min);
    println!();
    println!("  PA1 - Pre-connect WS:      ~{}ms  (WS luon san sang, chi mo mic)", mic_cold_min);
    println!("        → Tinh don gian: them 1 Arc<Mutex<Option<WsStream>>> vao VoicePipeline");
    println!("        → Reconnect tu dong khi WS chet (heartbeat 30s)");
    println!();
    println!("  PA2 - Song song (WS warm):  ~{}ms  (WS lan dau warm, sau do nhanh hon)", scenario_parallel);
    println!("        → Giu TLS config object song suot app lifetime");
    println!("        → Moi session reconnect nhung dung session cache");
    println!();
    println!("  PA3 - Pre-connect + warm mic: ~0-10ms  (ly tuong, phuc tap nhat)");
    println!();

    if best_ws_achievable < 100 {
        println!("  TLS session cache HIEU QUA → PA2 du de dat ~{}ms", scenario_parallel);
        println!("  KHUYEN NGHI: PA2 (don gian, hieu qua, khong giu ket noi vinh vien)");
    } else {
        println!("  TLS session cache KHONG hieu qua → WS se luon ~{}ms", tls_cold);
        println!("  KHUYEN NGHI: PA1 (pre-connect) la cach duy nhat de xoa delay WS");
        println!("  → Mic van mat {}ms, consider warm mic them", mic_cold_min);
        if mic_cold_min > 100 {
            println!("  KHUYEN NGHI CUOI: PA1 + warm mic = delay ~0ms (nhu Handy)");
        }
    }
    println!("═══════════════════════════════════════════════════════════");
}

// ─────────────────────────────────────────────
// Rustls config (shared, co session cache)
// ─────────────────────────────────────────────
fn rustls_config() -> tokio_rustls::rustls::ClientConfig {
    let mut root_store = tokio_rustls::rustls::RootCertStore::empty();
    root_store.extend(webpki_roots::TLS_SERVER_ROOTS.iter().cloned());
    tokio_rustls::rustls::ClientConfig::builder()
        .with_root_certificates(root_store)
        .with_no_client_auth()
}

// ─────────────────────────────────────────────
// Helpers
// ─────────────────────────────────────────────

/// Mo mic cold (tao moi hoan toan), doi sample dau tien, dong lai
fn bench_mic_open_cold() -> Duration {
    let t = Instant::now();
    let host = cpal::default_host();
    let device = host.default_input_device().expect("No mic");
    let config = device.default_input_config().expect("No config");
    let (tx, rx) = std::sync::mpsc::channel::<()>();
    let sent = Arc::new(AtomicBool::new(false));
    let sent2 = sent.clone();
    let stream = device.build_input_stream(
        &config.into(),
        move |_: &[f32], _| {
            if !sent2.swap(true, Ordering::Relaxed) { let _ = tx.send(()); }
        },
        |e| eprintln!("[mic cold] {}", e),
        None,
    ).expect("Build failed");
    stream.play().expect("Play failed");
    let _ = rx.recv_timeout(Duration::from_secs(3));
    let elapsed = t.elapsed();
    drop(stream);
    elapsed
}

fn avg(v: &[Duration]) -> u64 {
    if v.is_empty() { return 0; }
    (v.iter().sum::<Duration>() / v.len() as u32).as_millis() as u64
}

fn min_ms(v: &[Duration]) -> u64 {
    v.iter().map(|d| d.as_millis() as u64).min().unwrap_or(0)
}

mod url {}
