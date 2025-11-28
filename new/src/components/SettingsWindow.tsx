import { useEffect, useState, useRef } from "react";
import { invoke } from "@tauri-apps/api/core";
import { useSettings } from "@/hooks/useSettings";
import { useLicense } from "@/hooks/useLicense";
import { TitleBar } from "./TitleBar";
import { Label } from "./ui/label";
import { Input } from "./ui/input";
import { Checkbox } from "./ui/checkbox";
import { HotkeyInput } from "./HotkeyInput";
import { HotkeyInputWin32 } from "./HotkeyInputWin32";
import { TrialStatusDialog } from "./TrialStatusDialog";
import { ActivationDialog } from "./ActivationDialog";
import { ProInfoDialog } from "./ProInfoDialog";
import { POPUP } from "@/lib/constants";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "./ui/select";
import type { LicenseState } from "@/types/license";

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

export function SettingsWindow() {
  const { settings, loading, loadSettings, updateSettings } = useSettings();
  const { getLicenseState } = useLicense();
  const [trialDialogOpen, setTrialDialogOpen] = useState(false);
  const [activationDialogOpen, setActivationDialogOpen] = useState(false);
  const [proInfoDialogOpen, setProInfoDialogOpen] = useState(false);
  const autostartSynced = useRef(false);

  useEffect(() => {
    loadSettings();
    loadLicenseState();
  }, [loadSettings]);

  const loadLicenseState = async () => {
    await getLicenseState();
  };

  // Sync autostart state ONCE on mount - enable if settings says true but registry is false
  useEffect(() => {
    const syncAutostartState = async () => {
      if (!settings || autostartSynced.current) return;
      autostartSynced.current = true;
      
      try {
        const registryEnabled = await invoke<boolean>("is_autostart_enabled");
        const settingsEnabled = settings.autostart;
        
        console.log("🔄 Syncing autostart: settings=", settingsEnabled, "registry=", registryEnabled);
        
        // If mismatch, sync registry to match settings
        if (settingsEnabled && !registryEnabled) {
          console.log("✅ Settings autostart=true but registry=false, enabling...");
          await invoke("enable_autostart");
        } else if (!settingsEnabled && registryEnabled) {
          console.log("❌ Settings autostart=false but registry=true, disabling...");
          await invoke("disable_autostart");
        } else {
          console.log("✓ Autostart already in sync");
        }
      } catch (error) {
        console.error("Failed to sync autostart state:", error);
      }
    };
    
    if (settings) {
      syncAutostartState();
    }
  }, [settings]);

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-background">
        <p>Loading settings...</p>
      </div>
    );
  }

  if (!settings) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-background">
        <p>Failed to load settings</p>
      </div>
    );
  }

  const handleBadgeClick = (state: LicenseState) => {
    console.log("🔍 [SETTINGS] handleBadgeClick called, state:", state);
    if (state === "Pro") {
      console.log("🔍 [SETTINGS] Opening Pro Info Dialog");
      setProInfoDialogOpen(true);
    } else {
      console.log("🔍 [SETTINGS] Opening Trial Status Dialog");
      setTrialDialogOpen(true);
    }
  };

  return (
    <div className="h-screen flex flex-col bg-background">
      {/* Custom TitleBar */}
      <TitleBar title="autoTrans" onBadgeClick={handleBadgeClick} />
      
      {/* Content */}
      <div className="flex-1 flex items-center justify-center overflow-auto">
      <div className="w-fit">
        {/* Autostart Setting */}
        <div className="flex items-center gap-2">
          <Checkbox
            checked={settings.autostart}
            onCheckedChange={async (checked: boolean | "indeterminate") => {
              const enabled = checked === true;
              try {
                if (enabled) {
                  await invoke("enable_autostart");
                } else {
                  await invoke("disable_autostart");
                }
                updateSettings({ autostart: enabled });
              } catch (error) {
                console.error("Failed to update autostart:", error);
              }
            }}
            className="h-[16px] w-[16px]"
          />
          <Label className="text-xs">Khởi động</Label>
        </div>

        {/* 2 cột: Labels | Controls */}
        <div className="grid grid-cols-[130px_180px] gap-x-2 gap-y-2 items-center mt-2">
          
          {/* Language Settings */}
          <Label className="text-xs">Ngôn ngữ chính</Label>
          <div className="w-full">
            <Select
              value={settings.primary_language}
              onValueChange={(value) => updateSettings({ primary_language: value })}
            >
              <SelectTrigger size="sm" className="h-[24px] px-2 !py-0 text-xs w-full">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {LANGUAGES.map((lang) => (
                  <SelectItem key={lang.code} value={lang.code}>
                    {lang.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>

          <Label className="text-xs">Ngôn ngữ phụ</Label>
          <div className="w-full">
            <Select
              value={settings.secondary_language}
              onValueChange={(value) => updateSettings({ secondary_language: value })}
            >
              <SelectTrigger size="sm" className="h-[24px] px-2 !py-0 text-xs w-full">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {LANGUAGES.map((lang) => (
                  <SelectItem key={lang.code} value={lang.code}>
                    {lang.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>

          {/* Hotkey Settings */}
          <Label className="text-xs">Chế độ phím tắt</Label>
          <div className="w-full">
            <Select
              value={settings.use_win32_hotkeys ? "win32" : "plugin"}
              onValueChange={(value) => {
                updateSettings({ use_win32_hotkeys: value === "win32" });
              }}
            >
              <SelectTrigger size="sm" className="h-[24px] px-2 !py-0 text-xs w-full">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="plugin">Chế độ Plugin</SelectItem>
                <SelectItem value="win32">Chế độ Win32</SelectItem>
              </SelectContent>
            </Select>
          </div>
        </div>
        
        {/* Hotkey inputs - already using grid internally */}
        <div className="mt-2 space-y-2">
          {settings.use_win32_hotkeys ? (
            <>
              <HotkeyInputWin32
                label="Phím dịch"
                value={settings.win32_translate_shortcut || settings.translate_shortcut || "Ctrl+Space"}
                onChange={(value) => {
                  updateSettings({ win32_translate_shortcut: value });
                }}
                placeholder="Ctrl+Space"
              />
              <HotkeyInputWin32
                label="Phím thay thế"
                value={settings.win32_replace_shortcut || settings.replace_shortcut || "Shift+Space"}
                onChange={(value) => {
                  updateSettings({ win32_replace_shortcut: value });
                }}
                placeholder="Shift+Space"
              />
            </>
          ) : (
            <>
              <HotkeyInput
                label="Phím dịch"
                value={settings.translate_shortcut || "Ctrl+Space"}
                onChange={(value) => {
                  updateSettings({ translate_shortcut: value });
                }}
                placeholder="Ctrl+Space"
              />
              <HotkeyInput
                label="Phím thay thế"
                value={settings.replace_shortcut || "Shift+Space"}
                onChange={(value) => {
                  updateSettings({ replace_shortcut: value });
                }}
                placeholder="Shift+Space"
              />
            </>
          )}
        </div>

        {/* Popup Settings */}
        <div className="grid grid-cols-[130px_180px] gap-x-2 items-center mt-2">
          <Label className="text-xs">Tự động đóng (giây)</Label>
          <Input
            type="number"
            min={POPUP.MIN_AUTO_CLOSE_SECONDS}
            max={POPUP.MAX_AUTO_CLOSE_SECONDS}
            value={settings.auto_close_seconds}
            onFocus={(e) => e.target.select()}
            onChange={(e) => {
              const value = parseInt(e.target.value) || 0;
              const clampedValue = Math.max(
                POPUP.MIN_AUTO_CLOSE_SECONDS,
                Math.min(POPUP.MAX_AUTO_CLOSE_SECONDS, value)
              );
              updateSettings({ auto_close_seconds: clampedValue });
            }}
            className="h-[24px] px-2 text-xs w-full"
            placeholder="0"
          />
        </div>

      </div>
      </div>

      {/* License Dialogs */}
      <TrialStatusDialog
        open={trialDialogOpen}
        onOpenChange={setTrialDialogOpen}
        onActivate={() => {
          setTrialDialogOpen(false);
          setActivationDialogOpen(true);
        }}
      />
      <ActivationDialog
        open={activationDialogOpen}
        onOpenChange={setActivationDialogOpen}
        onSuccess={loadLicenseState}
      />
      <ProInfoDialog
        open={proInfoDialogOpen}
        onOpenChange={setProInfoDialogOpen}
      />
    </div>
  );
}
