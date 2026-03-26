import { useEffect, useState, useRef, useCallback } from "react";
import { enable, disable, isEnabled } from "@tauri-apps/plugin-autostart";
import { useSettings } from "@/contexts/SettingsContext";
import { useLicense } from "@/hooks/useLicense";
import { TitleBar } from "./TitleBar";
import { Label } from "./ui/label";
import { Input } from "./ui/input";
import { Checkbox } from "./ui/checkbox";
import { Toggle } from "./ui/toggle";
import { HotkeyInput } from "./HotkeyInput";
import { ActivationDialog } from "./ActivationDialog";
import { Button } from "./ui/button";
import { Clock, AlertCircle, CheckCircle2, Mail, Key, Calendar, Crown, Copy } from "lucide-react";
import { invoke } from "@tauri-apps/api/core";
import type { GoogleUserInfo } from "@/types/license";
import type { VoiceConfig, MicDevice, TranslationMode } from "@/types/settings";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "./ui/select";
import type { LicenseState } from "@/types/license";
import type { TrialInfo, ProInfo } from "@/types/license";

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

// Danh sach ngon ngu cho Voice (co them option Auto)
const VOICE_LANGUAGES = [
  { code: "auto", name: "Auto" },
  ...LANGUAGES,
];

type ViewMode = "settings" | "trial" | "pro";

export function SettingsWindow() {
  const { settings, isLoading, updateSettings } = useSettings();
  const { getLicenseState, getTrialInfo, getProInfo, startTrial } = useLicense();
  const [viewMode, setViewMode] = useState<ViewMode>("settings");
  const [activationDialogOpen, setActivationDialogOpen] = useState(false);
  const [trialInfo, setTrialInfo] = useState<TrialInfo | null>(null);
  const [proInfo, setProInfo] = useState<ProInfo | null>(null);
  const [timeLeft, setTimeLeft] = useState<string>("");
  const autostartSynced = useRef(false);

  // Google Sign-In state
  const [isSignedIn, setIsSignedIn] = useState(false);
  const [userInfo, setUserInfo] = useState<GoogleUserInfo | null>(null);
  const [isSigningIn, setIsSigningIn] = useState(false);
  const [isRegistering, setIsRegistering] = useState(false);
  const [generatedKey, setGeneratedKey] = useState<string>("");
  const [keyCopied, setKeyCopied] = useState(false);

  // Voice settings state
  const [micDevices, setMicDevices] = useState<MicDevice[]>([]);
  const [loadingMics, setLoadingMics] = useState(false);

  // Load mic devices khi mo Voice settings
  const loadMicDevices = useCallback(async () => {
    if (loadingMics) return;
    setLoadingMics(true);
    try {
      const devices = await invoke<MicDevice[]>("get_mic_devices");
      setMicDevices(devices);
    } catch (error) {
      console.error("Failed to load mic devices:", error);
    } finally {
      setLoadingMics(false);
    }
  }, [loadingMics]);

  // Load mics on mount
  useEffect(() => {
    if (micDevices.length === 0) {
      loadMicDevices();
    }
  }, [micDevices.length, loadMicDevices]);

  // Helper: update voice config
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
  };

  useEffect(() => {
    loadLicenseState();
  }, []); // Settings auto-loaded by context

  const loadLicenseState = async () => {
    await getLicenseState();
  };

  // Update countdown timer for trial view
  useEffect(() => {
    if (viewMode !== "trial" || !trialInfo || trialInfo.remaining_seconds <= 0) return;

    const interval = setInterval(() => {
      if (trialInfo) {
        const newRemaining = trialInfo.remaining_seconds - 1;
        if (newRemaining >= 0) {
          updateTimeLeft(newRemaining);
          setTrialInfo({ ...trialInfo, remaining_seconds: newRemaining });
        } else {
          clearInterval(interval);
          setTimeLeft("Trial expired");
        }
      }
    }, 1000);

    return () => clearInterval(interval);
  }, [viewMode, trialInfo]);

  const updateTimeLeft = (seconds: number) => {
    if (seconds <= 0) {
      setTimeLeft("Hết hạn");
      return;
    }

    const days = Math.floor(seconds / 86400);
    const hours = Math.floor((seconds % 86400) / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);

    if (days > 0) {
      setTimeLeft(`${days}d ${hours}h ${minutes}m`);
    } else if (hours > 0) {
      setTimeLeft(`${hours}h ${minutes}m`);
    } else {
      setTimeLeft(`${minutes}m`);
    }
  };

  // Sync autostart state ONCE on mount - enable if settings says true but registry is false
  useEffect(() => {
    const syncAutostartState = async () => {
      if (!settings || autostartSynced.current) return;
      autostartSynced.current = true;
      
      try {
        const registryEnabled = await isEnabled();
        const settingsEnabled = settings.autostart;
        
        console.log("🔄 Syncing autostart: settings=", settingsEnabled, "registry=", registryEnabled);
        
        // If mismatch, sync registry to match settings
        if (settingsEnabled && !registryEnabled) {
          console.log("✅ Settings autostart=true but registry=false, enabling...");
          await enable();
        } else if (!settingsEnabled && registryEnabled) {
          console.log("❌ Settings autostart=false but registry=true, disabling...");
          await disable();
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

  if (isLoading) {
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

  const handleBadgeClick = async (state: LicenseState) => {
    console.log("🔍 [SETTINGS] handleBadgeClick called, state:", state);
    if (state === "Pro") {
      console.log("🔍 [SETTINGS] Loading Pro Info");
      const info = await getProInfo();
      if (info) {
        setProInfo(info);
        setViewMode("pro");
      }
    } else {
      console.log("🔍 [SETTINGS] Loading Trial Info");
      let info = await getTrialInfo();
      
      // If trial not started yet, auto-start it
      if (!info) {
        console.log("🔍 [SETTINGS] Trial not found, auto-starting...");
        const started = await startTrial();
        if (started) {
          console.log("✅ [SETTINGS] Trial started successfully");
          info = await getTrialInfo();
          await loadLicenseState();
        } else {
          console.error("❌ [SETTINGS] Failed to start trial");
          return;
        }
      }
      
      if (info) {
        setTrialInfo(info);
        updateTimeLeft(info.remaining_seconds);
        setViewMode("trial");
        // Check Google Sign-In status
        checkGoogleSignIn();
      }
    }
  };
  
  const checkGoogleSignIn = async () => {
    try {
      const signedIn = await invoke<boolean>("google_is_signed_in");
      setIsSignedIn(signedIn);
      
      if (signedIn) {
        try {
          const info = await invoke<GoogleUserInfo>("google_signin");
          setUserInfo(info);
        } catch {
          const email = await invoke<string>("google_get_email");
          setUserInfo({ email, name: null, picture: null });
        }
      }
    } catch (error) {
      console.error("Failed to check Google sign-in:", error);
    }
  };
  
  const handleGoogleSignIn = async () => {
    setIsSigningIn(true);
    try {
      console.log("Step 1: Importing OAuth plugin...");
      const { start, onUrl, cancel } = await import('@fabianlars/tauri-plugin-oauth');
      console.log("✓ OAuth plugin imported:", { start, onUrl, cancel });
      
      // Get OAuth info from backend first
      console.log("Step 2: Getting OAuth info from backend...");
      const result = await invoke<{
        user_info?: GoogleUserInfo;
        auth_url?: string; // This is client_id
        state?: string;
      }>("google_signin");
      console.log("✓ Backend response:", result);
      
      // If already signed in
      if (result.user_info) {
        setUserInfo(result.user_info);
        setIsSignedIn(true);
        setIsSigningIn(false);
        return;
      }
      
      if (!result.auth_url || !result.state) {
        throw new Error("Failed to get OAuth URL");
      }
      
      // Start OAuth server
      console.log("Step 3: Starting OAuth server...");
      const port = await start();
      console.log(`✓ OAuth server started on port ${port}`);
      
      const redirectUri = `http://localhost:${port}`;
      
      // Setup callback listener BEFORE opening browser
      console.log("Step 4: Setting up OAuth callback listener...");
      const unlistenUrl = await onUrl((url) => {
        console.log("OAuth callback received:", url);
        
        try {
          // Parse URL
          const urlObj = new URL(url);
          const code = urlObj.searchParams.get('code');
          const state = urlObj.searchParams.get('state');
          
          if (!code) {
            throw new Error("No authorization code in callback");
          }
          
          if (state !== result.state) {
            throw new Error("State mismatch - possible CSRF attack");
          }
          
          // Complete sign-in
          invoke<GoogleUserInfo>("google_complete_signin", {
            code,
            redirectUri
          }).then(info => {
            setUserInfo(info);
            setIsSignedIn(true);
            console.log("Sign-in completed successfully");
          }).catch(error => {
            console.error("Failed to complete sign-in:", error);
            alert(`Đăng nhập thất bại: ${error}`);
          }).finally(() => {
            setIsSigningIn(false);
            cancel(port).catch(console.error);
            unlistenUrl();
          });
        } catch (error) {
          console.error("Error parsing OAuth callback:", error);
          alert(`Lỗi xử lý callback: ${error}`);
          setIsSigningIn(false);
          cancel(port).catch(console.error);
          unlistenUrl();
        }
      });
      
      const clientId = result.auth_url;
      const scopes = [
        "openid",
        "email",
        "profile",
        "https://www.googleapis.com/auth/spreadsheets"
      ].join(" ");
      
      // Build Google OAuth URL
      const authUrl = `https://accounts.google.com/o/oauth2/v2/auth?` +
        `client_id=${encodeURIComponent(clientId)}&` +
        `redirect_uri=${encodeURIComponent(redirectUri)}&` +
        `response_type=code&` +
        `scope=${encodeURIComponent(scopes)}&` +
        `access_type=offline&` +
        `state=${encodeURIComponent(result.state)}`;
      
      console.log("Step 5: Opening browser for OAuth...");
      console.log("Auth URL:", authUrl);
      
      // Open browser using shell plugin (opener plugin has compatibility issues)
      const { open: shellOpen } = await import('@tauri-apps/plugin-shell');
      await shellOpen(authUrl);
      console.log("✓ Browser opened");
      
    } catch (error) {
      console.error("Google sign-in failed:", error);
      alert(`Đăng nhập thất bại: ${error}`);
      setIsSigningIn(false);
    }
  };
  
  const handleRegisterPro = async () => {
    if (!userInfo?.email) {
      alert("Vui lòng đăng nhập Google trước");
      return;
    }

    setIsRegistering(true);
    try {
      const key = await invoke<string>("register_for_pro", { email: userInfo.email });
      setGeneratedKey(key);
    } catch (error) {
      console.error("Failed to register for PRO:", error);
      alert(`Đăng ký thất bại: ${error}`);
    } finally {
      setIsRegistering(false);
    }
  };
  
  const handleCopyKey = () => {
    if (generatedKey) {
      navigator.clipboard.writeText(generatedKey);
      setKeyCopied(true);
      setTimeout(() => setKeyCopied(false), 2000);
    }
  };

  const handleBackToSettings = () => {
    setViewMode("settings");
  };

  const handleActivate = () => {
    setViewMode("settings");
    setActivationDialogOpen(true);
  };

  const formatDateTime = (dateStr: string): string => {
    const date = new Date(dateStr);
    const day = date.getDate().toString().padStart(2, '0');
    const month = (date.getMonth() + 1).toString().padStart(2, '0');
    const hours = date.getHours().toString().padStart(2, '0');
    const minutes = date.getMinutes().toString().padStart(2, '0');
    return `${day}/${month} ${hours}:${minutes}`;
  };

  return (
    <div className="h-screen flex flex-col bg-background">
      {/* Custom TitleBar */}
      <TitleBar title="autoTrans" onBadgeClick={handleBadgeClick} />
      
      {/* Content */}
      <div className="flex items-center justify-center p-3">
        {viewMode === "trial" && trialInfo ? (
          // TRIAL INFO VIEW
          <div className="w-fit text-center space-y-4 px-8">
            <div className="flex items-center justify-center gap-2 text-lg font-semibold">
              {trialInfo.remaining_seconds <= 0 ? (
                <>
                  <AlertCircle className="h-5 w-5 text-destructive" />
                  <span>Trial Hết hạn</span>
                </>
              ) : (
                <>
                  <Clock className="h-5 w-5 text-primary" />
                  <span>Trial Active</span>
                </>
              )}
            </div>

            <div className="space-y-2 text-sm">
              <div>
                <span className="text-muted-foreground">Còn lại: </span>
                <span className={`font-bold ${trialInfo.remaining_seconds <= 0 ? 'text-destructive' : 'text-primary'}`}>
                  {timeLeft}
                </span>
              </div>

              <div className="text-muted-foreground">
                <div>Bắt đầu: {formatDateTime(trialInfo.start_time)}</div>
                <div>Kết thúc: {formatDateTime(trialInfo.end_time)}</div>
              </div>
            </div>

            {/* Upgrade to PRO Section */}
            <div className="rounded-lg border-2 border-primary/20 bg-gradient-to-br from-primary/5 to-primary/10 p-3 space-y-3 max-w-xs">
              <div className="flex items-center gap-2">
                <Crown className="h-4 w-4 text-primary" />
                <h3 className="font-semibold text-sm">Nâng cấp lên PRO</h3>
              </div>

              {!isSignedIn ? (
                // Not signed in - Show Google Sign-In button
                <div className="space-y-2">
                  <p className="text-xs text-muted-foreground text-left">
                    Đăng nhập Google để đăng ký PRO
                  </p>
                  <Button
                    onClick={handleGoogleSignIn}
                    disabled={isSigningIn}
                    className="w-full"
                    size="sm"
                  >
                    <Mail className="h-3 w-3 mr-2" />
                    {isSigningIn ? "Đang đăng nhập..." : "Đăng nhập với Google"}
                  </Button>
                </div>
              ) : !generatedKey ? (
                // Signed in but no key yet - Show user info and Register button
                <div className="space-y-2">
                  <div className="flex items-center gap-2 p-2 bg-background rounded text-left">
                    <Mail className="h-3 w-3 text-muted-foreground" />
                    <div className="flex-1 min-w-0">
                      <p className="text-xs font-medium truncate">{userInfo?.email}</p>
                      {userInfo?.name && (
                        <p className="text-xs text-muted-foreground truncate">
                          {userInfo.name}
                        </p>
                      )}
                    </div>
                  </div>
                  <p className="text-xs text-muted-foreground text-left">
                    Nhấn để đăng ký PRO và nhận key
                  </p>
                  <Button
                    onClick={handleRegisterPro}
                    disabled={isRegistering}
                    className="w-full"
                    size="sm"
                  >
                    <Crown className="h-3 w-3 mr-2" />
                    {isRegistering ? "Đang đăng ký..." : "Đăng ký PRO"}
                  </Button>
                </div>
              ) : (
                // Key generated - Show key and activate button
                <div className="space-y-2">
                  <div className="flex items-center gap-2 text-green-600 dark:text-green-400">
                    <CheckCircle2 className="h-4 w-4" />
                    <span className="text-xs font-semibold">Đăng ký thành công!</span>
                  </div>
                  <p className="text-xs text-muted-foreground text-left">
                    Copy key và nhấn Kích hoạt
                  </p>
                  <div className="relative">
                    <Input
                      value={generatedKey}
                      readOnly
                      className="pr-8 font-mono text-xs h-8"
                    />
                    <Button
                      size="sm"
                      variant="ghost"
                      onClick={handleCopyKey}
                      className="absolute right-0 top-0 h-8 w-8 p-0"
                    >
                      {keyCopied ? (
                        <CheckCircle2 className="h-3 w-3 text-green-600" />
                      ) : (
                        <Copy className="h-3 w-3" />
                      )}
                    </Button>
                  </div>
                </div>
              )}
            </div>

            <div className="flex gap-2 justify-center pt-2">
              <Button onClick={handleActivate} size="sm">
                Kích hoạt
              </Button>
              <Button onClick={handleBackToSettings} variant="outline" size="sm">
                ← Quay lại
              </Button>
            </div>
          </div>
        ) : viewMode === "pro" && proInfo ? (
          // PRO INFO VIEW
          <div className="w-fit text-center space-y-4 px-8">
            <div className="flex items-center justify-center gap-2 text-lg font-semibold text-green-600">
              <CheckCircle2 className="h-5 w-5" />
              <span>Pro License</span>
            </div>

            <div className="space-y-2 text-sm text-left">
              <div className="flex items-start gap-2">
                <Mail className="h-4 w-4 text-muted-foreground mt-0.5" />
                <div className="flex-1">
                  <div className="text-xs text-muted-foreground">Email</div>
                  <div className="font-mono text-xs break-all">{proInfo.email}</div>
                </div>
              </div>

              <div className="flex items-start gap-2">
                <Key className="h-4 w-4 text-muted-foreground mt-0.5" />
                <div className="flex-1">
                  <div className="text-xs text-muted-foreground">License Key</div>
                  <div className="font-mono text-xs break-all">{proInfo.key}</div>
                </div>
              </div>

              <div className="flex items-start gap-2">
                <Calendar className="h-4 w-4 text-muted-foreground mt-0.5" />
                <div className="flex-1">
                  <div className="text-xs text-muted-foreground">Kích hoạt lúc</div>
                  <div className="text-xs">{formatDateTime(proInfo.activated_at)}</div>
                </div>
              </div>
            </div>

            <div className="flex justify-center pt-2">
              <Button onClick={handleBackToSettings} variant="outline" size="sm">
                ← Quay lại
              </Button>
            </div>
          </div>
          ) : (
          // SETTINGS VIEW - 2 columns with top bar
          <div className="w-full max-w-[640px] px-2">
            {/* 2 cột: Dịch | Ghi âm */}
            <div className="grid grid-cols-2 gap-3">
              {/* NHÓM DỊCH */}
              <div className="border rounded-lg p-2.5 space-y-1.5">
                <div className="text-xs font-semibold flex items-center gap-1.5 text-primary mb-2">
                  <svg className="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3 5h12M9 3v2m1.048 9.5A18.022 18.022 0 016.412 9m6.088 9h7M11 21l5-10 5 10M12.751 5C11.783 10.77 8.07 15.61 3 18.129" />
                  </svg>
                  Dịch
                </div>
                
                <div className="grid grid-cols-[72px_1fr] gap-x-2 gap-y-1.5 items-center">
                  <div className="col-span-2 flex items-center gap-1">
                    <Select value={settings.primaryLanguage} onValueChange={(v) => updateSettings({ primaryLanguage: v })}>
                      <SelectTrigger className="h-6 text-xs flex-1"><SelectValue /></SelectTrigger>
                      <SelectContent>
                        {LANGUAGES.map((l) => <SelectItem key={l.code} value={l.code}>{l.name}</SelectItem>)}
                      </SelectContent>
                    </Select>
                    <span className="text-muted-foreground text-xs">→</span>
                    <Select value={settings.secondaryLanguage} onValueChange={(v) => updateSettings({ secondaryLanguage: v })}>
                      <SelectTrigger className="h-6 text-xs flex-1"><SelectValue /></SelectTrigger>
                      <SelectContent>
                        {LANGUAGES.map((l) => <SelectItem key={l.code} value={l.code}>{l.name}</SelectItem>)}
                      </SelectContent>
                    </Select>
                  </div>

                  <Label className="text-xs">Đóng</Label>
                  <Input
                    type="number" min={0} max={300}
                    value={settings.autoCloseSeconds}
                    onFocus={(e) => e.target.select()}
                    onChange={(e) => updateSettings({ autoCloseSeconds: Math.max(0, Math.min(300, parseInt(e.target.value) || 0)) })}
                    className="h-6 text-xs w-full"
                  />

                  <Label className="text-xs">Dịch</Label>
                  <HotkeyInput bindingId="translate" label="" description="" />

                  <Label className="text-xs">Thay thế</Label>
                  <HotkeyInput bindingId="replace" label="" description="" />
                </div>
              </div>

              {/* NHÓM GHI ÂM */}
              <div className="border rounded-lg p-2.5 space-y-1.5">
                <div className="text-xs font-semibold flex items-center gap-1.5 text-primary mb-2">
                  <svg className="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 11a7 7 0 01-7 7m0 0a7 7 0 01-7-7m7 7v4m0 0H8m4 0h4m-4-8a3 3 0 01-3-3V5a3 3 0 116 0v6a3 3 0 01-3 3z" />
                  </svg>
                  Ghi âm
                </div>

                <div className="grid grid-cols-[72px_1fr] gap-x-2 gap-y-1.5 items-center">
                  <Label className="text-xs">API Soniox</Label>
                  <Input
                    type="password"
                    value={settings.voice?.soniox_api_key || ""}
                    onChange={(e) => updateVoiceConfig({ soniox_api_key: e.target.value })}
                    className="h-6 text-xs font-mono w-full"
                    placeholder="API key..."
                  />

                  <Label className="text-xs">Micro</Label>
                  <Select
                    value={settings.voice?.selected_mic || "_default_"}
                    onValueChange={(v) => updateVoiceConfig({ selected_mic: v === "_default_" ? null : v })}
                  >
                    <SelectTrigger className="h-6 text-xs w-full"><SelectValue placeholder={loadingMics ? "..." : "Mặc định"} /></SelectTrigger>
                    <SelectContent>
                      <SelectItem value="_default_">Mặc định</SelectItem>
                      {micDevices.map((m) => <SelectItem key={m.name} value={m.name}>{m.name}</SelectItem>)}
                    </SelectContent>
                  </Select>

                  <Label className="text-xs">Ngôn ngữ</Label>
                  <Select value={settings.voice?.language || "vi"} onValueChange={(v) => updateVoiceConfig({ language: v })}>
                    <SelectTrigger className="h-6 text-xs w-full"><SelectValue /></SelectTrigger>
                    <SelectContent>
                      {VOICE_LANGUAGES.map((l) => <SelectItem key={l.code} value={l.code}>{l.name}</SelectItem>)}
                    </SelectContent>
                  </Select>

                  <Label className="text-xs">Dịch</Label>
                  <div className="flex items-center h-6 gap-2">
                    <Toggle
                      checked={settings.voice?.translation_enabled ?? true}
                      onCheckedChange={(c) => updateVoiceConfig({ translation_enabled: c === true })}
                    />
                    <Select 
                      value={settings.voice?.target_language || "en"} 
                      onValueChange={(v) => updateVoiceConfig({ target_language: v })}
                      disabled={!settings.voice?.translation_enabled}
                    >
                      <SelectTrigger className="h-6 text-xs flex-1"><SelectValue /></SelectTrigger>
                      <SelectContent>
                        {LANGUAGES.map((l) => <SelectItem key={l.code} value={l.code}>{l.name}</SelectItem>)}
                      </SelectContent>
                    </Select>
                  </div>

                  <Label className="text-xs">Vị trí</Label>
                  <div className="flex items-center h-6 gap-2">
                    <Input
                      type="number" min={0} max={500}
                      value={settings.voiceOverlayBottomOffset ?? 50}
                      onChange={(e) => updateSettings({ voiceOverlayBottomOffset: parseInt(e.target.value) || 50 })}
                      className="h-6 text-xs w-16"
                    />
                    <Toggle
                      checked={settings.voice?.push_to_talk ?? false}
                      onCheckedChange={(c) => updateVoiceConfig({ push_to_talk: c === true })}
                    />
                    <Label className="text-xs cursor-pointer">Nhấn giữ</Label>
                  </div>

                  <Label className="text-xs">Ghi âm</Label>
                  <HotkeyInput bindingId="transcribe" label="" description="" />
                </div>
              </div>
            </div>

            {/* Autostart - dưới cùng căn phải */}
            <div className="flex justify-end items-center gap-2 pt-2">
              <Toggle
                checked={settings.autostart}
                onCheckedChange={async (checked: boolean) => {
                  const enabled = checked;
                  try {
                    if (enabled) await enable();
                    else await disable();
                    updateSettings({ autostart: enabled });
                  } catch (error) {
                    console.error("Failed to update autostart:", error);
                  }
                }}
              />
              <Label className="text-xs cursor-pointer">Khởi động cùng Windows</Label>
            </div>
          </div>
        )}
      </div>

      {/* Activation Dialog */}
      <ActivationDialog
        open={activationDialogOpen}
        onOpenChange={setActivationDialogOpen}
        onSuccess={loadLicenseState}
      />
    </div>
  );
}
