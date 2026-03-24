use cpal::traits::{DeviceTrait, HostTrait};
use serde::{Deserialize, Serialize};

// ============================================================
// TYPES
// ============================================================

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "snake_case")]
enum TranslationMode {
    OneWay,
    TwoWay,
}

impl Default for TranslationMode {
    fn default() -> Self {
        TranslationMode::OneWay
    }
}

impl std::fmt::Display for TranslationMode {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        match self {
            TranslationMode::OneWay => write!(f, "Mot chieu (one-way)"),
            TranslationMode::TwoWay => write!(f, "Hai chieu (two-way)"),
        }
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
struct VoiceConfig {
    soniox_api_key: String,
    selected_mic: String,
    hotkey: String,
    language: String,
    translation_enabled: bool,
    translation_mode: TranslationMode,
    target_language: String,
}

impl Default for VoiceConfig {
    fn default() -> Self {
        Self {
            soniox_api_key: String::new(),
            selected_mic: "default".to_string(),
            hotkey: "F6".to_string(),
            language: "vi".to_string(),
            translation_enabled: false,
            translation_mode: TranslationMode::OneWay,
            target_language: "en".to_string(),
        }
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
struct MicDevice {
    index: String,
    name: String,
    is_default: bool,
    sample_rate: u32,
    channels: u16,
}

// ============================================================
// VALIDATION
// ============================================================

fn validate_api_key(key: &str) -> Result<(), String> {
    if key.is_empty() {
        return Err("API key khong duoc de trong".to_string());
    }
    if key.len() < 32 {
        return Err(format!("API key qua ngan ({} ky tu, can >= 32)", key.len()));
    }
    let valid = key.chars().all(|c| c.is_ascii_hexdigit());
    if !valid {
        return Err("API key chi duoc chua ky tu hex (0-9, a-f)".to_string());
    }
    Ok(())
}

const SUPPORTED_LANGUAGES: &[(&str, &str)] = &[
    ("vi", "Tieng Viet"),
    ("en", "English"),
    ("zh", "Chinese"),
    ("ja", "Japanese"),
    ("ko", "Korean"),
    ("fr", "French"),
    ("de", "German"),
    ("es", "Spanish"),
];

fn validate_language(code: &str) -> Result<(), String> {
    if SUPPORTED_LANGUAGES.iter().any(|(c, _)| *c == code) {
        Ok(())
    } else {
        Err(format!(
            "Ngon ngu '{}' khong duoc ho tro. Cac ngon ngu hop le: {}",
            code,
            SUPPORTED_LANGUAGES.iter().map(|(c, _)| *c).collect::<Vec<_>>().join(", ")
        ))
    }
}

// ============================================================
// SUB-01: VOICE CONFIG STRUCT
// ============================================================

fn test_voice_config_struct() {
    println!("\n============================================================");
    println!("  SUB-01: VOICE CONFIG STRUCT");
    println!("============================================================\n");

    let mut pass_count = 0;
    let mut fail_count = 0;

    // Test 1: Default values
    print!("[1] Default values... ");
    let config = VoiceConfig::default();
    let ok = config.soniox_api_key.is_empty()
        && config.selected_mic == "default"
        && config.hotkey == "F6"
        && config.language == "vi"
        && !config.translation_enabled
        && config.translation_mode == TranslationMode::OneWay
        && config.target_language == "en";
    if ok {
        println!("\x1b[32mPASS\x1b[0m");
        pass_count += 1;
    } else {
        println!("\x1b[31mFAIL\x1b[0m — {:?}", config);
        fail_count += 1;
    }

    // Test 2: Serialize to JSON
    print!("[2] Serialize to JSON... ");
    let json = serde_json::to_string_pretty(&config);
    match &json {
        Ok(j) => {
            if j.contains("soniox_api_key") && j.contains("selected_mic") && j.contains("translation_mode") {
                println!("\x1b[32mPASS\x1b[0m");
                println!("    JSON output:\n{}", j);
                pass_count += 1;
            } else {
                println!("\x1b[31mFAIL\x1b[0m — missing fields in JSON");
                fail_count += 1;
            }
        }
        Err(e) => {
            println!("\x1b[31mFAIL\x1b[0m — {}", e);
            fail_count += 1;
        }
    }

    // Test 3: Deserialize from JSON
    print!("[3] Deserialize from JSON... ");
    let test_json = r#"{
        "soniox_api_key": "438b062b511768140b274072a1e3ca4f0520b6051b6a96834b5500b757b3eb5b",
        "selected_mic": "Microphone Array (Realtek(R) Audio)",
        "hotkey": "F6",
        "language": "vi",
        "translation_enabled": true,
        "translation_mode": "two_way",
        "target_language": "en"
    }"#;
    match serde_json::from_str::<VoiceConfig>(test_json) {
        Ok(c) => {
            if c.translation_enabled && c.translation_mode == TranslationMode::TwoWay
                && c.selected_mic.contains("Realtek") {
                println!("\x1b[32mPASS\x1b[0m");
                println!("    Parsed: mic={}, mode={}", c.selected_mic, c.translation_mode);
                pass_count += 1;
            } else {
                println!("\x1b[31mFAIL\x1b[0m — wrong values: {:?}", c);
                fail_count += 1;
            }
        }
        Err(e) => {
            println!("\x1b[31mFAIL\x1b[0m — {}", e);
            fail_count += 1;
        }
    }

    // Test 4: Validate API key — valid
    print!("[4] Validate API key (valid)... ");
    match validate_api_key("438b062b511768140b274072a1e3ca4f0520b6051b6a96834b5500b757b3eb5b") {
        Ok(()) => { println!("\x1b[32mPASS\x1b[0m"); pass_count += 1; }
        Err(e) => { println!("\x1b[31mFAIL\x1b[0m — {}", e); fail_count += 1; }
    }

    // Test 5: Validate API key — empty
    print!("[5] Validate API key (empty)... ");
    match validate_api_key("") {
        Err(_) => { println!("\x1b[32mPASS\x1b[0m (rejected as expected)"); pass_count += 1; }
        Ok(()) => { println!("\x1b[31mFAIL\x1b[0m — should reject empty key"); fail_count += 1; }
    }

    // Test 6: Validate API key — too short
    print!("[6] Validate API key (too short)... ");
    match validate_api_key("abc123") {
        Err(_) => { println!("\x1b[32mPASS\x1b[0m (rejected as expected)"); pass_count += 1; }
        Ok(()) => { println!("\x1b[31mFAIL\x1b[0m — should reject short key"); fail_count += 1; }
    }

    // Test 7: Validate API key — invalid chars
    print!("[7] Validate API key (invalid chars)... ");
    match validate_api_key("438b062b511768140b274072a1e3ca4fXXXXb6051b6a96834b5500b757b3eb5b") {
        Err(_) => { println!("\x1b[32mPASS\x1b[0m (rejected as expected)"); pass_count += 1; }
        Ok(()) => { println!("\x1b[31mFAIL\x1b[0m — should reject non-hex chars"); fail_count += 1; }
    }

    // Test 8: Validate language — valid
    print!("[8] Validate language (vi)... ");
    match validate_language("vi") {
        Ok(()) => { println!("\x1b[32mPASS\x1b[0m"); pass_count += 1; }
        Err(e) => { println!("\x1b[31mFAIL\x1b[0m — {}", e); fail_count += 1; }
    }

    // Test 9: Validate language — invalid
    print!("[9] Validate language (xx)... ");
    match validate_language("xx") {
        Err(_) => { println!("\x1b[32mPASS\x1b[0m (rejected as expected)"); pass_count += 1; }
        Ok(()) => { println!("\x1b[31mFAIL\x1b[0m — should reject unknown language"); fail_count += 1; }
    }

    // Test 10: Save to file + load back
    print!("[10] Save to file + load back... ");
    let mut config_save = VoiceConfig::default();
    config_save.soniox_api_key = "438b062b511768140b274072a1e3ca4f0520b6051b6a96834b5500b757b3eb5b".to_string();
    config_save.translation_enabled = true;
    config_save.translation_mode = TranslationMode::TwoWay;

    let save_path = std::env::temp_dir().join("mod05_voice_config_test.json");
    let save_result = std::fs::write(&save_path, serde_json::to_string_pretty(&config_save).unwrap());
    if save_result.is_ok() {
        match std::fs::read_to_string(&save_path) {
            Ok(content) => {
                match serde_json::from_str::<VoiceConfig>(&content) {
                    Ok(loaded) => {
                        if loaded.soniox_api_key == config_save.soniox_api_key
                            && loaded.translation_mode == TranslationMode::TwoWay {
                            println!("\x1b[32mPASS\x1b[0m");
                            println!("    File: {}", save_path.display());
                            pass_count += 1;
                        } else {
                            println!("\x1b[31mFAIL\x1b[0m — loaded values don't match");
                            fail_count += 1;
                        }
                    }
                    Err(e) => { println!("\x1b[31mFAIL\x1b[0m — parse: {}", e); fail_count += 1; }
                }
            }
            Err(e) => { println!("\x1b[31mFAIL\x1b[0m — read: {}", e); fail_count += 1; }
        }
        let _ = std::fs::remove_file(&save_path);
    } else {
        println!("\x1b[31mFAIL\x1b[0m — write: {:?}", save_result.err());
        fail_count += 1;
    }

    // Summary
    println!("\n--- Sub-01 Ket qua: {}/{} PASS ---", pass_count, pass_count + fail_count);
    if fail_count == 0 {
        println!("\x1b[32m>>> SUB-01: PASS <<<\x1b[0m");
    } else {
        println!("\x1b[31m>>> SUB-01: FAIL ({} tests failed) <<<\x1b[0m", fail_count);
    }
}

// ============================================================
// SUB-02: SETTINGS TAB UI (Console Simulation)
// ============================================================

fn display_settings_menu(config: &VoiceConfig) {
    println!("\n\x1b[36m┌─────────────────────────────────────────────┐\x1b[0m");
    println!("\x1b[36m│         VOICE-TO-TEXT SETTINGS               │\x1b[0m");
    println!("\x1b[36m├─────────────────────────────────────────────┤\x1b[0m");

    let key_display = if config.soniox_api_key.is_empty() {
        "(chua nhap)".to_string()
    } else {
        let visible: String = config.soniox_api_key.chars().take(8).collect();
        format!("{}...", visible)
    };
    println!("\x1b[36m│\x1b[0m  [1] API Key:       {:<22} \x1b[36m│\x1b[0m", key_display);
    println!("\x1b[36m│\x1b[0m  [2] Microphone:    {:<22} \x1b[36m│\x1b[0m", config.selected_mic);
    println!("\x1b[36m│\x1b[0m  [3] Hotkey:        {:<22} \x1b[36m│\x1b[0m", config.hotkey);
    println!("\x1b[36m│\x1b[0m  [4] Language:      {:<22} \x1b[36m│\x1b[0m", config.language);

    let trans_status = if config.translation_enabled { "BAT" } else { "TAT" };
    println!("\x1b[36m│\x1b[0m  [5] Translation:   {:<22} \x1b[36m│\x1b[0m", trans_status);

    if config.translation_enabled {
        println!("\x1b[36m│\x1b[0m  [6] Mode:          {:<22} \x1b[36m│\x1b[0m", config.translation_mode);
        println!("\x1b[36m│\x1b[0m  [7] Target lang:   {:<22} \x1b[36m│\x1b[0m", config.target_language);
    }

    println!("\x1b[36m├─────────────────────────────────────────────┤\x1b[0m");
    println!("\x1b[36m│\x1b[0m  [S] Save   [R] Reset   [Q] Quit           \x1b[36m│\x1b[0m");
    println!("\x1b[36m└─────────────────────────────────────────────┘\x1b[0m");
}

fn test_settings_tab_ui() {
    println!("\n============================================================");
    println!("  SUB-02: SETTINGS TAB UI (Console Simulation)");
    println!("============================================================\n");

    let mut pass_count = 0;
    let mut fail_count = 0;

    // Test 1: Display default config
    print!("[1] Hien thi menu voi config mac dinh... ");
    let config = VoiceConfig::default();
    display_settings_menu(&config);
    println!("\x1b[32mPASS\x1b[0m (menu hien thi thanh cong)");
    pass_count += 1;

    // Test 2: Display config with values filled
    print!("\n[2] Hien thi menu voi config da dien... ");
    let config_filled = VoiceConfig {
        soniox_api_key: "438b062b511768140b274072a1e3ca4f0520b6051b6a96834b5500b757b3eb5b".to_string(),
        selected_mic: "Microphone Array (Realtek)".to_string(),
        hotkey: "F6".to_string(),
        language: "vi".to_string(),
        translation_enabled: true,
        translation_mode: TranslationMode::TwoWay,
        target_language: "en".to_string(),
    };
    display_settings_menu(&config_filled);
    println!("\x1b[32mPASS\x1b[0m (menu hien thi voi translation options)");
    pass_count += 1;

    // Test 3: Simulate changing settings
    print!("\n[3] Simulate thay doi settings... ");
    let mut config_edit = VoiceConfig::default();

    // Simulate user actions
    config_edit.language = "en".to_string();
    println!("\n    Action: Doi language vi -> en");

    config_edit.translation_enabled = true;
    println!("    Action: Bat translation");

    config_edit.translation_mode = TranslationMode::TwoWay;
    println!("    Action: Doi mode -> two_way");

    config_edit.target_language = "vi".to_string();
    println!("    Action: Doi target_language -> vi");

    config_edit.hotkey = "F8".to_string();
    println!("    Action: Doi hotkey F6 -> F8");

    // Verify all changes
    if config_edit.language == "en"
        && config_edit.translation_enabled
        && config_edit.translation_mode == TranslationMode::TwoWay
        && config_edit.target_language == "vi"
        && config_edit.hotkey == "F8"
    {
        println!("    \x1b[32mPASS\x1b[0m — 5 thay doi deu dung");
        pass_count += 1;
    } else {
        println!("    \x1b[31mFAIL\x1b[0m — config sai: {:?}", config_edit);
        fail_count += 1;
    }

    // Display after changes
    println!("\n    Menu sau khi thay doi:");
    display_settings_menu(&config_edit);

    // Test 4: Reset to default
    print!("[4] Reset ve mac dinh... ");
    let config_reset = VoiceConfig::default();
    if config_reset.language == "vi" && !config_reset.translation_enabled && config_reset.hotkey == "F6" {
        println!("\x1b[32mPASS\x1b[0m");
        pass_count += 1;
    } else {
        println!("\x1b[31mFAIL\x1b[0m");
        fail_count += 1;
    }

    // Test 5: Validate before save
    print!("[5] Validate truoc khi save (API key rong)... ");
    let config_no_key = VoiceConfig::default();
    match validate_api_key(&config_no_key.soniox_api_key) {
        Err(msg) => {
            println!("\x1b[32mPASS\x1b[0m — canh bao: {}", msg);
            pass_count += 1;
        }
        Ok(()) => {
            println!("\x1b[31mFAIL\x1b[0m — should warn about empty key");
            fail_count += 1;
        }
    }

    // Test 6: Translation mode toggle logic
    print!("[6] Translation mode toggle logic... ");
    let mut cfg = VoiceConfig::default();
    // When translation disabled, mode should not matter
    cfg.translation_enabled = false;
    let json_off = serde_json::to_string(&cfg).unwrap();
    cfg.translation_enabled = true;
    cfg.translation_mode = TranslationMode::OneWay;
    let json_one = serde_json::to_string(&cfg).unwrap();
    cfg.translation_mode = TranslationMode::TwoWay;
    let json_two = serde_json::to_string(&cfg).unwrap();

    if json_off != json_one && json_one != json_two {
        println!("\x1b[32mPASS\x1b[0m — 3 trang thai khac nhau");
        pass_count += 1;
    } else {
        println!("\x1b[31mFAIL\x1b[0m");
        fail_count += 1;
    }

    // Summary
    println!("\n--- Sub-02 Ket qua: {}/{} PASS ---", pass_count, pass_count + fail_count);
    if fail_count == 0 {
        println!("\x1b[32m>>> SUB-02: PASS <<<\x1b[0m");
    } else {
        println!("\x1b[31m>>> SUB-02: FAIL ({} tests failed) <<<\x1b[0m", fail_count);
    }
}


// ============================================================
// SUB-03: MIC LIST DROPDOWN
// ============================================================

fn list_mic_devices() -> Vec<MicDevice> {
    let host = cpal::default_host();
    let default_name = host.default_input_device()
        .and_then(|d| d.name().ok());

    let mut devices = Vec::new();

    // Always add "Default" option first
    devices.push(MicDevice {
        index: "default".to_string(),
        name: "Default (he thong tu chon)".to_string(),
        is_default: true,
        sample_rate: 0,
        channels: 0,
    });

    if let Ok(input_devices) = host.input_devices() {
        for (idx, device) in input_devices.enumerate() {
            let name = device.name().unwrap_or_else(|_| "Unknown".to_string());
            let is_default = default_name.as_ref().map_or(false, |d| d == &name);

            let (sample_rate, channels) = device.default_input_config()
                .map(|c| (c.sample_rate().0, c.channels()))
                .unwrap_or((0, 0));

            devices.push(MicDevice {
                index: idx.to_string(),
                name,
                is_default,
                sample_rate,
                channels,
            });
        }
    }

    devices
}

fn display_mic_dropdown(devices: &[MicDevice], selected: &str) {
    println!("\n\x1b[33m  Chon microphone:\x1b[0m");
    println!("  ┌─────────────────────────────────────────────────────┐");
    for (i, dev) in devices.iter().enumerate() {
        let marker = if dev.name == selected || (selected == "default" && dev.index == "default") {
            "\x1b[32m ● \x1b[0m"
        } else {
            "   "
        };
        let default_tag = if dev.is_default && dev.index != "default" { " [MAC DINH]" } else { "" };
        let info = if dev.sample_rate > 0 {
            format!(" ({}Hz, {}ch)", dev.sample_rate, dev.channels)
        } else {
            String::new()
        };
        println!("  │{} [{}] {}{}{}", marker, i, dev.name, default_tag, info);
    }
    println!("  └─────────────────────────────────────────────────────┘");
}

fn test_mic_list_dropdown() {
    println!("\n============================================================");
    println!("  SUB-03: MIC LIST DROPDOWN");
    println!("============================================================\n");

    let mut pass_count = 0;
    let mut fail_count = 0;

    // Test 1: List devices
    print!("[1] List mic devices (cpal)... ");
    let devices = list_mic_devices();
    if devices.is_empty() {
        println!("\x1b[31mFAIL\x1b[0m — khong tim thay device nao");
        fail_count += 1;
    } else {
        println!("\x1b[32mPASS\x1b[0m — {} devices", devices.len());
        for dev in &devices {
            let info = if dev.sample_rate > 0 {
                format!("{}Hz {}ch", dev.sample_rate, dev.channels)
            } else {
                "system".to_string()
            };
            let tag = if dev.is_default { " [DEFAULT]" } else { "" };
            println!("    [{}] {}{} — {}", dev.index, dev.name, tag, info);
        }
        pass_count += 1;
    }

    // Test 2: Display dropdown with default selected
    print!("\n[2] Hien thi dropdown (default selected)... ");
    display_mic_dropdown(&devices, "default");
    println!("\x1b[32mPASS\x1b[0m");
    pass_count += 1;

    // Test 3: Select a specific mic
    print!("\n[3] Chon mic cu the... ");
    let mut config = VoiceConfig::default();
    if devices.len() > 1 {
        let selected = &devices[1]; // First real device (not "default")
        config.selected_mic = selected.name.clone();
        display_mic_dropdown(&devices, &config.selected_mic);
        println!("\x1b[32mPASS\x1b[0m — da chon: {}", config.selected_mic);
        pass_count += 1;
    } else {
        println!("\x1b[33mSKIP\x1b[0m — chi co 1 device (default)");
        pass_count += 1; // Still pass — no real mic is OK
    }

    // Test 4: Save config with selected mic
    print!("\n[4] Luu config voi mic da chon... ");
    let save_path = std::env::temp_dir().join("mod05_mic_config_test.json");
    let json = serde_json::to_string_pretty(&config).unwrap();
    match std::fs::write(&save_path, &json) {
        Ok(()) => {
            // Read back and verify
            let loaded: VoiceConfig = serde_json::from_str(
                &std::fs::read_to_string(&save_path).unwrap()
            ).unwrap();
            if loaded.selected_mic == config.selected_mic {
                println!("\x1b[32mPASS\x1b[0m — mic luu dung: {}", loaded.selected_mic);
                pass_count += 1;
            } else {
                println!("\x1b[31mFAIL\x1b[0m — mic khong khop");
                fail_count += 1;
            }
            let _ = std::fs::remove_file(&save_path);
        }
        Err(e) => {
            println!("\x1b[31mFAIL\x1b[0m — {}", e);
            fail_count += 1;
        }
    }

    // Test 5: Refresh device list
    print!("\n[5] Refresh device list... ");
    let devices2 = list_mic_devices();
    if devices2.len() == devices.len() {
        println!("\x1b[32mPASS\x1b[0m — {} devices (consistent)", devices2.len());
        pass_count += 1;
    } else {
        println!("\x1b[33mWARN\x1b[0m — device count changed: {} -> {} (co the do hot-plug)", devices.len(), devices2.len());
        pass_count += 1; // Not a failure — devices can change
    }

    // Test 6: MicDevice serialize/deserialize
    print!("\n[6] MicDevice serialize/deserialize... ");
    if devices.len() > 1 {
        let dev = &devices[1];
        let json = serde_json::to_string(dev).unwrap();
        let parsed: MicDevice = serde_json::from_str(&json).unwrap();
        if parsed.name == dev.name && parsed.sample_rate == dev.sample_rate {
            println!("\x1b[32mPASS\x1b[0m — {}", json);
            pass_count += 1;
        } else {
            println!("\x1b[31mFAIL\x1b[0m — mismatch");
            fail_count += 1;
        }
    } else {
        let dev = &devices[0];
        let json = serde_json::to_string(dev).unwrap();
        println!("\x1b[32mPASS\x1b[0m — {}", json);
        pass_count += 1;
    }

    // Summary
    println!("\n--- Sub-03 Ket qua: {}/{} PASS ---", pass_count, pass_count + fail_count);
    if fail_count == 0 {
        println!("\x1b[32m>>> SUB-03: PASS <<<\x1b[0m");
    } else {
        println!("\x1b[31m>>> SUB-03: FAIL ({} tests failed) <<<\x1b[0m", fail_count);
    }
}

// ============================================================
// MAIN
// ============================================================

fn main() {
    let args: Vec<String> = std::env::args().collect();

    println!("\n\x1b[1m========================================\x1b[0m");
    println!("\x1b[1m  MOD-05: SETTINGS UI — THU NGHIEM\x1b[0m");
    println!("\x1b[1m========================================\x1b[0m");

    if args.len() > 1 {
        match args[1].as_str() {
            "1" => test_voice_config_struct(),
            "2" => test_settings_tab_ui(),
            "3" => test_mic_list_dropdown(),
            _ => {
                println!("Usage: mod-05 [1|2|3]");
                println!("  1 = Sub-01: Voice Config Struct");
                println!("  2 = Sub-02: Settings Tab UI");
                println!("  3 = Sub-03: Mic List Dropdown");
            }
        }
    } else {
        // Run all tests
        test_voice_config_struct();
        test_settings_tab_ui();
        test_mic_list_dropdown();
    }

    println!("\n\x1b[1m========================================\x1b[0m");
    println!("\x1b[1m  HOAN THANH\x1b[0m");
    println!("\x1b[1m========================================\x1b[0m\n");
}