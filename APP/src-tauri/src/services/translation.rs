use reqwest::Client;
use serde::{Deserialize, Serialize};
use serde_json::Value;
use std::time::Duration;

// Chunking constants
const MAX_CHUNK_SIZE: usize = 4500;

// Free Google endpoints (unofficial). clients5 is primary, client=at is the fallback.
const CLIENTS5_URL: &str = "https://clients5.google.com/translate_a/t";
const FALLBACK_URL: &str = "https://translate.google.com/translate_a/single";

/// Translated text plus the source language Google reported.
struct Translated {
    text: String,
    source: String,
}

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
    #[allow(dead_code)] // Reserved for future configurable timeout
    timeout_ms: u64,
}

impl TranslationService {
    pub fn new(timeout_ms: u64) -> Self {
        let client = Client::builder()
            .timeout(Duration::from_millis(timeout_ms))
            .user_agent("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36")
            .build()
            .expect("Failed to create HTTP client");

        Self { client, timeout_ms }
    }

    /// Translate text from one language to another
    pub async fn translate(
        &self,
        text: &str,
        from_lang: &str,
        to_lang: &str,
    ) -> Result<String, String> {
        Ok(self.translate_with_source(text, from_lang, to_lang).await?.text)
    }

    /// Translate text and report the source language Google detected.
    /// Long text is split into chunks; the source language comes from the first chunk.
    async fn translate_with_source(
        &self,
        text: &str,
        from_lang: &str,
        to_lang: &str,
    ) -> Result<Translated, String> {
        if text.is_empty() {
            return Ok(Translated { text: String::new(), source: from_lang.to_string() });
        }

        let mut translated = String::new();
        let mut source = String::new();
        for chunk in self.split_text_into_chunks(text, MAX_CHUNK_SIZE) {
            let part = self.request(&chunk, from_lang, to_lang).await?;
            if source.is_empty() {
                source = part.source;
            }
            translated.push_str(&part.text);
        }

        Ok(Translated { text: translated, source })
    }

    /// One chunk: try clients5 first, fall back to client=at if it fails.
    async fn request(&self, text: &str, from_lang: &str, to_lang: &str) -> Result<Translated, String> {
        match self.request_clients5(text, from_lang, to_lang).await {
            Ok(result) => Ok(result),
            Err(primary_err) => {
                log::warn!("[Translation] clients5 failed ({}), trying fallback", primary_err);
                self.request_fallback(text, from_lang, to_lang)
                    .await
                    .map_err(|fallback_err| format!("{}; {}", primary_err, fallback_err))
            }
        }
    }

    /// Detect language of text
    pub async fn detect_language(&self, text: &str) -> Result<String, String> {
        if text.is_empty() {
            return Ok("en".to_string());
        }
        Ok(self.translate_with_source(text, "auto", "en").await?.source)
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

        // Step 1: Translate to the primary language; Google reports the source language in the same response
        log::info!("[Translation] Step 1: Translating to {} (auto-detect)...", primary_language);
        let first = match self.translate_with_source(text, "auto", primary_language).await {
            Ok(result) => {
                log::info!("[Translation] ✓ Detected language: {}", result.source);
                result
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
                    error_message: Some(format!("Translation failed: {}", e)),
                    duration_ms: start.elapsed().as_millis() as u64,
                };
            }
        };
        let detected_language = first.source.clone();

        // Step 2: Determine target language
        let target_language =
            self.determine_target_language(&detected_language, primary_language, secondary_language);

        let smart_routing = format!("{} → {}", detected_language, target_language);

        // Step 3: Target is the primary language -> step 1 already has the result.
        // Otherwise (source is the primary language) translate again to the secondary language.
        let translated = if target_language == primary_language {
            log::info!("[Translation] Step 3: Reusing step 1 result ({} → {})", detected_language, target_language);
            Ok(first.text)
        } else {
            log::info!("[Translation] Step 3: Translating {} → {}...", detected_language, target_language);
            // Force translate even if source == target by using 'auto' as source
            let source_lang = if detected_language == target_language { "auto" } else { &detected_language };
            self.translate(text, source_lang, &target_language).await
        };

        let translated_text = match translated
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

    /// Primary: clients5 (the Chrome dictionary extension endpoint).
    /// POST keeps long Vietnamese text out of the URL. Response: [["translated","source_lang"]]
    async fn request_clients5(&self, text: &str, from_lang: &str, to_lang: &str) -> Result<Translated, String> {
        let response = self
            .client
            .post(CLIENTS5_URL)
            .query(&[("client", "dict-chrome-ex"), ("sl", from_lang), ("tl", to_lang)])
            .form(&[("q", text)])
            .send()
            .await
            .map_err(|e| format!("clients5 request failed: {}", e))?;

        let body = Self::read_body(response, "clients5").await?;
        Self::parse_clients5(&body, from_lang)
    }

    /// Check the HTTP status before reading the body, so a block page (429) is reported as such.
    async fn read_body(response: reqwest::Response, name: &str) -> Result<String, String> {
        let status = response.status();
        if !status.is_success() {
            return Err(format!("{} returned HTTP {}", name, status.as_u16()));
        }
        response
            .text()
            .await
            .map_err(|e| format!("{} failed to read response: {}", name, e))
    }

    /// Two response shapes: sl=auto gives [["translated","source"]],
    /// an explicit sl gives ["translated"] with no source (the caller already knows it).
    fn parse_clients5(body: &str, from_lang: &str) -> Result<Translated, String> {
        let json: Value =
            serde_json::from_str(body).map_err(|e| format!("clients5 JSON parse error: {}", e))?;
        let items = json.as_array().ok_or("clients5 invalid response format")?;

        let mut text = String::new();
        let mut source = String::new();
        for item in items {
            if let Some(part) = item.as_str() {
                text.push_str(part);
                continue;
            }
            if let Some(part) = item.get(0).and_then(|v| v.as_str()) {
                text.push_str(part);
            }
            if source.is_empty() {
                if let Some(lang) = item.get(1).and_then(|v| v.as_str()) {
                    source = lang.to_string();
                }
            }
        }

        if text.is_empty() {
            return Err("clients5 response has no translation".to_string());
        }
        if source.is_empty() {
            if from_lang == "auto" {
                return Err("clients5 response has no source language".to_string());
            }
            source = from_lang.to_string();
        }
        Ok(Translated { text, source })
    }

    /// Fallback: client=at. Only GET works (POST returns an HTML error page).
    /// Response: {"sentences":[{"trans":"..."}, ...],"src":"vi"}
    async fn request_fallback(&self, text: &str, from_lang: &str, to_lang: &str) -> Result<Translated, String> {
        let response = self
            .client
            .get(FALLBACK_URL)
            .query(&[
                ("client", "at"),
                ("dt", "t"),
                ("dt", "ld"),
                ("dj", "1"),
                ("sl", from_lang),
                ("tl", to_lang),
                ("q", text),
            ])
            .send()
            .await
            .map_err(|e| format!("fallback request failed: {}", e))?;

        let body = Self::read_body(response, "fallback").await?;
        Self::parse_fallback(&body)
    }

    fn parse_fallback(body: &str) -> Result<Translated, String> {
        let json: Value =
            serde_json::from_str(body).map_err(|e| format!("fallback JSON parse error: {}", e))?;
        let sentences = json
            .get("sentences")
            .and_then(|v| v.as_array())
            .ok_or("fallback invalid response format")?;

        let text: String = sentences
            .iter()
            .filter_map(|s| s.get("trans").and_then(|v| v.as_str()))
            .collect();
        let source = json
            .get("src")
            .and_then(|v| v.as_str())
            .ok_or("fallback response has no source language")?
            .to_string();

        Ok(Translated { text, source })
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
        Self::new(30000)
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
    fn test_parse_clients5() {
        // sl=auto: source language comes from the response
        let parsed = TranslationService::parse_clients5(r#"[["I'm learning.\nIt is nice!","vi"]]"#, "auto").unwrap();
        assert_eq!(parsed.text, "I'm learning.\nIt is nice!");
        assert_eq!(parsed.source, "vi");

        // explicit sl: response is a flat list and the source is the one we asked for
        let parsed = TranslationService::parse_clients5(r#"["I'm learning.\nIt is nice!"]"#, "vi").unwrap();
        assert_eq!(parsed.text, "I'm learning.\nIt is nice!");
        assert_eq!(parsed.source, "vi");
        assert!(TranslationService::parse_clients5(r#"["x"]"#, "auto").is_err());

        // Block page (HTML) must be an error, not a panic
        assert!(TranslationService::parse_clients5("<html>Sorry...</html>", "auto").is_err());
    }

    #[test]
    fn test_parse_fallback() {
        let body = r#"{"sentences":[{"trans":"I'm learning.\n","orig":"a"},{"trans":"It is nice!","orig":"b"}],"src":"vi"}"#;
        let parsed = TranslationService::parse_fallback(body).unwrap();
        assert_eq!(parsed.text, "I'm learning.\nIt is nice!");
        assert_eq!(parsed.source, "vi");
        assert!(TranslationService::parse_fallback("<html>Sorry...</html>").is_err());
    }

    /// Hits the real Google endpoints. Run with: cargo test live_ -- --ignored --nocapture
    #[tokio::test]
    #[ignore]
    async fn live_translate_smart_routing() {
        let service = TranslationService::default();
        for (text, expected_source, expected_target) in [
            ("Tôi đang học lập trình.\nHôm nay trời đẹp quá!", "vi", "en"),
            ("How are you today?", "en", "vi"),
            ("今日はいい天気ですね", "ja", "vi"),
        ] {
            let r = service.translate_smart(text, "vi", "en").await;
            println!("{} -> {} | {}", r.smart_routing, r.translated_text.replace('\n', "\\n"), r.duration_ms);
            assert!(r.is_success, "{:?}", r.error_message);
            assert_eq!(r.source_language, expected_source);
            assert_eq!(r.target_language, expected_target);
            assert!(!r.translated_text.is_empty());
        }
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
