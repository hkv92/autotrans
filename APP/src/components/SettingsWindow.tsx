import { useEffect, useState, useRef, useCallback, type ReactNode } from "react";
import { enable, disable, isEnabled } from "@tauri-apps/plugin-autostart";
import { invoke } from "@tauri-apps/api/core";
import { getCurrentWindow, LogicalSize } from "@tauri-apps/api/window";
import {
  CheckCircle2,
  XCircle,
  Loader2,
  Languages,
  Mic,
  ArrowRight,
  PlugZap,
  Eye,
  EyeOff,
} from "lucide-react";
import { useSettings } from "@/contexts/SettingsContext";
import { TitleBar } from "./TitleBar";
import { HotkeyInput } from "./HotkeyInput";
import type { VoiceConfig, MicDevice, TranslationMode } from "@/types/settings";

const LANGUAGES = [
  { code: "vi", name: "Tiếng Việt" },
  { code: "en", name: "Tiếng Anh" },
  { code: "ja", name: "Tiếng Nhật" },
  { code: "ko", name: "Tiếng Hàn" },
  { code: "zh", name: "Tiếng Trung" },
  { code: "fr", name: "Tiếng Pháp" },
  { code: "de", name: "Tiếng Đức" },
  { code: "es", name: "Tiếng Tây Ban Nha" },
  { code: "ru", name: "Tiếng Nga" },
  { code: "th", name: "Tiếng Thái" },
];

// Ngôn ngữ cho Ghi âm (có thêm Auto)
const VOICE_LANGUAGES = [{ code: "auto", name: "Auto" }, ...LANGUAGES];

function LanguageSelect({
  value,
  onChange,
  options = LANGUAGES,
  disabled,
}: {
  value: string;
  onChange: (code: string) => void;
  options?: { code: string; name: string }[];
  disabled?: boolean;
}) {
  return (
    <select
      className="nb-input"
      value={value}
      disabled={disabled}
      onChange={(e) => onChange(e.target.value)}
    >
      {options.map((l) => (
        <option key={l.code} value={l.code}>
          {l.name}
        </option>
      ))}
    </select>
  );
}

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <>
      <label className="text-[12px] font-semibold text-gray-600 whitespace-nowrap">{label}</label>
      <div className="min-w-0">{children}</div>
    </>
  );
}

function Group({
  icon,
  title,
  children,
  className = "",
}: {
  icon: ReactNode;
  title: string;
  children: ReactNode;
  className?: string;
}) {
  return (
    <section className={`neu-out p-2.5 flex flex-col gap-2 min-w-0 ${className}`}>
      <div className="flex items-center gap-1.5 text-[13px] font-bold text-blue-700">
        {icon}
        {title}
      </div>
      <div className="grid flex-1 grid-cols-[84px_1fr] gap-x-2 gap-y-1.5 items-center content-between">
        {children}
      </div>
    </section>
  );
}

export function SettingsWindow() {
  const { settings, isLoading, updateSettings } = useSettings();
  const autostartSynced = useRef(false);
  const rootRef = useRef<HTMLDivElement>(null);

  const [micDevices, setMicDevices] = useState<MicDevice[]>([]);
  const [loadingMics, setLoadingMics] = useState(false);

  const [testingApiKey, setTestingApiKey] = useState(false);
  const [apiKeyStatus, setApiKeyStatus] = useState<"idle" | "success" | "error">("idle");
  const [apiKeyError, setApiKeyError] = useState("");
  const [showApiKey, setShowApiKey] = useState(false);

  const loadMicDevices = useCallback(async () => {
    if (loadingMics) return;
    setLoadingMics(true);
    try {
      setMicDevices(await invoke<MicDevice[]>("get_mic_devices"));
    } catch (error) {
      console.error("Failed to load mic devices:", error);
    } finally {
      setLoadingMics(false);
    }
  }, [loadingMics]);

  useEffect(() => {
    if (micDevices.length === 0) loadMicDevices();
  }, [micDevices.length, loadMicDevices]);

  const updateVoiceConfig = (updates: Partial<VoiceConfig>) => {
    const currentVoice = settings?.voice || {
      soniox_api_key: "",
      selected_mic: null,
      language: "vi",
      translation_enabled: true,
      translation_mode: "one_way" as TranslationMode,
      target_language: "en",
    };
    updateSettings({ voice: { ...currentVoice, ...updates } });

    if ("soniox_api_key" in updates) {
      setApiKeyStatus("idle");
      setApiKeyError("");
    }
  };

  const testApiKey = async () => {
    const apiKey = settings?.voice?.soniox_api_key?.trim();
    if (!apiKey) {
      setApiKeyStatus("error");
      setApiKeyError("Vui lòng nhập API key");
      return;
    }

    setTestingApiKey(true);
    setApiKeyStatus("idle");
    setApiKeyError("");

    try {
      await invoke("test_soniox_api_key", { apiKey });
      setApiKeyStatus("success");
    } catch (error) {
      setApiKeyStatus("error");
      setApiKeyError(String(error) || "Không thể kết nối");
      console.error("API key test failed:", error);
    } finally {
      setTestingApiKey(false);
    }
  };

  // Đồng bộ autostart một lần khi mở: registry phải khớp với cài đặt
  useEffect(() => {
    if (!settings || autostartSynced.current) return;
    autostartSynced.current = true;

    (async () => {
      try {
        const registryEnabled = await isEnabled();
        if (settings.autostart && !registryEnabled) await enable();
        else if (!settings.autostart && registryEnabled) await disable();
      } catch (error) {
        console.error("Failed to sync autostart state:", error);
      }
    })();
  }, [settings]);

  // Cửa sổ luôn vừa với nội dung: đo chiều cao root rồi đặt lại kích thước cửa sổ
  const ready = !isLoading && !!settings;
  useEffect(() => {
    const el = rootRef.current;
    if (!ready || !el) return;
    const win = getCurrentWindow();
    const fit = () => {
      const height = Math.ceil(el.getBoundingClientRect().height);
      win.setSize(new LogicalSize(window.innerWidth, height)).catch((error) => {
        console.error("Failed to fit window to content:", error);
      });
    };
    fit();
    const observer = new ResizeObserver(fit);
    observer.observe(el);
    return () => observer.disconnect();
  }, [ready]);

  if (isLoading || !settings) {
    return (
      <div className="h-screen flex items-center justify-center text-gray-500 text-[13px]">
        {isLoading ? "Đang tải cài đặt..." : "Không tải được cài đặt"}
      </div>
    );
  }

  const voice = settings.voice;
  const translationOn = voice?.translation_enabled ?? true;

  const maskApiKey = (key: string) => {
    if (!key || key.length < 8) return key;
    return `${key.slice(0, 4)}•••${key.slice(-4)}`;
  };

  const toggleAutostart = async (enabled: boolean) => {
    try {
      if (enabled) await enable();
      else await disable();
      updateSettings({ autostart: enabled });
    } catch (error) {
      console.error("Failed to update autostart:", error);
    }
  };

  return (
    <div ref={rootRef} className="flex flex-col">
      <TitleBar title="AutoTrans" />

      <main className="px-3 pb-3 grid grid-cols-2 gap-3">
          <Group icon={<Languages size={15} />} title="Dịch">
            <Row label="Ngôn ngữ">
              <div className="flex items-center gap-1.5">
                <LanguageSelect
                  value={settings.primaryLanguage}
                  onChange={(v) => updateSettings({ primaryLanguage: v })}
                />
                <ArrowRight size={13} className="shrink-0 text-gray-500" />
                <LanguageSelect
                  value={settings.secondaryLanguage}
                  onChange={(v) => updateSettings({ secondaryLanguage: v })}
                />
              </div>
            </Row>
            <Row label="Tự đóng (s)">
              <input
                type="number"
                min={0}
                max={300}
                className="nb-input"
                value={settings.autoCloseSeconds}
                onFocus={(e) => e.target.select()}
                onChange={(e) =>
                  updateSettings({
                    autoCloseSeconds: Math.max(0, Math.min(300, parseInt(e.target.value) || 0)),
                  })
                }
              />
            </Row>
            <Row label="Phím dịch">
              <HotkeyInput bindingId="translate" />
            </Row>
            <Row label="Thay thế">
              <HotkeyInput bindingId="replace" />
            </Row>
            <Row label="Phím ghi âm">
              <HotkeyInput bindingId="transcribe" />
            </Row>
            <Row label="Khởi động">
              <label className="flex items-center gap-2 text-[12px] font-semibold text-gray-600 cursor-pointer">
                <input
                  type="checkbox"
                  className="neu-switch"
                  checked={settings.autostart}
                  onChange={(e) => void toggleAutostart(e.target.checked)}
                />
                Cùng Windows
              </label>
            </Row>
          </Group>

        <Group icon={<Mic size={15} />} title="Ghi âm">
            <Row label="API Soniox">
              <div className="flex items-center gap-1.5">
                <input
                  type="text"
                  className="nb-input"
                  placeholder="API key..."
                  value={showApiKey ? (voice?.soniox_api_key || "") : maskApiKey(voice?.soniox_api_key || "")}
                  onChange={(e) => updateVoiceConfig({ soniox_api_key: e.target.value })}
                  onFocus={() => setShowApiKey(true)}
                  onBlur={() => setShowApiKey(false)}
                />
                <button
                  className="neu-icon"
                  title={showApiKey ? "Ẩn API key" : "Hiện API key"}
                  onMouseDown={(e) => e.preventDefault()}
                  onClick={() => setShowApiKey(!showApiKey)}
                >
                  {showApiKey ? <EyeOff size={13} /> : <Eye size={13} />}
                </button>
                <button
                  className="neu-icon"
                  title="Kiểm tra kết nối"
                  onClick={testApiKey}
                  disabled={testingApiKey || !voice?.soniox_api_key?.trim()}
                >
                  {testingApiKey ? (
                    <Loader2 size={13} className="animate-spin" />
                  ) : apiKeyStatus === "success" ? (
                    <CheckCircle2 size={13} className="text-emerald-600" />
                  ) : apiKeyStatus === "error" ? (
                    <XCircle size={13} className="text-red-600" />
                  ) : (
                    <PlugZap size={13} />
                  )}
                </button>
              </div>
              {apiKeyStatus === "error" && apiKeyError && (
                <div className="mt-0.5 text-[11px] leading-tight text-red-600">{apiKeyError}</div>
              )}
            </Row>
            <Row label="Micro">
              <select
                className="nb-input"
                value={voice?.selected_mic || "_default_"}
                onChange={(e) =>
                  updateVoiceConfig({ selected_mic: e.target.value === "_default_" ? null : e.target.value })
                }
              >
                <option value="_default_">{loadingMics ? "..." : "Mặc định"}</option>
                {micDevices.map((m) => (
                  <option key={m.name} value={m.name}>
                    {m.name}
                  </option>
                ))}
              </select>
            </Row>
            <Row label="Nói bằng">
              <LanguageSelect
                value={voice?.language || "vi"}
                onChange={(v) => updateVoiceConfig({ language: v })}
                options={VOICE_LANGUAGES}
              />
            </Row>
            <Row label="Dịch sang">
              <div className="flex items-center gap-2">
                <input
                  type="checkbox"
                  className="neu-switch"
                  checked={translationOn}
                  onChange={(e) => updateVoiceConfig({ translation_enabled: e.target.checked })}
                />
                <LanguageSelect
                  value={voice?.target_language || "en"}
                  onChange={(v) => updateVoiceConfig({ target_language: v })}
                  disabled={!translationOn}
                />
              </div>
            </Row>
            <Row label="Cách ghi">
              <div className="flex items-center gap-2">
                <input
                  type="checkbox"
                  className="neu-switch"
                  checked={voice?.push_to_talk ?? false}
                  onChange={(e) => updateVoiceConfig({ push_to_talk: e.target.checked })}
                />
                <span className="text-[12px] font-semibold text-gray-600">Nhấn giữ để nói</span>
              </div>
            </Row>
            <Row label="Cách đáy (px)">
              <input
                type="number"
                min={0}
                max={500}
                className="nb-input"
                value={settings.voiceOverlayBottomOffset ?? 50}
                onChange={(e) => {
                  const n = parseInt(e.target.value);
                  updateSettings({ voiceOverlayBottomOffset: Number.isNaN(n) ? 50 : Math.max(0, Math.min(500, n)) });
                }}
              />
            </Row>
        </Group>
      </main>
    </div>
  );
}
