/// Structured logging utilities
/// Provides context-aware logging for better debugging
use std::collections::HashMap;

/// Log with additional context key-value pairs
pub fn log_with_context(level: log::Level, message: &str, context: &[(&str, &str)]) {
    let context_str: Vec<String> = context
        .iter()
        .map(|(k, v)| format!("{}={}", k, v))
        .collect();

    let context_combined = if !context_str.is_empty() {
        format!(" [{}]", context_str.join(", "))
    } else {
        String::new()
    };

    log::log!(level, "{}{}", message, context_combined);
}

/// Log operation start
pub fn log_start(operation: &str) {
    log::info!("▶️  {} - START", operation);
}

/// Log operation completion with duration
pub fn log_complete(operation: &str, duration_ms: u64) {
    log::info!("✅ {} - COMPLETE ({}ms)", operation, duration_ms);
}

/// Log operation failure
pub fn log_failed(operation: &str, error: &str) {
    log::error!("❌ {} - FAILED: {}", operation, error);
}

/// Log lifecycle event (startup, shutdown, etc.)
#[allow(dead_code)]
pub fn log_lifecycle_event(event: &str, version: Option<&str>, details: Option<&str>) {
    let mut context = Vec::new();
    if let Some(v) = version {
        context.push(("version", v));
    }
    if let Some(d) = details {
        context.push(("details", d));
    }
    log_with_context(log::Level::Info, &format!("🔄 {}", event), &context);
}

/// Log file operation (read, write, delete)
#[allow(dead_code)]
pub fn log_file_operation(
    op: &str,
    path: &str,
    success: bool,
    size: Option<usize>,
    error: Option<&str>,
) {
    let size_str = size.map(|s| s.to_string());

    let mut context = Vec::new();
    context.push(("op", op));
    context.push(("path", path));

    if let Some(ref s) = size_str {
        context.push(("size", s.as_str()));
    }

    if success {
        log_with_context(log::Level::Info, "📁 File operation succeeded", &context);
    } else {
        if let Some(e) = error {
            let mut err_context = context.clone();
            err_context.push(("error", e));
            log_with_context(log::Level::Error, "📁 File operation failed", &err_context);
        }
    }
}

/// Performance metrics tracker
pub struct PerfTracker {
    operation: String,
    context: HashMap<String, String>,
    start_time: std::time::Instant,
}

impl PerfTracker {
    pub fn new(operation: &str) -> Self {
        log_start(operation);
        Self {
            operation: operation.to_string(),
            context: HashMap::new(),
            start_time: std::time::Instant::now(),
        }
    }

    pub fn with_context(mut self, key: &str, value: &str) -> Self {
        self.context.insert(key.to_string(), value.to_string());
        self
    }

    pub fn complete(self) {
        let duration_ms = self.start_time.elapsed().as_millis() as u64;

        if !self.context.is_empty() {
            let context: Vec<(&str, &str)> = self
                .context
                .iter()
                .map(|(k, v)| (k.as_str(), v.as_str()))
                .collect();
            log_with_context(
                log::Level::Info,
                &format!("✅ {} - COMPLETE ({}ms)", self.operation, duration_ms),
                &context,
            );
        } else {
            log_complete(&self.operation, duration_ms);
        }
    }

    #[allow(dead_code)]
    pub fn fail(self, error: &str) {
        log_failed(&self.operation, error);
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_log_with_context() {
        log_with_context(
            log::Level::Debug,
            "Test message",
            &[("key1", "value1"), ("key2", "value2")],
        );
    }

    #[test]
    fn test_perf_tracker() {
        let tracker = PerfTracker::new("test_operation")
            .with_context("user", "test_user")
            .with_context("action", "test_action");

        std::thread::sleep(std::time::Duration::from_millis(10));
        tracker.complete();
    }
}
