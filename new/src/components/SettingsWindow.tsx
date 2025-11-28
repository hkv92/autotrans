import { useEffect, useState } from "react";
import { useSettings } from "@/hooks/useSettings";
import { useLicense } from "@/hooks/useLicense";
import { Card } from "./ui/card";
import { Label } from "./ui/label";
import { Button } from "./ui/button";
import { Badge } from "./ui/badge";
import { Input } from "./ui/input";
import { HotkeyInput } from "./HotkeyInput";
import { HotkeyInputWin32 } from "./HotkeyInputWin32";
import { TrialStatusDialog } from "./TrialStatusDialog";
import { ActivationDialog } from "./ActivationDialog";
import { ProInfoDialog } from "./ProInfoDialog";
import { POPUP } from "@/lib/constants";
import { logger } from "@/lib/logger";
import { clamp, parseIntSafe } from "@/lib/error-handler";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "./ui/select";
import { Key, CheckCircle2, Clock } from "lucide-react";
import type { LicenseState } from "@/types/license";

const LANGUAGES = [
  { code: "vi", name: "Vietnamese", nativeName: "Tiếng Việt" },
  { code: "en", name: "English", nativeName: "English" },
  { code: "ja", name: "Japanese", nativeName: "日本語" },
  { code: "ko", name: "Korean", nativeName: "한국어" },
  { code: "zh", name: "Chinese", nativeName: "中文" },
  { code: "fr", name: "French", nativeName: "Français" },
  { code: "de", name: "German", nativeName: "Deutsch" },
  { code: "es", name: "Spanish", nativeName: "Español" },
  { code: "ru", name: "Russian", nativeName: "Русский" },
  { code: "th", name: "Thai", nativeName: "ไทย" },
];

export function SettingsWindow() {
  const { settings, loading, loadSettings, updateSettings } = useSettings();
  const { getLicenseState } = useLicense();
  const [licenseState, setLicenseState] = useState<LicenseState | null>(null);
  const [trialDialogOpen, setTrialDialogOpen] = useState(false);
  const [activationDialogOpen, setActivationDialogOpen] = useState(false);
  const [proInfoDialogOpen, setProInfoDialogOpen] = useState(false);

  useEffect(() => {
    loadSettings();
    loadLicenseState();
  }, [loadSettings]);

  const loadLicenseState = async () => {
    const state = await getLicenseState();
    setLicenseState(state);
  };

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

  return (
    <div className="h-screen px-3 pb-3 pt-6 bg-background overflow-auto">
      <div className="w-[420px] mx-auto space-y-4">
        {/* Language Settings */}
        <Card className="p-4 pt-6 !gap-3 relative">
          <h2 className="text-sm font-semibold absolute -top-3 left-3 bg-white px-2 z-10">Cài đặt Ngôn ngữ</h2>
          <div className="flex items-center justify-between gap-4">
            <Label className="min-w-fit text-xs">Ngôn ngữ chính</Label>
            <Select
              value={settings.primary_language}
              onValueChange={(value) => updateSettings({ primary_language: value })}
            >
              <SelectTrigger size="sm" className="w-[200px] h-[24px] px-2 !py-0 text-xs">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {LANGUAGES.map((lang) => (
                  <SelectItem key={lang.code} value={lang.code}>
                    {lang.nativeName} ({lang.name})
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>

          <div className="flex items-center justify-between gap-4">
            <Label className="min-w-fit text-xs">Ngôn ngữ phụ</Label>
            <Select
              value={settings.secondary_language}
              onValueChange={(value) => updateSettings({ secondary_language: value })}
            >
              <SelectTrigger size="sm" className="w-[200px] h-[24px] px-2 !py-0 text-xs">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {LANGUAGES.map((lang) => (
                  <SelectItem key={lang.code} value={lang.code}>
                    {lang.nativeName} ({lang.name})
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        </Card>

        {/* Hotkey Settings */}
        <Card className="p-4 pt-6 !gap-3 relative">
          <h2 className="text-sm font-semibold absolute -top-3 left-3 bg-white px-2 z-10">Cài đặt Phím tắt</h2>
          {/* Hotkey Mode Select - ALWAYS VISIBLE */}
          <div className="flex items-center justify-between gap-4">
            <Label className="min-w-fit text-xs">Chế độ phím tắt</Label>
            <Select
              value={settings.use_win32_hotkeys ? "win32" : "plugin"}
              onValueChange={(value) => {
                updateSettings({ use_win32_hotkeys: value === "win32" });
              }}
            >
              <SelectTrigger size="sm" className="w-[200px] h-[24px] px-2 !py-0 text-xs">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="plugin">Chế độ Plugin</SelectItem>
                <SelectItem value="win32">Chế độ Win32</SelectItem>
              </SelectContent>
            </Select>
          </div>
          {/* Show different input based on mode */}
          <div className="flex flex-col gap-3">
            {settings.use_win32_hotkeys ? (
              <>
                <HotkeyInputWin32
                  label="Phím dịch"
                  value={settings.win32_translate_shortcut || settings.translate_shortcut || "Ctrl+Shift+T"}
                  onChange={(value) => {
                    updateSettings({ win32_translate_shortcut: value });
                  }}
                  placeholder="Ctrl+Shift+T"
                />
                <HotkeyInputWin32
                  label="Phím thay thế"
                  value={settings.win32_replace_shortcut || settings.replace_shortcut || "Ctrl+Shift+R"}
                  onChange={(value) => {
                    updateSettings({ win32_replace_shortcut: value });
                  }}
                  placeholder="Ctrl+Shift+R"
                />
              </>
            ) : (
              <>
                <HotkeyInput
                  label="Phím dịch"
                  value={settings.translate_shortcut || "Ctrl+Shift+T"}
                  onChange={(value) => {
                    updateSettings({ translate_shortcut: value });
                  }}
                  placeholder="Ctrl+Shift+T"
                />
                <HotkeyInput
                  label="Phím thay thế"
                  value={settings.replace_shortcut || "Ctrl+Shift+R"}
                  onChange={(value) => {
                    updateSettings({ replace_shortcut: value });
                  }}
                  placeholder="Ctrl+Shift+R"
                />
              </>
            )}
          </div>
        </Card>

        {/* Popup Settings */}
        <Card className="p-4 pt-6 !gap-3 relative">
          <h2 className="text-sm font-semibold absolute -top-3 left-3 bg-white px-2 z-10">Cài đặt Popup</h2>
          
          <div className="flex items-center justify-between gap-4">
            <Label className="min-w-fit text-xs">Tự động đóng (giây)</Label>
            <Input
              type="number"
              min={POPUP.MIN_AUTO_CLOSE_SECONDS}
              max={POPUP.MAX_AUTO_CLOSE_SECONDS}
              value={settings.auto_close_seconds}
              onChange={(e) => {
                const value = parseIntSafe(e.target.value, 0);
                const clampedValue = clamp(
                  value,
                  POPUP.MIN_AUTO_CLOSE_SECONDS, 
                  POPUP.MAX_AUTO_CLOSE_SECONDS
                );
                logger.debug("Auto-close setting changed", { seconds: clampedValue });
                updateSettings({ auto_close_seconds: clampedValue });
              }}
              className="w-[200px] h-[24px] px-2 text-xs"
              placeholder="0"
            />
          </div>
        </Card>

        {/* License Info */}
        <Card className="p-4 pt-6 !gap-3 relative">
          <div className="flex items-center justify-between absolute -top-3 left-3 bg-white px-2 z-10">
            <h2 className="text-sm font-semibold">License</h2>
            {licenseState && (
              <Badge
                variant={
                  licenseState === "Pro"
                    ? "default"
                    : licenseState === "Trial"
                    ? "secondary"
                    : "outline"
                }
                className="gap-1"
              >
                {licenseState === "Pro" ? (
                  <>
                    <CheckCircle2 className="h-3 w-3" />
                    Pro
                  </>
                ) : licenseState === "Trial" ? (
                  <>
                    <Clock className="h-3 w-3" />
                    Trial
                  </>
                ) : (
                  "Pending"
                )}
              </Badge>
            )}
          </div>

          <div className="flex gap-2">
            {licenseState === "Pro" ? (
              <Button
                onClick={() => setProInfoDialogOpen(true)}
                className="w-full"
              >
                <CheckCircle2 className="mr-2 h-4 w-4" />
                View License Info
              </Button>
            ) : (
              <>
                <Button
                  variant="outline"
                  onClick={() => setTrialDialogOpen(true)}
                  className="flex-1"
                >
                  <Clock className="mr-2 h-4 w-4" />
                  Trial Status
                </Button>
                <Button
                  onClick={() => setActivationDialogOpen(true)}
                  className="flex-1"
                >
                  <Key className="mr-2 h-4 w-4" />
                  Activate
                </Button>
              </>
            )}
          </div>
        </Card>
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
