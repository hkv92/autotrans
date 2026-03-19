import React, { useState, useEffect, useRef } from "react";
import { useTranslation } from "react-i18next";
import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";
import { SettingContainer } from "../ui/SettingContainer";
import { Dropdown } from "../ui/Dropdown";
import { Input } from "../ui/Input";
import { useSettings } from "../../hooks/useSettings";
import type { DropdownOption } from "../ui/Dropdown";

const SONIOX_LANGUAGES: DropdownOption[] = [
  { value: "en", label: "English" },
  { value: "vi", label: "Vietnamese" },
  { value: "ja", label: "Japanese" },
  { value: "ko", label: "Korean" },
  { value: "zh", label: "Chinese" },
  { value: "fr", label: "French" },
  { value: "de", label: "German" },
  { value: "es", label: "Spanish" },
  { value: "pt", label: "Portuguese" },
  { value: "ru", label: "Russian" },
  { value: "ar", label: "Arabic" },
  { value: "hi", label: "Hindi" },
  { value: "th", label: "Thai" },
  { value: "id", label: "Indonesian" },
  { value: "it", label: "Italian" },
  { value: "nl", label: "Dutch" },
  { value: "pl", label: "Polish" },
  { value: "tr", label: "Turkish" },
  { value: "uk", label: "Ukrainian" },
];

interface SonioxSettingsProps {
  descriptionMode?: "inline" | "tooltip";
  grouped?: boolean;
}

export const SonioxSettings: React.FC<SonioxSettingsProps> = React.memo(
  ({ descriptionMode = "tooltip", grouped = false }) => {
    const { t } = useTranslation();
    const { getSetting, updateSetting, isUpdating } = useSettings();

    const apiKey = (getSetting("soniox_api_key") as string) || "";
    const sourceLang = (getSetting("soniox_source_lang") as string) || "auto";
    const targetLang = (getSetting("soniox_target_lang") as string) || "";

    const [localApiKey, setLocalApiKey] = useState(apiKey);
    const [testStatus, setTestStatus] = useState<"idle" | "countdown" | "recording" | "processing" | "done" | "error">("idle");
    const [countdown, setCountdown] = useState(3);
    const [testResult, setTestResult] = useState<string>("");
    const [testError, setTestError] = useState<string>("");
    const testClientRef = useRef<any>(null);

    React.useEffect(() => {
      setLocalApiKey(apiKey);
    }, [apiKey]);

    const handleApiKeyBlur = () => {
      if (localApiKey !== apiKey) {
        updateSetting("soniox_api_key", localApiKey);
      }
    };

    const handleTestClick = async () => {
      if (!localApiKey) {
        setTestError("Vui lòng nhập API key trước");
        setTestStatus("error");
        return;
      }

      setTestStatus("countdown");
      setTestResult("");
      setTestError("");
      setCountdown(3);

      // Countdown 3s
      for (let i = 3; i > 0; i--) {
        setCountdown(i);
        await new Promise(resolve => setTimeout(resolve, 1000));
      }

      setTestStatus("recording");

      try {
        // Call backend to record 5s audio
        await invoke("test_soniox_recording");
        // Backend will emit soniox-audio-ready event, which will be handled by useSonioxOrchestrator
        setTestStatus("processing");
      } catch (error) {
        console.error("[SonioxSettings] Test recording failed:", error);
        setTestError(`Lỗi ghi âm: ${error}`);
        setTestStatus("error");
      }
    };

    // Listen for test results
    useEffect(() => {
      // Import SonioxClient dynamically to handle test results
      import("@/lib/soniox/SonioxClient").then(({ SonioxClient }) => {
        if (!testClientRef.current) {
          testClientRef.current = new SonioxClient();

          // Override onDone to capture test results
          const originalOnDone = testClientRef.current.onDone;
          testClientRef.current.onDone = (hasText: boolean) => {
            if (testStatus === "processing") {
              const result = testClientRef.current.getResult();
              if (result.original) {
                setTestResult(result.original);
                setTestStatus("done");
              } else {
                setTestError("Không nhận được kết quả từ Soniox");
                setTestStatus("error");
              }
            }
            if (originalOnDone) {
              originalOnDone(hasText);
            }
          };

          // Override onError to capture test errors
          testClientRef.current.onError = (error: any) => {
            if (testStatus === "processing") {
              setTestError(`Lỗi Soniox: ${error.reason || error.message || "Unknown error"}`);
              setTestStatus("error");
            }
          };
        }
      });

      return () => {
        if (testClientRef.current) {
          testClientRef.current.onDone = null;
          testClientRef.current.onError = null;
        }
      };
    }, [testStatus]);

    const getTestButtonText = () => {
      switch (testStatus) {
        case "countdown":
          return `Chuẩn bị... ${countdown}s`;
        case "recording":
          return "Đang ghi âm 5s...";
        case "processing":
          return "Đang xử lý...";
        default:
          return "Test";
      }
    };

    const getTestInstructions = () => {
      if (testStatus === "countdown") {
        return "Chuẩn bị nói: Đếm ngược từ 5 đến 1";
      }
      if (testStatus === "recording") {
        return "Nói ngay: 5, 4, 3, 2, 1";
      }
      return "";
    };

    const sourceOptions: DropdownOption[] = [
      {
        value: "auto",
        label: t("settings.modelSettings.soniox.autoDetect"),
      },
      ...SONIOX_LANGUAGES,
    ];

    const targetOptions: DropdownOption[] = [
      {
        value: "",
        label: t("settings.modelSettings.soniox.noTranslation"),
      },
      ...SONIOX_LANGUAGES,
    ];

    return (
      <>
        <SettingContainer
          title={t("settings.modelSettings.soniox.apiKey.title")}
          description={t("settings.modelSettings.soniox.apiKey.description")}
          descriptionMode={descriptionMode}
          grouped={grouped}
        >
          <Input
            type="password"
            value={localApiKey}
            onChange={(e) => setLocalApiKey(e.target.value)}
            onBlur={handleApiKeyBlur}
            placeholder={t(
              "settings.modelSettings.soniox.apiKey.placeholder",
            )}
            variant="compact"
            disabled={isUpdating("soniox_api_key")}
            className="flex-1 min-w-[320px]"
          />
        </SettingContainer>

        <SettingContainer
          title={t("settings.modelSettings.soniox.sourceLanguage.title")}
          description={t(
            "settings.modelSettings.soniox.sourceLanguage.description",
          )}
          descriptionMode={descriptionMode}
          grouped={grouped}
        >
          <Dropdown
            options={sourceOptions}
            selectedValue={sourceLang}
            onSelect={(value) => updateSetting("soniox_source_lang", value)}
            disabled={isUpdating("soniox_source_lang")}
          />
        </SettingContainer>

        <SettingContainer
          title={t("settings.modelSettings.soniox.targetLanguage.title")}
          description={t(
            "settings.modelSettings.soniox.targetLanguage.description",
          )}
          descriptionMode={descriptionMode}
          grouped={grouped}
        >
          <Dropdown
            options={targetOptions}
            selectedValue={targetLang}
            onSelect={(value) => updateSetting("soniox_target_lang", value)}
            disabled={isUpdating("soniox_target_lang")}
          />
        </SettingContainer>

        {/* Test Section */}
        <SettingContainer
          title="Test Soniox"
          description="Kiểm tra kết nối và chất lượng nhận diện giọng nói"
          descriptionMode={descriptionMode}
          grouped={grouped}
        >
          <div className="flex flex-col gap-2 w-full">
            <button
              onClick={handleTestClick}
              disabled={testStatus !== "idle" && testStatus !== "done" && testStatus !== "error"}
              className="px-4 py-2 bg-blue-500 text-white rounded hover:bg-blue-600 disabled:bg-gray-400 disabled:cursor-not-allowed"
            >
              {getTestButtonText()}
            </button>

            {getTestInstructions() && (
              <div className="text-sm text-yellow-600 dark:text-yellow-400 font-medium">
                {getTestInstructions()}
              </div>
            )}

            {testStatus === "done" && testResult && (
              <div className="mt-2 p-3 bg-green-50 dark:bg-green-900/20 border border-green-200 dark:border-green-800 rounded">
                <div className="text-sm font-medium text-green-800 dark:text-green-200 mb-1">
                  Kết quả:
                </div>
                <div className="text-sm text-green-700 dark:text-green-300">
                  {testResult}
                </div>
              </div>
            )}

            {testStatus === "error" && testError && (
              <div className="mt-2 p-3 bg-red-50 dark:bg-red-900/20 border border-red-200 dark:border-red-800 rounded">
                <div className="text-sm font-medium text-red-800 dark:text-red-200 mb-1">
                  Lỗi:
                </div>
                <div className="text-sm text-red-700 dark:text-red-300">
                  {testError}
                </div>
              </div>
            )}
          </div>
        </SettingContainer>
      </>
    );
  },
);

SonioxSettings.displayName = "SonioxSettings";

