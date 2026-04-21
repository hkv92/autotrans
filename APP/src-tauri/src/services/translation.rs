use reqwest::Client;
use serde::{Deserialize, Serialize};
use serde_json::Value;
use std::time::Duration;

// Chunking constants
const MAX_CHUNK_SIZE: usize = 4500;

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct TranslationResult {
    pub original_text: String,
    pub translated_text: String,
    pub detected_language: String,
    pub source_language: String,
    pub target_language: String,
    pub smart_routing: String,
    pub is_success: bool,
    pub error_message: Option<String>,
    pub duration_ms: u64,
}

pub struct TranslationService {
    client: Client,
    endpoint: String,
    #[allow(dead_code)] // Reserved for future configurable timeout
    timeout_ms: u64,
}

impl TranslationService {
    pub fn new(endpoint: String, timeout_ms: u64) -> Self {
        let client = Client::builder()
            .timeout(Duration::from_millis(timeout_ms))
            .user_agent("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36")
            .build()
            .expect("Failed to create HTTP client");

        Self {
            client,
            endpoint,
            timeout_ms,
        }
    }

    /// Translate text from one language to another
    pub async fn translate(
        &self,
        text: &str,
        from_lang: &str,
        to_lang: &str,
    ) -> Result<String, String> {
        if text.is_empty() {
            return Ok(String::new());
        }

        // Handle large text with chunking
        if text.len() > MAX_CHUNK_SIZE {
            return self.translate_chunked(text, from_lang, to_lang).await;
        }

        // Build URL
        let url = format!(
            "{}?client=gtx&sl={}&tl={}&dt=t&q={}",
            self.endpoint,
            from_lang,
            to_lang,
            urlencoding::encode(text)
        );

        // Make request
        let response = self
            .client
            .get(&url)
            .send()
            .await
            .map_err(|e| format!("Request failed: {}", e))?;

        let body = response
            .text()
            .await
            .map_err(|e| format!("Failed to read response: {}", e))?;

        // Parse response
        self.parse_google_response(&body)
    }

    /// Detect language of text
    pub async fn detect_language(&self, text: &str) -> Result<String, String> {
        if text.is_empty() {
            return Ok("en".to_string());
        }

        // Use Google Translate with auto-detect
        let url = format!(
            "{}?client=gtx&sl=auto&tl=en&dt=t&q={}",
            self.endpoint,
            urlencoding::encode(text)
        );

        let response = self
            .client
            .get(&url)
            .send()
            .await
            .map_err(|e| format!("Request failed: {}", e))?;

        let body = response
            .text()
            .await
            .map_err(|e| format!("Failed to read response: {}", e))?;

        self.extract_detected_language(&body)
    }

    /// Determine target language based on detected language and smart routing
    /// Logic: VI→EN, EN→VI, Other→VI
    /// Always translate, even if source == target (force translation)
    pub fn determine_target_language(
        &self,
        detected: &str,
        primary: &str,
        secondary: &str,
    ) -> String {
        // Always translate to secondary if detected is primary
        if detected == primary {
            secondary.to_string()
        } 
        // Always translate to primary if detected is secondary
        else if detected == secondary {
            primary.to_string()
        } 
        // Other languages always go to primary
        else {
            primary.to_string()
        }
    }

    /// Smart translation with auto-detection and intelligent routing
    pub async fn translate_smart(
        &self,
        text: &str,
        primary_language: &str,
        secondary_language: &str,
    ) -> TranslationResult {
        let start = std::time::Instant::now();

        if text.is_empty() {
            return TranslationResult {
                original_text: text.to_string(),
                translated_text: String::new(),
                detected_language: "en".to_string(),
                source_language: "en".to_string(),
                target_language: primary_language.to_string(),
                smart_routing: format!("en → {}", primary_language),
                is_success: false,
                error_message: Some("Input text is empty".to_string()),
                duration_ms: start.elapsed().as_millis() as u64,
            };
        }

        // Step 1: Detect language
        log::info!("[Translation] Step 1: Detecting language...");
        let detected_language = match self.detect_language(text).await {
            Ok(lang) => {
                log::info!("[Translation] ✓ Detected language: {}", lang);
                lang
            },
            Err(e) => {
                return TranslationResult {
                    original_text: text.to_string(),
                    translated_text: String::new(),
                    detected_language: "unknown".to_string(),
                    source_language: "unknown".to_string(),
                    target_language: primary_language.to_string(),
                    smart_routing: format!("unknown → {}", primary_language),
                    is_success: false,
                    error_message: Some(format!("Language detection failed: {}", e)),
                    duration_ms: start.elapsed().as_millis() as u64,
                };
            }
        };

        // Step 2: Determine target language
        let target_language =
            self.determine_target_language(&detected_language, primary_language, secondary_language);

        let smart_routing = format!("{} → {}", detected_language, target_language);

        // Step 3: Translate (always translate, even if source == target)
        log::info!("[Translation] Step 3: Translating {} → {}...", detected_language, target_language);
        
        // Force translate even if source == target by using 'auto' as source
        let source_lang = if detected_language == target_language {
            log::info!("[Translation] Source == Target, using 'auto' to force translation");
            "auto"
        } else {
            &detected_language
        };
        
        let translated_text = match self.translate(text, source_lang, &target_language).await
        {
            Ok(text) => {
                log::info!("[Translation] ✓ Translation successful ({} chars)", text.len());
                text
            },
            Err(e) => {
                return TranslationResult {
                    original_text: text.to_string(),
                    translated_text: String::new(),
                    detected_language: detected_language.clone(),
                    source_language: detected_language.clone(),
                    target_language,
                    smart_routing,
                    is_success: false,
                    error_message: Some(format!("Translation failed: {}", e)),
                    duration_ms: start.elapsed().as_millis() as u64,
                };
            }
        };

        let result = TranslationResult {
            original_text: text.to_string(),
            translated_text,
            detected_language: detected_language.clone(),
            source_language: detected_language,
            target_language,
            smart_routing,
            is_success: true,
            error_message: None,
            duration_ms: start.elapsed().as_millis() as u64,
        };
        
        log::info!("[Translation] ✓ Complete in {}ms", result.duration_ms);
        result
    }

    /// Parse Google Translate response
    fn parse_google_response(&self, body: &str) -> Result<String, String> {
        let json: Value =
            serde_json::from_str(body).map_err(|e| format!("JSON parse error: {}", e))?;

        let translations = json
            .get(0)
            .and_then(|arr| arr.as_array())
            .ok_or("Invalid response format")?;

        let mut result = String::new();
        for item in translations {
            if let Some(translated) = item.get(0).and_then(|v| v.as_str()) {
                result.push_str(translated);
            }
        }

        Ok(result)
    }

    /// Extract detected language from response
    fn extract_detected_language(&self, body: &str) -> Result<String, String> {
        let json: Value =
            serde_json::from_str(body).map_err(|e| format!("JSON parse error: {}", e))?;

        // Detected language is at index 2
        if let Some(lang) = json.get(2).and_then(|v| v.as_str()) {
            Ok(lang.to_string())
        } else {
            Ok("en".to_string()) // Fallback
        }
    }

    /// Translate large text with chunking
    async fn translate_chunked(
        &self,
        text: &str,
        from_lang: &str,
        to_lang: &str,
    ) -> Result<String, String> {
        let chunks = self.split_text_into_chunks(text, MAX_CHUNK_SIZE);

        let mut translated_chunks = Vec::new();

        for chunk in chunks {
            let translated = self.translate_single(&chunk, from_lang, to_lang).await?;
            translated_chunks.push(translated);
        }

        Ok(translated_chunks.join(""))
    }

    /// Translate single chunk
    async fn translate_single(
        &self,
        text: &str,
        from_lang: &str,
        to_lang: &str,
    ) -> Result<String, String> {
        let url = format!(
            "{}?client=gtx&sl={}&tl={}&dt=t&q={}",
            self.endpoint,
            from_lang,
            to_lang,
            urlencoding::encode(text)
        );

        let response = self
            .client
            .get(&url)
            .send()
            .await
            .map_err(|e| format!("Request failed: {}", e))?;

        let body = response
            .text()
            .await
            .map_err(|e| format!("Failed to read response: {}", e))?;

        self.parse_google_response(&body)
    }

    /// Split text into chunks while preserving line breaks
    fn split_text_into_chunks(&self, text: &str, max_size: usize) -> Vec<String> {
        if text.len() <= max_size {
            return vec![text.to_string()];
        }

        let mut chunks = Vec::new();
        let mut current = String::new();

        // Split by line breaks first to preserve formatting
        let lines: Vec<&str> = text.lines().collect();

        for (i, line) in lines.iter().enumerate() {
            let line_with_break = if i < lines.len() - 1 {
                format!("{}\n", line)
            } else {
                line.to_string()
            };

            // If adding this line exceeds max_size, push current chunk
            if current.len() + line_with_break.len() > max_size && !current.is_empty() {
                chunks.push(current.clone());
                current.clear();
            }

            // If single line is too long, split by sentences
            if line_with_break.len() > max_size {
                for sentence in line.split(". ") {
                    if current.len() + sentence.len() + 2 > max_size && !current.is_empty() {
                        chunks.push(current.clone());
                        current.clear();
                    }

                    if !current.is_empty() {
                        current.push_str(". ");
                    }
                    current.push_str(sentence);
                }
                if i < lines.len() - 1 {
                    current.push('\n');
                }
            } else {
                current.push_str(&line_with_break);
            }
        }

        if !current.is_empty() {
            chunks.push(current);
        }

        chunks
    }
}

impl Default for TranslationService {
    fn default() -> Self {
        Self::new(
            "https://translate.googleapis.com/translate_a/single".to_string(),
            30000,
        )
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_split_text_into_chunks() {
        let service = TranslationService::default();

        // Small text - no chunking
        let text = "Hello world";
        let chunks = service.split_text_into_chunks(text, 100);
        assert_eq!(chunks.len(), 1);

        // Large text - should split
        let text = "a".repeat(5000);
        let chunks = service.split_text_into_chunks(&text, 4500);
        assert!(chunks.len() > 1);
    }

    #[test]
    fn test_determine_target_language() {
        let service = TranslationService::default();

        // VI → EN
        assert_eq!(
            service.determine_target_language("vi", "vi", "en"),
            "en"
        );

        // EN → VI
        assert_eq!(
            service.determine_target_language("en", "vi", "en"),
            "vi"
        );

        // Other → VI (primary)
        assert_eq!(
            service.determine_target_language("ja", "vi", "en"),
            "vi"
        );
    }
}
