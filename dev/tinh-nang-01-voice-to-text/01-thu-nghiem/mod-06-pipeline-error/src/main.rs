use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};

// ============================================================
// TYPES — dùng chung cho cả 3 sub
// ============================================================

#[derive(Debug, Clone, PartialEq)]
enum PipelineState {
    Idle,
    Recording,
    Processing,  // Gửi audio → Soniox
    Translating, // Đang dịch (nếu có)
    Done,
    Error(String),
}

impl std::fmt::Display for PipelineState {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        match self {
            PipelineState::Idle        => write!(f, "Idle"),
            PipelineState::Recording   => write!(f, "Dang ghi am..."),
            PipelineState::Processing  => write!(f, "Dang xu ly..."),
            PipelineState::Translating => write!(f, "Dang dich..."),
            PipelineState::Done        => write!(f, "Hoan thanh"),
            PipelineState::Error(e)    => write!(f, "Loi: {}", e),
        }
    }
}

#[derive(Debug, Clone)]
struct OverlayState {
    visible: bool,
    state: PipelineState,
}

impl OverlayState {
    fn new() -> Self {
        Self { visible: false, state: PipelineState::Idle }
    }
    fn show(&mut self, state: PipelineState) {
        self.visible = true;
        self.state = state;
    }
    fn hide(&mut self) {
        self.visible = false;
        self.state = PipelineState::Idle;
    }
}

#[derive(Debug, Clone)]
struct ToastMessage {
    kind: ToastKind,
    message: String,
    timestamp: std::time::SystemTime,
}

#[derive(Debug, Clone, PartialEq)]
enum ToastKind {
    Error,
    Warning,
    Info,
    Success,
}

impl std::fmt::Display for ToastKind {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        match self {
            ToastKind::Error   => write!(f, "ERROR"),
            ToastKind::Warning => write!(f, "WARN"),
            ToastKind::Info    => write!(f, "INFO"),
            ToastKind::Success => write!(f, "OK"),
        }
    }
}

// Toast queue (simulate sonner)
struct ToastQueue {
    messages: Vec<ToastMessage>,
}

impl ToastQueue {
    fn new() -> Self { Self { messages: Vec::new() } }
    fn push(&mut self, kind: ToastKind, message: &str) {
        self.messages.push(ToastMessage {
            kind: kind.clone(),
            message: message.to_string(),
            timestamp: std::time::SystemTime::now(),
        });
        // Print to console (simulate UI toast)
        let icon = match &kind {
            ToastKind::Error   => "🔴",
            ToastKind::Warning => "🟡",
            ToastKind::Info    => "🔵",
            ToastKind::Success => "🟢",
        };
        println!("    {} [{}] {}", icon, kind, message);
    }
    fn count(&self) -> usize { self.messages.len() }
    fn last_kind(&self) -> Option<&ToastKind> {
        self.messages.last().map(|m| &m.kind)
    }
}



// ============================================================
// SUB-01: PIPELINE ORCHESTRATION
// ============================================================

fn simulate_record(duration_ms: u64) -> Result<Vec<u8>, String> {
    println!("    [record] Ghi am {}ms...", duration_ms);
    std::thread::sleep(Duration::from_millis(duration_ms.min(100)));
    if duration_ms == 0 {
        return Err("Khong co audio (0ms)".to_string());
    }
    Ok(vec![0u8; (duration_ms * 32) as usize])
}

fn simulate_soniox(audio: &[u8], fail: bool) -> Result<String, String> {
    println!("    [soniox] Xu ly {} bytes audio...", audio.len());
    std::thread::sleep(Duration::from_millis(50));
    if fail {
        return Err("Soniox: timeout ket noi".to_string());
    }
    Ok("Xin chao the gioi".to_string())
}

fn simulate_translate(text: &str, enabled: bool) -> Result<String, String> {
    if !enabled { return Ok(text.to_string()); }
    println!("    [translate] Dich: \"{}\"", text);
    std::thread::sleep(Duration::from_millis(30));
    Ok(format!("Hello world [dich tu: {}]", text))
}

fn simulate_paste(text: &str) -> Result<(), String> {
    println!("    [paste] Dan: \"{}\"", text);
    Ok(())
}

fn run_pipeline(
    overlay: &mut OverlayState,
    toast: &mut ToastQueue,
    duration_ms: u64,
    soniox_fail: bool,
    translation_enabled: bool,
) -> Result<String, String> {
    overlay.show(PipelineState::Recording);
    println!("    Overlay: {}", overlay.state);
    let audio = simulate_record(duration_ms).map_err(|e| {
        let msg = format!("Ghi am that bai: {}", e);
        toast.push(ToastKind::Error, &msg);
        overlay.hide();
        msg
    })?;

    overlay.show(PipelineState::Processing);
    println!("    Overlay: {}", overlay.state);
    let transcript = simulate_soniox(&audio, soniox_fail).map_err(|e| {
        let msg = format!("Soniox that bai: {}", e);
        toast.push(ToastKind::Error, &msg);
        overlay.hide();
        msg
    })?;

    overlay.show(PipelineState::Translating);
    println!("    Overlay: {}", overlay.state);
    let final_text = simulate_translate(&transcript, translation_enabled).map_err(|e| {
        let msg = format!("Dich that bai: {}", e);
        toast.push(ToastKind::Error, &msg);
        overlay.hide();
        msg
    })?;

    simulate_paste(&final_text).map_err(|e| {
        let msg = format!("Dan that bai: {}", e);
        toast.push(ToastKind::Error, &msg);
        overlay.hide();
        msg
    })?;

    overlay.show(PipelineState::Done);
    println!("    Overlay: {}", overlay.state);
    std::thread::sleep(Duration::from_millis(20));
    overlay.hide();
    Ok(final_text)
}

fn test_pipeline_orchestration() {
    println!("\n============================================================");
    println!("  SUB-01: PIPELINE ORCHESTRATION");
    println!("============================================================\n");

    let mut pass_count = 0;
    let mut fail_count = 0;

    // Test 1: Pipeline thành công, không dịch
    println!("[1] Pipeline thanh cong (khong dich)...");
    let mut overlay = OverlayState::new();
    let mut toast = ToastQueue::new();
    match run_pipeline(&mut overlay, &mut toast, 500, false, false) {
        Ok(text) if !overlay.visible && text.contains("Xin chao") => {
            println!("    PASS — result: \"{}\", overlay an", text);
            pass_count += 1;
        }
        Ok(text) => { println!("    FAIL — visible={}, text={}", overlay.visible, text); fail_count += 1; }
        Err(e)   => { println!("    FAIL — {}", e); fail_count += 1; }
    }

    // Test 2: Pipeline thành công, có dịch
    println!("\n[2] Pipeline thanh cong (co dich)...");
    let mut overlay = OverlayState::new();
    let mut toast = ToastQueue::new();
    match run_pipeline(&mut overlay, &mut toast, 500, false, true) {
        Ok(text) if !overlay.visible && text.contains("Hello world") => {
            println!("    PASS — result: \"{}\", overlay an", text);
            pass_count += 1;
        }
        Ok(text) => { println!("    FAIL — visible={}, text={}", overlay.visible, text); fail_count += 1; }
        Err(e)   => { println!("    FAIL — {}", e); fail_count += 1; }
    }

    // Test 3: Soniox lỗi → overlay tự ẩn
    println!("\n[3] Soniox loi → overlay tu an...");
    let mut overlay = OverlayState::new();
    let mut toast = ToastQueue::new();
    match run_pipeline(&mut overlay, &mut toast, 500, true, false) {
        Err(_) if !overlay.visible && toast.count() > 0 => {
            println!("    PASS — overlay an, toast hien ({} msg)", toast.count());
            pass_count += 1;
        }
        Err(_) => { println!("    FAIL — overlay.visible={}, toast={}", overlay.visible, toast.count()); fail_count += 1; }
        Ok(_)  => { println!("    FAIL — nen bao loi nhung lai ok"); fail_count += 1; }
    }

    // Test 4: Ghi âm 0ms → lỗi ngay từ đầu
    println!("\n[4] Record 0ms (khong co audio)...");
    let mut overlay = OverlayState::new();
    let mut toast = ToastQueue::new();
    match run_pipeline(&mut overlay, &mut toast, 0, false, false) {
        Err(_) if !overlay.visible => {
            println!("    PASS — overlay an sau loi ghi am");
            pass_count += 1;
        }
        Err(_) => { println!("    FAIL — overlay van hien sau loi"); fail_count += 1; }
        Ok(_)  => { println!("    FAIL — nen bao loi nhung lai ok"); fail_count += 1; }
    }

    // Test 5: State transitions đúng thứ tự
    println!("\n[5] Kiem tra state transitions...");
    let mut overlay2 = OverlayState::new();
    let expected: Vec<&str> = vec!["Dang ghi am...", "Dang xu ly...", "Dang dich...", "Hoan thanh"];
    let mut states_seen: Vec<String> = Vec::new();
    for s in [PipelineState::Recording, PipelineState::Processing, PipelineState::Translating, PipelineState::Done] {
        overlay2.show(s);
        states_seen.push(overlay2.state.to_string());
    }
    overlay2.hide();
    if states_seen == expected && !overlay2.visible {
        println!("    PASS — transitions: {:?}", states_seen);
        pass_count += 1;
    } else {
        println!("    FAIL — got {:?}", states_seen);
        fail_count += 1;
    }

    println!("\n--- Sub-01 Ket qua: {}/{} PASS ---", pass_count, pass_count + fail_count);
    if fail_count == 0 { println!("\x1b[32m>>> SUB-01: PASS <<<\x1b[0m"); }
    else { println!("\x1b[31m>>> SUB-01: FAIL ({} tests failed) <<<\x1b[0m", fail_count); }
}


// ============================================================
// SUB-02: ERROR TOAST NOTIFICATION
// ============================================================

fn test_error_toast() {
    println!("\n============================================================");
    println!("  SUB-02: ERROR TOAST NOTIFICATION");
    println!("============================================================\n");

    let mut pass_count = 0;
    let mut fail_count = 0;

    // Test 1: Hiện toast lỗi khi không có mạng
    println!("[1] Toast loi 'khong co mang'...");
    let mut q = ToastQueue::new();
    q.push(ToastKind::Error, "Khong ket duoc Soniox API (timeout 10s)");
    if q.count() == 1 && *q.last_kind().unwrap() == ToastKind::Error {
        println!("    PASS — toast loi hien thanh cong");
        pass_count += 1;
    } else {
        println!("    FAIL"); fail_count += 1;
    }

    // Test 2: Toast cảnh báo khi API key trống
    println!("\n[2] Toast canh bao 'API key trong'...");
    let mut q = ToastQueue::new();
    q.push(ToastKind::Warning, "API key chua duoc cau hinh. Vao Settings → Voice-to-Text de nhap key.");
    if q.count() == 1 && *q.last_kind().unwrap() == ToastKind::Warning {
        println!("    PASS — toast canh bao hien thanh cong");
        pass_count += 1;
    } else {
        println!("    FAIL"); fail_count += 1;
    }

    // Test 3: Toast info khi transcript rỗng
    println!("\n[3] Toast info 'khong nghe duoc gi'...");
    let mut q = ToastQueue::new();
    q.push(ToastKind::Info, "Khong nhan dien duoc giong noi. Thu lai?");
    if q.count() == 1 && *q.last_kind().unwrap() == ToastKind::Info {
        println!("    PASS — toast info hien thanh cong");
        pass_count += 1;
    } else {
        println!("    FAIL"); fail_count += 1;
    }

    // Test 4: Toast success khi hoàn thành
    println!("\n[4] Toast success khi hoan thanh...");
    let mut q = ToastQueue::new();
    q.push(ToastKind::Success, "Da dan: \"Xin chao the gioi\"");
    if q.count() == 1 && *q.last_kind().unwrap() == ToastKind::Success {
        println!("    PASS — toast success hien thanh cong");
        pass_count += 1;
    } else {
        println!("    FAIL"); fail_count += 1;
    }

    // Test 5: Nhiều toast cùng lúc (chỉ hiện cái gần nhất)
    println!("\n[5] Nhieu toast - last-in wins...");
    let mut q = ToastQueue::new();
    q.push(ToastKind::Error, "Loi 1");
    q.push(ToastKind::Warning, "Canh bao 2");
    q.push(ToastKind::Info, "Thong tin 3");
    if q.count() == 3 && *q.last_kind().unwrap() == ToastKind::Info {
        println!("    PASS — {} toasts, last={:?}", q.count(), q.last_kind().unwrap());
        pass_count += 1;
    } else {
        println!("    FAIL"); fail_count += 1;
    }

    // Test 6: Toast từ pipeline error tích hợp
    println!("\n[6] Toast tu pipeline error...");
    let mut overlay = OverlayState::new();
    let mut q = ToastQueue::new();
    // Chạy pipeline với soniox fail để trigger toast
    let _ = run_pipeline(&mut overlay, &mut q, 300, true, false);
    if q.count() > 0 && *q.last_kind().unwrap() == ToastKind::Error {
        println!("    PASS — pipeline tu dong push toast loi");
        pass_count += 1;
    } else {
        println!("    FAIL — toast count={}", q.count());
        fail_count += 1;
    }

    println!("\n--- Sub-02 Ket qua: {}/{} PASS ---", pass_count, pass_count + fail_count);
    if fail_count == 0 { println!("\x1b[32m>>> SUB-02: PASS <<<\x1b[0m"); }
    else { println!("\x1b[31m>>> SUB-02: FAIL ({} tests failed) <<<\x1b[0m", fail_count); }
}

// ============================================================
// SUB-03: OVERLAY CLEANUP
// ============================================================

fn test_overlay_cleanup() {
    println!("\n============================================================");
    println!("  SUB-03: OVERLAY CLEANUP");
    println!("============================================================\n");

    let mut pass_count = 0;
    let mut fail_count = 0;

    // Test 1: Overlay ẩn sau khi pipeline hoàn thành bình thường
    println!("[1] Overlay an sau pipeline hoan thanh...");
    let mut overlay = OverlayState::new();
    let mut toast = ToastQueue::new();
    let _ = run_pipeline(&mut overlay, &mut toast, 300, false, false);
    if !overlay.visible && overlay.state == PipelineState::Idle {
        println!("    PASS — overlay.visible=false, state=Idle");
        pass_count += 1;
    } else {
        println!("    FAIL — visible={}, state={}", overlay.visible, overlay.state);
        fail_count += 1;
    }

    // Test 2: Overlay ẩn khi lỗi Soniox
    println!("\n[2] Overlay an khi loi Soniox...");
    let mut overlay = OverlayState::new();
    let mut toast = ToastQueue::new();
    let _ = run_pipeline(&mut overlay, &mut toast, 300, true, false);
    if !overlay.visible && overlay.state == PipelineState::Idle {
        println!("    PASS — overlay.visible=false, state=Idle");
        pass_count += 1;
    } else {
        println!("    FAIL — visible={}, state={}", overlay.visible, overlay.state);
        fail_count += 1;
    }

    // Test 3: Overlay ẩn khi lỗi ghi âm
    println!("\n[3] Overlay an khi loi ghi am...");
    let mut overlay = OverlayState::new();
    let mut toast = ToastQueue::new();
    let _ = run_pipeline(&mut overlay, &mut toast, 0, false, false);
    if !overlay.visible && overlay.state == PipelineState::Idle {
        println!("    PASS — overlay.visible=false, state=Idle");
        pass_count += 1;
    } else {
        println!("    FAIL — visible={}, state={}", overlay.visible, overlay.state);
        fail_count += 1;
    }

    // Test 4: Overlay reset state về Idle sau khi hide
    println!("\n[4] Overlay reset state ve Idle sau hide...");
    let mut overlay = OverlayState::new();
    overlay.show(PipelineState::Recording);
    overlay.show(PipelineState::Processing);
    overlay.hide();
    if overlay.state == PipelineState::Idle && !overlay.visible {
        println!("    PASS — state reset = Idle");
        pass_count += 1;
    } else {
        println!("    FAIL — state={:?}, visible={}", overlay.state, overlay.visible);
        fail_count += 1;
    }

    // Test 5: Nhiều pipeline chạy liên tiếp — overlay luôn sạch
    println!("\n[5] Nhieu pipeline lien tiep — overlay luon sach...");
    let mut overlay = OverlayState::new();
    let mut all_clean = true;
    for i in 0..5 {
        let mut toast = ToastQueue::new();
        let fail_soniox = i % 2 == 1; // lẻ thì fail
        let _ = run_pipeline(&mut overlay, &mut toast, 200, fail_soniox, false);
        if overlay.visible || overlay.state != PipelineState::Idle {
            println!("    Run {} — FAIL: visible={}, state={}", i, overlay.visible, overlay.state);
            all_clean = false;
        }
    }
    if all_clean {
        println!("    PASS — 5 pipeline runs, overlay sach sau moi run");
        pass_count += 1;
    } else {
        println!("    FAIL");
        fail_count += 1;
    }

    println!("\n--- Sub-03 Ket qua: {}/{} PASS ---", pass_count, pass_count + fail_count);
    if fail_count == 0 { println!("\x1b[32m>>> SUB-03: PASS <<<\x1b[0m"); }
    else { println!("\x1b[31m>>> SUB-03: FAIL ({} tests failed) <<<\x1b[0m", fail_count); }
}

// ============================================================
// MAIN
// ============================================================

fn main() {
    let args: Vec<String> = std::env::args().collect();

    println!("\n\x1b[1m========================================\x1b[0m");
    println!("\x1b[1m  MOD-06: PIPELINE & ERROR — THU NGHIEM\x1b[0m");
    println!("\x1b[1m========================================\x1b[0m");

    if args.len() > 1 {
        match args[1].as_str() {
            "1" => test_pipeline_orchestration(),
            "2" => test_error_toast(),
            "3" => test_overlay_cleanup(),
            _ => {
                println!("Usage: mod-06 [1|2|3]");
                println!("  1 = Sub-01: Pipeline Orchestration");
                println!("  2 = Sub-02: Error Toast Notification");
                println!("  3 = Sub-03: Overlay Cleanup");
            }
        }
    } else {
        test_pipeline_orchestration();
        test_error_toast();
        test_overlay_cleanup();
    }

    println!("\n\x1b[1m========================================\x1b[0m");
    println!("\x1b[1m  HOAN THANH\x1b[0m");
    println!("\x1b[1m========================================\x1b[0m\n");
}
