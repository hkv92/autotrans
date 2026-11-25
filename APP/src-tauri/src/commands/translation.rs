use crate::services::translation::{TranslationService, TranslationResult};

#[tauri::command]
pub async fn translate_text(
    text: String,
    from_lang: String,
    to_lang: String,
    timeout_ms: u64,
) -> Result<String, String> {
    let service = TranslationService::new(timeout_ms);
    service.translate(&text, &from_lang, &to_lang).await
}

#[tauri::command]
pub async fn detect_language(
    text: String,
    timeout_ms: u64,
) -> Result<String, String> {
    let service = TranslationService::new(timeout_ms);
    service.detect_language(&text).await
}

#[tauri::command]
pub async fn translate_smart(
    text: String,
    primary_language: String,
    secondary_language: String,
    timeout_ms: u64,
) -> Result<TranslationResult, String> {
    let service = TranslationService::new(timeout_ms);
    Ok(service
        .translate_smart(&text, &primary_language, &secondary_language)
        .await)
}
