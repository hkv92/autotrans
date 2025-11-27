import { useEffect, useState } from "react";
import { useSettings } from "@/hooks/useSettings";
import { useLicense } from "@/hooks/useLicense";
import { Card } from "./ui/card";
import { Label } from "./ui/label";
import { Button } from "./ui/button";
import { Badge } from "./ui/badge";
import { HotkeyInput } from "./HotkeyInput";
import { HotkeyInputWin32 } from "./HotkeyInputWin32";
import { TrialStatusDialog } from "./TrialStatusDialog";
import { ActivationDialog } from "./ActivationDialog";
import { ProInfoDialog } from "./ProInfoDialog";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "./ui/select";
import { Key, CheckCircle2, Clock, ExternalLink } from "lucide-react";
import type { LicenseState } from "@/types/license";
import { openPopupWindow } from "@/lib/window";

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
    <div className="min-h-screen p-6 bg-background">
      <div className="max-w-2xl mx-auto space-y-6">
        {/* Header */}
        <div>
          <h1 className="text-2xl font-bold">AutoTrans Settings</h1>
          <p className="text-sm text-muted-foreground">
            Configure your translation preferences and hotkeys
          </p>
        </div>

        {/* Language Settings */}
        <Card className="p-6 space-y-4">
          <h2 className="text-lg font-semibold">Language Settings</h2>
          
          <div className="space-y-2">
            <Label>Primary Language (Ngôn ngữ 1)</Label>
            <Select
              value={settings.primary_language}
              onValueChange={(value) => updateSettings({ primary_language: value })}
            >
              <SelectTrigger>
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
            <p className="text-xs text-muted-foreground">
              Main language for smart translation routing
            </p>
          </div>

          <div className="space-y-2">
            <Label>Secondary Language (Ngôn ngữ 2)</Label>
            <Select
              value={settings.secondary_language}
              onValueChange={(value) => updateSettings({ secondary_language: value })}
            >
              <SelectTrigger>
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
            <p className="text-xs text-muted-foreground">
              Secondary language for translation
            </p>
          </div>
        </Card>

        {/* Hotkey Settings */}
        <Card className="p-6 space-y-4">
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-semibold">Hotkey Settings</h2>
            <Badge variant="outline" className="text-xs">
              Auto-registered
            </Badge>
          </div>

          {/* Hotkey Mode Select - ALWAYS VISIBLE */}
          <div className="space-y-2">
            <Label>Hotkey Mode</Label>
            <Select
              value={settings.use_win32_hotkeys ? "win32" : "plugin"}
              onValueChange={(value) => {
                updateSettings({ use_win32_hotkeys: value === "win32" });
                window.location.reload();
              }}
            >
              <SelectTrigger>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="plugin">🔌 Plugin Mode</SelectItem>
                <SelectItem value="win32">🪟 Win32 Mode</SelectItem>
              </SelectContent>
            </Select>
            <p className="text-xs text-muted-foreground">
              Plugin: Ctrl+T, Ctrl+Shift+P | Win32: F5, Double Space, Phím 173
            </p>
          </div>
          
          {/* Show different input based on mode */}
          {settings.use_win32_hotkeys ? (
            <>
              <HotkeyInputWin32
                label="Translate Hotkey (Supports: F5, Ctrl+T, Double Space, etc.)"
                value={(settings.win32_translate_shortcut || settings.translate_shortcut || "F5").replace(/CommandOrControl/gi, "Ctrl")}
                onChange={(value) => {
                  updateSettings({ win32_translate_shortcut: value });
                  window.location.reload(); // Reload to re-register
                }}
                placeholder="F5"
              />

              <HotkeyInputWin32
                label="Replace Hotkey (Translate and replace selected text)"
                value={(settings.win32_replace_shortcut || settings.replace_shortcut || "Shift+F5").replace(/CommandOrControl/gi, "Ctrl")}
                onChange={(value) => {
                  updateSettings({ win32_replace_shortcut: value });
                  window.location.reload();
                }}
                placeholder="Shift+F5"
              />

              <div className="p-3 bg-blue-500/10 border-2 border-blue-500/30 rounded-md">
                <p className="text-sm text-blue-700 dark:text-blue-300 font-medium">
                  <strong className="font-bold">🪟 Win32 Mode Active:</strong> Full control! Try single keys (F5, Space), 
                  combinations (Ctrl+T), or double-press (Double Space).
                </p>
              </div>
            </>
          ) : (
            <>
              <HotkeyInput
                label="Translate Hotkey (Press to trigger translation from clipboard)"
                value={settings.translate_shortcut}
                onChange={(value) => {
                  updateSettings({ translate_shortcut: value });
                  window.location.reload(); // Reload to re-register hotkey
                }}
                placeholder="Ctrl + Shift + T"
              />

              <HotkeyInput
                label="Replace Hotkey (Translate and replace selected text)"
                value={settings.replace_shortcut}
                onChange={(value) => {
                  updateSettings({ replace_shortcut: value });
                  window.location.reload();
                }}
                placeholder="Ctrl + Shift + R"
              />

              <div className="p-3 bg-amber-500/10 border-2 border-amber-500/30 rounded-md">
                <p className="text-sm text-amber-700 dark:text-amber-300 font-medium">
                  <strong className="font-bold">🔌 Plugin Mode:</strong> Requires modifier keys (Ctrl/Shift/Alt + letter). 
                  Enable Win32 mode above for single keys, double-press, and media keys.
                </p>
              </div>
            </>
          )}
        </Card>

        {/* Popup Settings */}
        <Card className="p-6 space-y-4">
          <h2 className="text-lg font-semibold">Popup Settings</h2>
          
          <div className="space-y-2">
            <Label>Remember Popup Position</Label>
            <Select
              value={settings.remember_position ? "yes" : "no"}
              onValueChange={(value) => 
                updateSettings({ remember_position: value === "yes" })
              }
            >
              <SelectTrigger>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="yes">Yes - Save position</SelectItem>
                <SelectItem value="no">No - Reset each time</SelectItem>
              </SelectContent>
            </Select>
            <p className="text-xs text-muted-foreground">
              Save popup window position between uses
            </p>
          </div>

          <div className="space-y-2">
            <Label>Pinned by Default</Label>
            <Select
              value={settings.pinned ? "yes" : "no"}
              onValueChange={(value) => 
                updateSettings({ pinned: value === "yes" })
              }
            >
              <SelectTrigger>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="yes">Yes - Stay on top</SelectItem>
                <SelectItem value="no">No - Normal window</SelectItem>
              </SelectContent>
            </Select>
            <p className="text-xs text-muted-foreground">
              Keep popup on top of other windows
            </p>
          </div>

          <div className="space-y-2">
            <Label>Locked by Default</Label>
            <Select
              value={settings.locked ? "yes" : "no"}
              onValueChange={(value) => 
                updateSettings({ locked: value === "yes" })
              }
            >
              <SelectTrigger>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="yes">Yes - Locked</SelectItem>
                <SelectItem value="no">No - Editable</SelectItem>
              </SelectContent>
            </Select>
            <p className="text-xs text-muted-foreground">
              Prevent accidental text changes
            </p>
          </div>
        </Card>

        {/* License Info */}
        <Card className="p-6 space-y-4">
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-semibold">License</h2>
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

        {/* About */}
        <Card className="p-6">
          <div className="text-sm text-muted-foreground space-y-1">
            <p className="font-semibold text-foreground">AutoTrans v{settings.app_version}</p>
            <p>Built with Tauri + React + Rust</p>
            <p>Fast, lightweight, and cross-platform</p>
          </div>
        </Card>

        {/* Actions */}
        <div className="flex gap-2 flex-wrap">
          <Button onClick={() => loadSettings()}>
            Reload Settings
          </Button>
          <Button variant="outline" onClick={() => window.location.reload()}>
            Refresh App
          </Button>
          <Button 
            variant="outline" 
            onClick={() => openPopupWindow({
              original_text: "Hello world",
              translated_text: "Xin chào thế giới",
              detected_language: "en",
              source_language: "en",
              target_language: "vi",
              smart_routing: false,
              is_success: true,
              error_message: null,
              duration_ms: 150
            })} 
            className="gap-2"
          >
            <ExternalLink className="h-4 w-4" />
            Test Popup
          </Button>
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
