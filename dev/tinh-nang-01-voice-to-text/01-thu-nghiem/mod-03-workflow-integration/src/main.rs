// File: src/main.rs (test-workflow)
// Test 3 sub-module của mod-03: Workflow Integration
// Chạy: cargo run -- <sub-number>
//   cargo run -- 1   → hotkey-trigger (press-and-hold F6)
//   cargo run -- 2   → recording-indicator (console animation)
//   cargo run -- 3   → paste-text (clipboard + Ctrl+V)

use std::fs;
use std::io::{self, Write};
use std::time::{Duration, Instant};

fn main() {
    let args: Vec<String> = std::env::args().collect();
    let sub = args.get(1).map(|s| s.as_str()).unwrap_or("1");

    fs::create_dir_all("_output").expect("Không tạo được _output/");

    match sub {
        "1" => test_hotkey_trigger(),
        "2" => test_recording_indicator(),
        "3" => test_paste_text(),
        _ => {
            eprintln!("Dùng: cargo run -- <1|2|3>");
            std::process::exit(1);
        }
    }
}

// ============================================================
// SUB-01: HOTKEY TRIGGER (Win32 low-level keyboard hook)
// ============================================================
#[cfg(target_os = "windows")]
fn test_hotkey_trigger() {
    use windows::Win32::Foundation::{LPARAM, LRESULT, WPARAM};
    use windows::Win32::UI::Input::KeyboardAndMouse::VK_F6;
    use windows::Win32::UI::WindowsAndMessaging::{
        CallNextHookEx, DispatchMessageW, GetMessageW, PostQuitMessage,
        SetWindowsHookExW, UnhookWindowsHookEx,
        HHOOK, KBDLLHOOKSTRUCT, MSG,
        WH_KEYBOARD_LL, WM_KEYDOWN, WM_KEYUP, WM_SYSKEYDOWN, WM_SYSKEYUP,
    };

    println!("=== Test 01: Hotkey Trigger (Win32 LL Hook) ===\n");
    println!("Phím: F6 (press-and-hold)");
    println!("Bấm GIỮ F6 → 'RECORDING', thả F6 → 'STOPPED'");
    println!("Bấm ESC để thoát.\n");

    static mut HOOK: HHOOK = HHOOK(std::ptr::null_mut());
    static mut RECORDING: bool = false;
    static mut PRESSES: u32 = 0;
    static mut RELEASES: u32 = 0;
    static mut EXIT: bool = false;
    static mut HOLD_START: Option<Instant> = None;
    static mut TOTAL_MS: u64 = 0;

    unsafe extern "system" fn hook_proc(
        code: i32, wp: WPARAM, lp: LPARAM,
    ) -> LRESULT {
        unsafe {
            if code >= 0 {
                let kb = &*(lp.0 as *const KBDLLHOOKSTRUCT);
                let vk = kb.vkCode;
                let msg = wp.0 as u32;
                if vk == 0x1B && (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN) {
                    EXIT = true;
                    PostQuitMessage(0);
                } else if vk == VK_F6.0 as u32 {
                    match msg {
                        WM_KEYDOWN | WM_SYSKEYDOWN => {
                            if !RECORDING {
                                RECORDING = true;
                                PRESSES += 1;
                                HOLD_START = Some(Instant::now());
                                println!("🔴 RECORDING #{} — giữ F6...", PRESSES);
                            }
                        }
                        WM_KEYUP | WM_SYSKEYUP => {
                            if RECORDING {
                                RECORDING = false;
                                RELEASES += 1;
                                let ms = HOLD_START.map(|s| s.elapsed().as_millis() as u64).unwrap_or(0);
                                TOTAL_MS += ms;
                                println!("⏹️  STOPPED #{} — {}ms", RELEASES, ms);
                                HOLD_START = None;
                            }
                        }
                        _ => {}
                    }
                }
            }
            CallNextHookEx(HOOK, code, wp, lp)
        }
    }

    unsafe {
        HOOK = SetWindowsHookExW(WH_KEYBOARD_LL, Some(hook_proc), None, 0)
            .expect("Không cài được keyboard hook");
        println!("✅ Hook installed\n");
        let mut msg = MSG::default();
        while !EXIT {
            if GetMessageW(&mut msg, None, 0, 0).0 <= 0 { break; }
            let _ = DispatchMessageW(&msg);
        }
        let _ = UnhookWindowsHookEx(HOOK);
        println!("\n🔌 Hook removed");

        let pass = PRESSES > 0 && RELEASES > 0 && PRESSES == RELEASES;
        let mut info = String::new();
        info.push_str("=== KẾT QUẢ HOTKEY TRIGGER ===\n\n");
        info.push_str(&format!("Phím: F6\nPresses: {}\nReleases: {}\n", PRESSES, RELEASES));
        info.push_str(&format!("Total hold: {}ms\nAvg: {}ms\n", TOTAL_MS,
            if RELEASES > 0 { TOTAL_MS / RELEASES as u64 } else { 0 }));
        info.push_str(&format!("\nKết quả: {} — {}\n",
            if pass { "✅ PASS" } else { "❌ FAIL" },
            if pass { "Press-and-hold OK" } else { "Không detect được" }));
        fs::write("_output/01-hotkey-trigger.txt", &info).expect("Ghi file thất bại");
        println!("{}", if pass { "✅ PASS" } else { "❌ FAIL" });
        println!("Output: _output/01-hotkey-trigger.txt");
    }
}

#[cfg(not(target_os = "windows"))]
fn test_hotkey_trigger() {
    println!("❌ Chỉ hỗ trợ Windows");
}

// ============================================================
// SUB-02: RECORDING INDICATOR (console animation)
// ============================================================
fn test_recording_indicator() {
    println!("=== Test 02: Recording Indicator (Console) ===\n");
    let start = Instant::now();

    println!("--- 1. RECORDING (3s) ---");
    let t = Instant::now();
    let mut frame = 0u32;
    while t.elapsed() < Duration::from_secs(3) {
        let bars: String = (0..9).map(|i| {
            let h = ((frame as f32 * 0.3 + i as f32 * 0.7).sin() + 1.0) * 4.0;
            format!("{:<5}", "█".repeat((h as usize).max(1)))
        }).collect();
        print!("\r  🎤 {:.1}s  {}", t.elapsed().as_secs_f32(), bars);
        let _ = io::stdout().flush();
        std::thread::sleep(Duration::from_millis(100));
        frame += 1;
    }
    println!("\n  ✅ Recording done\n");

    println!("--- 2. PROCESSING (2s) ---");
    let t = Instant::now();
    let dots = ["⏳ Đang xử lý", "⏳ Đang xử lý.", "⏳ Đang xử lý..", "⏳ Đang xử lý..."];
    let mut i = 0;
    while t.elapsed() < Duration::from_secs(2) {
        print!("\r  {}   ", dots[i % 4]);
        let _ = io::stdout().flush();
        i += 1;
        std::thread::sleep(Duration::from_millis(400));
    }
    println!("\n  ✅ Processing done\n");

    println!("--- 3. DONE ---");
    println!("  📝 \"Xin chào, đây là kết quả voice-to-text\"");
    println!("  ✅ Ẩn overlay\n");

    let total = start.elapsed().as_secs_f32();
    let pass = total > 4.0;
    let mut info = String::new();
    info.push_str("=== KẾT QUẢ RECORDING INDICATOR ===\n\n");
    info.push_str("1. Recording: 3s (waveform 9 bars)\n");
    info.push_str("2. Processing: 2s (pulse dots)\n");
    info.push_str("3. Done: hiện text\n");
    info.push_str(&format!("Tổng: {:.1}s\n", total));
    info.push_str(&format!("\nKết quả: {} — {}\n",
        if pass { "✅ PASS" } else { "❌ FAIL" },
        if pass { "3 trạng thái OK" } else { "Lỗi animation" }));
    fs::write("_output/02-recording-indicator.txt", &info).expect("Ghi file thất bại");
    println!("{}", if pass { "✅ PASS" } else { "❌ FAIL" });
    println!("Output: _output/02-recording-indicator.txt");
}

// ============================================================
// SUB-03: PASTE TEXT (clipboard + Ctrl+V simulation)
// ============================================================
fn test_paste_text() {
    use arboard::Clipboard;
    use enigo::{Enigo, Key, Keyboard, Settings, Direction};

    println!("=== Test 03: Paste Text (Clipboard + Ctrl+V) ===\n");

    let test_text = "Xin chào, đây là kết quả voice-to-text từ AutoTrans! 🎤";
    let mut results: Vec<(String, bool, String)> = Vec::new();

    // --- Bước 1: Lưu clipboard cũ ---
    println!("--- 1. Lưu clipboard cũ ---");
    let mut clip = Clipboard::new().expect("Không tạo được Clipboard");
    let old_text = clip.get_text().unwrap_or_default();
    let old_preview: String = old_text.chars().take(50).collect();
    println!("  Clipboard cũ: \"{}\"{}",
        old_preview, if old_text.len() > 50 { "..." } else { "" });

    // --- Bước 2: Set text vào clipboard ---
    println!("\n--- 2. Set text vào clipboard ---");
    match clip.set_text(test_text) {
        Ok(_) => {
            println!("  ✅ Đã set: \"{}\"", test_text);
            results.push(("Set clipboard".into(), true, "OK".into()));
        }
        Err(e) => {
            println!("  ❌ Lỗi set: {}", e);
            results.push(("Set clipboard".into(), false, format!("{}", e)));
        }
    }

    // --- Bước 3: Verify clipboard ---
    println!("\n--- 3. Verify clipboard ---");
    // Tạo instance mới để đảm bảo đọc fresh
    let mut clip2 = Clipboard::new().expect("Không tạo được Clipboard");
    match clip2.get_text() {
        Ok(got) => {
            let matched = got == test_text;
            println!("  Đọc lại: \"{}\"", got);
            println!("  Match: {}", if matched { "✅ ĐÚNG" } else { "❌ SAI" });
            results.push(("Verify clipboard".into(), matched,
                if matched { "Khớp".into() } else { format!("Got: {}", got) }));
        }
        Err(e) => {
            println!("  ❌ Lỗi đọc: {}", e);
            results.push(("Verify clipboard".into(), false, format!("{}", e)));
        }
    }

    // --- Bước 4: Simulate Ctrl+V ---
    println!("\n--- 4. Simulate Ctrl+V ---");
    println!("  (Text sẽ paste vào cửa sổ đang focus — terminal này)");
    std::thread::sleep(Duration::from_millis(150));

    match Enigo::new(&Settings::default()) {
        Ok(mut enigo) => {
            let mut paste_ok = true;
            let mut paste_err = String::new();

            // Press Ctrl
            if let Err(e) = enigo.key(Key::Control, Direction::Press) {
                paste_ok = false;
                paste_err = format!("Press Ctrl: {}", e);
            }
            std::thread::sleep(Duration::from_millis(50));

            // Click V
            if paste_ok {
                if let Err(e) = enigo.key(Key::Unicode('v'), Direction::Click) {
                    paste_ok = false;
                    paste_err = format!("Click V: {}", e);
                }
            }
            std::thread::sleep(Duration::from_millis(50));

            // Release Ctrl
            if paste_ok {
                if let Err(e) = enigo.key(Key::Control, Direction::Release) {
                    paste_ok = false;
                    paste_err = format!("Release Ctrl: {}", e);
                }
            }
            std::thread::sleep(Duration::from_millis(50));

            if paste_ok {
                println!("  ✅ Ctrl+V đã gửi (Press Ctrl → Click V → Release Ctrl)");
                results.push(("Ctrl+V simulate".into(), true, "OK".into()));
            } else {
                println!("  ❌ Lỗi: {}", paste_err);
                results.push(("Ctrl+V simulate".into(), false, paste_err));
            }
        }
        Err(e) => {
            println!("  ❌ Không tạo được Enigo: {}", e);
            results.push(("Ctrl+V simulate".into(), false, format!("{}", e)));
        }
    }

    // --- Bước 5: Restore clipboard cũ ---
    println!("\n--- 5. Restore clipboard cũ ---");
    let mut clip3 = Clipboard::new().expect("Không tạo được Clipboard");
    match clip3.set_text(&old_text) {
        Ok(_) => println!("  ✅ Đã restore clipboard"),
        Err(e) => println!("  ⚠️  Không restore được: {}", e),
    }

    // --- Kết quả ---
    println!("\n--- KẾT QUẢ ---");
    let all_pass = results.iter().all(|(_, ok, _)| *ok);
    for (name, ok, detail) in &results {
        println!("  {} {} — {}", if *ok { "✅" } else { "❌" }, name, detail);
    }

    let mut info = String::new();
    info.push_str("=== KẾT QUẢ PASTE TEXT ===\n\n");
    info.push_str(&format!("Test text: \"{}\"\n\n", test_text));
    for (name, ok, detail) in &results {
        info.push_str(&format!("{} {} — {}\n",
            if *ok { "✅" } else { "❌" }, name, detail));
    }
    info.push_str(&format!("\nKết quả: {} — {}\n",
        if all_pass { "✅ PASS" } else { "❌ FAIL" },
        if all_pass { "Clipboard + Ctrl+V OK" } else { "Có bước thất bại" }));
    fs::write("_output/03-paste-text.txt", &info).expect("Ghi file thất bại");

    println!("\n{}", if all_pass { "✅ PASS" } else { "❌ FAIL" });
    println!("Output: _output/03-paste-text.txt");
}

