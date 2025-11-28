import { WebviewWindow } from "@tauri-apps/api/webviewWindow";
import { TranslationResult } from "@/types/translation";

export async function openPopupWindow(result: TranslationResult) {
  const startTime = Date.now();
  const logTiming = (step: string) => {
    const elapsed = Date.now() - startTime;
    console.log(`⏱️  [${elapsed}ms] ${step}`);
  };
  
  try {
    console.log("═══════════════════════════════════════════");
    console.log("🪟 [Window] OPENING POPUP WINDOW");
    console.log("═══════════════════════════════════════════");
    console.log("Translation result to send:", result);
    console.log("  - translated_text:", result.translated_text);
    console.log("  - source_language:", result.source_language);
    console.log("  - target_language:", result.target_language);
    console.log("  - duration_ms:", result.duration_ms);
    logTiming("Start openPopupWindow");
    
    // Get popup window (pre-defined in tauri.conf.json)
    console.log("🔍 [Window] Getting popup by label 'popup'...");
    const popup = await WebviewWindow.getByLabel("popup");
    
    if (!popup) {
      console.error("═══════════════════════════════════════════");
      console.error("❌ [Window] POPUP WINDOW NOT FOUND!");
      console.error("═══════════════════════════════════════════");
      return;
    }
    
    console.log("✓ [Window] Popup window found:", popup);
    logTiming("Got popup window");
    
    // Check if popup is currently visible
    const isVisible = await popup.isVisible();
    console.log("📊 [Window] Popup visibility status:", isVisible);
    logTiming("Checked visibility");
    
    // If popup is already visible, hide it first to clear old content
    if (isVisible) {
      console.log("🔄 [Window] Popup already visible, hiding first...");
      await popup.hide();
      logTiming("Popup hidden");
      console.log("✓ [Window] Popup hidden");
      // Wait for hide event to trigger reset
      console.log("⏳ [Window] Waiting 50ms for hide event to trigger reset...");
      await new Promise(resolve => setTimeout(resolve, 50));
      logTiming("Hide reset wait complete");
    }
    
    // EMIT RESULT FIRST (while popup is hidden!)
    console.log("═══════════════════════════════════════════");
    console.log("📤 [Window] EMITTING RESULT TO HIDDEN POPUP");
    console.log("═══════════════════════════════════════════");
    console.log("Event name: 'translation-result'");
    console.log("Payload:", result);
    console.log("  - translated_text:", result.translated_text);
    
    const emitStart = Date.now();
    await popup.emit("translation-result", result);
    logTiming("Event emitted to hidden popup");
    console.log(`✓ [Window] emit() took ${Date.now() - emitStart}ms`);
    
    // Small delay for popup to process event
    await new Promise(resolve => setTimeout(resolve, 50));
    logTiming("Event processing delay");
    
    // NOW show popup (already has result!)
    console.log("═══════════════════════════════════════════");
    console.log("👁️  [Window] SHOWING POPUP WITH RESULT");
    console.log("═══════════════════════════════════════════");
    
    const showStart = Date.now();
    await popup.show();
    logTiming("popup.show() completed");
    console.log(`✓ [Window] popup.show() took ${Date.now() - showStart}ms`);
    
    await popup.setFocus();
    logTiming("popup.setFocus() completed");
    
    console.log("═══════════════════════════════════════════");
    console.log("✅ [Window] COMPLETE - Popup should now show result");
    console.log(`   Total time: ${Date.now() - startTime}ms`);
    console.log("═══════════════════════════════════════════");
    
    return popup;
  } catch (error) {
    console.error("═══════════════════════════════════════════");
    console.error("❌ [Window] FAILED TO OPEN POPUP!");
    console.error("═══════════════════════════════════════════");
    console.error("Error:", error);
    console.error("Stack:", error instanceof Error ? error.stack : "N/A");
    throw error;
  }
}
