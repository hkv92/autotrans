/// Centralized error handling for the application
///
/// Provides custom error types with better context and user-friendly messages.
/// Learned from voicetypr error handling patterns.
use thiserror::Error;

/// Application-level errors with context
#[derive(Debug, Error)]
#[allow(dead_code)]
pub enum AppError {
    /// Settings-related errors
    #[error("Settings error: {0}")]
    Settings(String),

    /// Store/persistence errors
    #[error("Storage error: {0}")]
    Storage(String),

    /// Encryption/decryption errors
    #[error("Security error: {0}")]
    Security(String),

    /// Translation API errors
    #[error("Translation failed: {0}")]
    Translation(String),

    /// License/trial errors
    #[error("License error: {0}")]
    License(String),

    /// Hotkey registration errors
    #[error("Hotkey error: {0}")]
    Hotkey(String),

    /// Clipboard errors
    #[error("Clipboard error: {0}")]
    Clipboard(String),

    /// Window management errors
    #[error("Window error: {0}")]
    Window(String),

    /// Validation errors
    #[error("Validation failed: {0}")]
    Validation(String),

    /// IO errors
    #[error("IO error: {0}")]
    Io(#[from] std::io::Error),

    /// Serialization errors
    #[error("Serialization error: {0}")]
    Serialization(#[from] serde_json::Error),

    /// Generic errors with context
    #[error("{context}: {source}")]
    WithContext {
        context: String,
        source: Box<dyn std::error::Error + Send + Sync>,
    },
}

#[allow(dead_code)]
impl AppError {
    /// Add context to an error
    pub fn context<E>(error: E, context: impl Into<String>) -> Self
    where
        E: std::error::Error + Send + Sync + 'static,
    {
        AppError::WithContext {
            context: context.into(),
            source: Box::new(error),
        }
    }

    /// Convert to user-friendly message (hides implementation details)
    pub fn user_message(&self) -> String {
        match self {
            AppError::Settings(_) => {
                "Failed to load or save settings. Please check your configuration.".to_string()
            }
            AppError::Storage(_) => {
                "Failed to access storage. Please check file permissions.".to_string()
            }
            AppError::Security(_) => {
                "Security operation failed. Your data may be corrupted.".to_string()
            }
            AppError::Translation(_) => {
                "Translation service unavailable. Please check your internet connection."
                    .to_string()
            }
            AppError::License(_) => {
                "License validation failed. Please check your license key.".to_string()
            }
            AppError::Hotkey(_) => {
                "Hotkey registration failed. The key combination may be in use.".to_string()
            }
            AppError::Clipboard(_) => "Clipboard operation failed. Please try again.".to_string(),
            AppError::Window(_) => {
                "Window operation failed. Please restart the application.".to_string()
            }
            AppError::Validation(msg) => format!("Invalid input: {}", msg),
            AppError::Io(_) => {
                "File operation failed. Please check permissions and disk space.".to_string()
            }
            AppError::Serialization(_) => {
                "Data format error. Your data may be corrupted.".to_string()
            }
            AppError::WithContext { context, .. } => context.clone(),
        }
    }

    /// Check if error is recoverable
    pub fn is_recoverable(&self) -> bool {
        match self {
            AppError::Settings(_) => true,        // Can fallback to defaults
            AppError::Storage(_) => true,         // Can retry or use cache
            AppError::Security(_) => false,       // Corruption is serious
            AppError::Translation(_) => true,     // Can retry or use cache
            AppError::License(_) => false,        // License issues need user action
            AppError::Hotkey(_) => true,          // Can try different key
            AppError::Clipboard(_) => true,       // Transient issue
            AppError::Window(_) => true,          // Can retry
            AppError::Validation(_) => true,      // User can correct input
            AppError::Io(_) => true,              // Can retry
            AppError::Serialization(_) => false,  // Data corruption
            AppError::WithContext { .. } => true, // Assume recoverable
        }
    }
}

/// Result type alias for application errors
#[allow(dead_code)]
pub type AppResult<T> = Result<T, AppError>;

/// Extension trait for Results to add context
#[allow(dead_code)]
pub trait ResultExt<T> {
    fn context(self, context: impl Into<String>) -> AppResult<T>;
    fn with_context<F>(self, f: F) -> AppResult<T>
    where
        F: FnOnce() -> String;
}

impl<T, E> ResultExt<T> for Result<T, E>
where
    E: std::error::Error + Send + Sync + 'static,
{
    fn context(self, context: impl Into<String>) -> AppResult<T> {
        self.map_err(|e| AppError::context(e, context))
    }

    fn with_context<F>(self, f: F) -> AppResult<T>
    where
        F: FnOnce() -> String,
    {
        self.map_err(|e| AppError::context(e, f()))
    }
}

/// Helper macro for early return with context
#[macro_export]
macro_rules! bail {
    ($err:expr) => {
        return Err($err.into())
    };
    ($fmt:expr, $($arg:tt)*) => {
        return Err($crate::error::AppError::WithContext {
            context: format!($fmt, $($arg)*),
            source: Box::new(std::io::Error::new(std::io::ErrorKind::Other, "bail")),
        })
    };
}

/// Helper macro for creating errors with context
#[macro_export]
macro_rules! error {
    (Settings, $($arg:tt)*) => {
        $crate::error::AppError::Settings(format!($($arg)*))
    };
    (Storage, $($arg:tt)*) => {
        $crate::error::AppError::Storage(format!($($arg)*))
    };
    (Security, $($arg:tt)*) => {
        $crate::error::AppError::Security(format!($($arg)*))
    };
    (Translation, $($arg:tt)*) => {
        $crate::error::AppError::Translation(format!($($arg)*))
    };
    (License, $($arg:tt)*) => {
        $crate::error::AppError::License(format!($($arg)*))
    };
    (Hotkey, $($arg:tt)*) => {
        $crate::error::AppError::Hotkey(format!($($arg)*))
    };
    (Clipboard, $($arg:tt)*) => {
        $crate::error::AppError::Clipboard(format!($($arg)*))
    };
    (Window, $($arg:tt)*) => {
        $crate::error::AppError::Window(format!($($arg)*))
    };
    (Validation, $($arg:tt)*) => {
        $crate::error::AppError::Validation(format!($($arg)*))
    };
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_error_context() {
        let io_err = std::io::Error::new(std::io::ErrorKind::NotFound, "file not found");
        let app_err = AppError::context(io_err, "Failed to read config");

        assert!(app_err.to_string().contains("Failed to read config"));
    }

    #[test]
    fn test_user_message() {
        let err = AppError::Translation("API timeout".to_string());
        let msg = err.user_message();

        // User message should be friendly, not technical
        assert!(!msg.contains("API"));
        assert!(msg.contains("internet"));
    }

    #[test]
    fn test_recoverable() {
        assert!(AppError::Settings("test".to_string()).is_recoverable());
        assert!(!AppError::Security("test".to_string()).is_recoverable());
    }
}
