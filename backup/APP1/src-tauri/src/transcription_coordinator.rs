use crate::actions::ACTION_MAP;
use crate::managers::audio::AudioRecordingManager;
use crate::managers::model::ModelManager;
use crate::settings::get_settings;
use log::{debug, error, info, warn};
use std::sync::mpsc::{self, Sender};
use std::sync::Arc;
use std::thread;
use std::time::{Duration, Instant};
use tauri::{AppHandle, Manager};

const DEBOUNCE: Duration = Duration::from_millis(30);

/// Commands processed sequentially by the coordinator thread.
enum Command {
    Input {
        binding_id: String,
        hotkey_string: String,
        is_pressed: bool,
        push_to_talk: bool,
    },
    Cancel {
        recording_was_active: bool,
    },
    ProcessingFinished,
    SonioxDone,
}

/// Pipeline lifecycle, owned exclusively by the coordinator thread.
enum Stage {
    Idle,
    Recording(String), // binding_id
    Processing,
    SonioxStreaming,
}

/// Serialises all transcription lifecycle events through a single thread
/// to eliminate race conditions between keyboard shortcuts, signals, and
/// the async transcribe-paste pipeline.
pub struct TranscriptionCoordinator {
    tx: Sender<Command>,
}

pub fn is_transcribe_binding(id: &str) -> bool {
    id == "transcribe" || id == "transcribe_with_post_process"
}

impl TranscriptionCoordinator {
    pub fn new(app: AppHandle) -> Self {
        let (tx, rx) = mpsc::channel();

        thread::spawn(move || {
            let result = std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| {
                let mut stage = Stage::Idle;
                let mut last_press: Option<Instant> = None;
                // Track whether the push-to-talk key is physically held down.
                // OS key-repeat sends pressed=true every ~1s which can re-trigger
                // start() after a spurious SonioxDone resets stage to Idle.
                let mut holding_key = false;

                while let Ok(cmd) = rx.recv() {
                    match cmd {
                        Command::Input {
                            binding_id,
                            hotkey_string,
                            is_pressed,
                            push_to_talk,
                        } => {
                            info!("[Coordinator] Input: binding='{}', pressed={}, push_to_talk={}, stage={}, holding={}", binding_id, is_pressed, push_to_talk, stage_name(&stage), holding_key);

                            // Debounce rapid-fire press events (key repeat / double-tap).
                            // Releases always pass through for push-to-talk.
                            if is_pressed {
                                let now = Instant::now();
                                if last_press.map_or(false, |t| now.duration_since(t) < DEBOUNCE) {
                                    debug!("[Coordinator] Debounced press for '{binding_id}'");
                                    continue;
                                }
                                last_press = Some(now);
                            }

                            if push_to_talk {
                                if is_pressed {
                                    if holding_key {
                                        // Key repeat while already holding — ignore completely.
                                        debug!("[Coordinator] push_to_talk: key repeat ignored (holding=true)");
                                        continue;
                                    }
                                    holding_key = true;
                                    if matches!(stage, Stage::Idle) {
                                        start(&app, &mut stage, &binding_id, &hotkey_string);
                                    } else {
                                        debug!("[Coordinator] push_to_talk: press ignored, stage={}", stage_name(&stage));
                                    }
                                } else {
                                    holding_key = false;
                                    if matches!(&stage, Stage::Recording(id) if id == &binding_id)
                                        || matches!(stage, Stage::SonioxStreaming)
                                    {
                                        stop(&app, &mut stage, &binding_id, &hotkey_string);
                                    } else {
                                        debug!("[Coordinator] push_to_talk: release ignored, stage={}", stage_name(&stage));
                                    }
                                }
                            } else if is_pressed {
                                match &stage {
                                    Stage::Idle => {
                                        start(&app, &mut stage, &binding_id, &hotkey_string);
                                    }
                                    Stage::Recording(id) if id == &binding_id => {
                                        stop(&app, &mut stage, &binding_id, &hotkey_string);
                                    }
                                    Stage::SonioxStreaming => {
                                        stop(&app, &mut stage, &binding_id, &hotkey_string);
                                    }
                                    _ => {
                                        info!("[Coordinator] Ignoring press for '{binding_id}': pipeline busy (stage={})", stage_name(&stage))
                                    }
                                }
                            }
                        }
                        Command::Cancel {
                            recording_was_active,
                        } => {
                            info!("[Coordinator] Cancel: recording_was_active={}, stage={}", recording_was_active, stage_name(&stage));
                            if matches!(stage, Stage::SonioxStreaming) {
                                info!("[Coordinator] Cancel: SonioxStreaming → Idle");
                                stage = Stage::Idle;
                            } else if !matches!(stage, Stage::Processing)
                                && (recording_was_active || matches!(stage, Stage::Recording(_)))
                            {
                                info!("[Coordinator] Cancel: → Idle");
                                stage = Stage::Idle;
                            }
                        }
                        Command::ProcessingFinished => {
                            info!("[Coordinator] ProcessingFinished: stage={} → Idle", stage_name(&stage));
                            stage = Stage::Idle;
                        }
                        Command::SonioxDone => {
                            info!("[Coordinator] SonioxDone: stage={} → Idle", stage_name(&stage));
                            stage = Stage::Idle;
                        }
                    }
                }
                debug!("Transcription coordinator exited");
            }));
            if let Err(e) = result {
                error!("Transcription coordinator panicked: {e:?}");
            }
        });

        Self { tx }
    }

    /// Send a keyboard/signal input event for a transcribe binding.
    /// For signal-based toggles, use `is_pressed: true` and `push_to_talk: false`.
    pub fn send_input(
        &self,
        binding_id: &str,
        hotkey_string: &str,
        is_pressed: bool,
        push_to_talk: bool,
    ) {
        if self
            .tx
            .send(Command::Input {
                binding_id: binding_id.to_string(),
                hotkey_string: hotkey_string.to_string(),
                is_pressed,
                push_to_talk,
            })
            .is_err()
        {
            warn!("Transcription coordinator channel closed");
        }
    }

    pub fn notify_cancel(&self, recording_was_active: bool) {
        if self
            .tx
            .send(Command::Cancel {
                recording_was_active,
            })
            .is_err()
        {
            warn!("Transcription coordinator channel closed");
        }
    }

    pub fn notify_processing_finished(&self) {
        if self.tx.send(Command::ProcessingFinished).is_err() {
            warn!("Transcription coordinator channel closed");
        }
    }

    pub fn notify_soniox_done(&self) {
        if self.tx.send(Command::SonioxDone).is_err() {
            warn!("Transcription coordinator channel closed");
        }
    }
}

fn stage_name(stage: &Stage) -> &'static str {
    match stage {
        Stage::Idle => "Idle",
        Stage::Recording(_) => "Recording",
        Stage::Processing => "Processing",
        Stage::SonioxStreaming => "SonioxStreaming",
    }
}

fn is_cloud_model(app: &AppHandle) -> bool {
    let model_id = get_settings(app).selected_model;
    let is_cloud = app.try_state::<Arc<ModelManager>>()
        .and_then(|mm| mm.get_model_info(&model_id))
        .map_or(false, |m| m.is_cloud);
    info!("[Coordinator] is_cloud_model: model_id='{}', is_cloud={}", model_id, is_cloud);
    is_cloud
}

fn start(app: &AppHandle, stage: &mut Stage, binding_id: &str, hotkey_string: &str) {
    info!("[Coordinator] start() called: binding='{}', hotkey='{}'", binding_id, hotkey_string);
    let cloud = is_cloud_model(app);

    let action_key = if cloud { "soniox" } else { binding_id };
    info!("[Coordinator] start() action_key='{}'", action_key);
    let Some(action) = ACTION_MAP.get(action_key) else {
        warn!("[Coordinator] No action in ACTION_MAP for '{action_key}'");
        return;
    };
    info!("[Coordinator] start() calling action.start()");
    action.start(app, binding_id, hotkey_string);

    if cloud {
        info!("[Coordinator] start() → stage = SonioxStreaming");
        *stage = Stage::SonioxStreaming;
    } else if app
        .try_state::<Arc<AudioRecordingManager>>()
        .map_or(false, |a| a.is_recording())
    {
        info!("[Coordinator] start() → stage = Recording('{}')", binding_id);
        *stage = Stage::Recording(binding_id.to_string());
    } else {
        info!("[Coordinator] Start for '{binding_id}' did not begin recording; staying idle");
    }
}

fn stop(app: &AppHandle, stage: &mut Stage, binding_id: &str, hotkey_string: &str) {
    let cloud = matches!(stage, Stage::SonioxStreaming);
    info!("[Coordinator] stop() called: binding='{}', cloud={}, stage={}", binding_id, cloud, stage_name(stage));

    let action_key = if cloud { "soniox" } else { binding_id };
    let Some(action) = ACTION_MAP.get(action_key) else {
        warn!("[Coordinator] No action in ACTION_MAP for '{action_key}'");
        return;
    };
    info!("[Coordinator] stop() calling action.stop()");
    action.stop(app, binding_id, hotkey_string);

    if !cloud {
        info!("[Coordinator] stop() → stage = Processing");
        *stage = Stage::Processing;
    } else {
        // Move to Processing so further key-release events are ignored
        // (the coordinator will return to Idle when SonioxDone arrives).
        info!("[Coordinator] stop() → stage = Processing (awaiting SonioxDone)");
        *stage = Stage::Processing;
    }
}
