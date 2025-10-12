using System.Collections.Generic;
using Newtonsoft.Json;

namespace cutV.Models.CapCut
{
    /// <summary>
    /// Model for CapCut draft_content.json
    /// </summary>
    public class DraftContent
    {
        [JsonProperty("canvas_config")]
        public CanvasConfig CanvasConfig { get; set; } = new CanvasConfig();

        [JsonProperty("color_space")]
        public int ColorSpace { get; set; } = -1;

        [JsonProperty("config")]
        public DraftConfig Config { get; set; } = new DraftConfig();

        [JsonProperty("cover")]
        public object? Cover { get; set; }

        [JsonProperty("create_time")]
        public long CreateTime { get; set; }

        [JsonProperty("draft_type")]
        public string DraftType { get; set; } = "video";

        [JsonProperty("duration")]
        public long Duration { get; set; }

        [JsonProperty("extra_info")]
        public object? ExtraInfo { get; set; }

        [JsonProperty("fps")]
        public double Fps { get; set; } = 24.0;

        [JsonProperty("free_render_index_mode_on")]
        public bool FreeRenderIndexModeOn { get; set; }

        [JsonProperty("function_assistant_info")]
        public FunctionAssistantInfo FunctionAssistantInfo { get; set; } = new FunctionAssistantInfo();

        [JsonProperty("group_container")]
        public object? GroupContainer { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("is_drop_frame_timecode")]
        public bool IsDropFrameTimecode { get; set; }

        [JsonProperty("keyframe_graph_list")]
        public List<object> KeyframeGraphList { get; set; } = new List<object>();

        [JsonProperty("keyframes")]
        public Keyframes Keyframes { get; set; } = new Keyframes();

        [JsonProperty("last_modified_platform")]
        public Platform LastModifiedPlatform { get; set; } = new Platform();

        [JsonProperty("lyrics_effects")]
        public List<object> LyricsEffects { get; set; } = new List<object>();

        [JsonProperty("materials")]
        public Materials Materials { get; set; } = new Materials();

        [JsonProperty("mutable_config")]
        public object? MutableConfig { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("new_version")]
        public string NewVersion { get; set; } = "144.0.0";

        [JsonProperty("path")]
        public string Path { get; set; } = string.Empty;

        [JsonProperty("platform")]
        public Platform Platform { get; set; } = new Platform();

        [JsonProperty("relationships")]
        public List<object> Relationships { get; set; } = new List<object>();

        [JsonProperty("render_index_track_mode_on")]
        public bool RenderIndexTrackModeOn { get; set; } = true;

        [JsonProperty("retouch_cover")]
        public object? RetouchCover { get; set; }

        [JsonProperty("smart_ads_info")]
        public SmartAdsInfo SmartAdsInfo { get; set; } = new SmartAdsInfo();

        [JsonProperty("source")]
        public string Source { get; set; } = "default";

        [JsonProperty("static_cover_image_path")]
        public string StaticCoverImagePath { get; set; } = string.Empty;

        [JsonProperty("time_marks")]
        public object? TimeMarks { get; set; }

        [JsonProperty("tracks")]
        public List<Track> Tracks { get; set; } = new List<Track>();

        [JsonProperty("uneven_animation_template_info")]
        public UnevenAnimationTemplateInfo UnevenAnimationTemplateInfo { get; set; } = new UnevenAnimationTemplateInfo();

        [JsonProperty("update_time")]
        public long UpdateTime { get; set; }

        [JsonProperty("version")]
        public int Version { get; set; } = 360000;
    }

    public class CanvasConfig
    {
        [JsonProperty("background")]
        public object? Background { get; set; }

        [JsonProperty("height")]
        public int Height { get; set; } = 1080;

        [JsonProperty("ratio")]
        public string Ratio { get; set; } = "original";

        [JsonProperty("width")]
        public int Width { get; set; } = 1920;
    }

    public class DraftConfig
    {
        [JsonProperty("adjust_max_index")]
        public int AdjustMaxIndex { get; set; } = 1;

        [JsonProperty("attachment_info")]
        public List<object> AttachmentInfo { get; set; } = new List<object>();

        [JsonProperty("combination_max_index")]
        public int CombinationMaxIndex { get; set; } = 1;

        [JsonProperty("export_range")]
        public object? ExportRange { get; set; }

        [JsonProperty("extract_audio_last_index")]
        public int ExtractAudioLastIndex { get; set; } = 1;

        [JsonProperty("lyrics_recognition_id")]
        public string LyricsRecognitionId { get; set; } = string.Empty;

        [JsonProperty("lyrics_sync")]
        public bool LyricsSync { get; set; } = true;

        [JsonProperty("lyrics_taskinfo")]
        public List<object> LyricsTaskinfo { get; set; } = new List<object>();

        [JsonProperty("maintrack_adsorb")]
        public bool MaintrackAdsorb { get; set; } = true;

        [JsonProperty("material_save_mode")]
        public int MaterialSaveMode { get; set; }

        [JsonProperty("multi_language_current")]
        public string MultiLanguageCurrent { get; set; } = "none";

        [JsonProperty("multi_language_list")]
        public List<object> MultiLanguageList { get; set; } = new List<object>();

        [JsonProperty("multi_language_main")]
        public string MultiLanguageMain { get; set; } = "none";

        [JsonProperty("multi_language_mode")]
        public string MultiLanguageMode { get; set; } = "none";

        [JsonProperty("original_sound_last_index")]
        public int OriginalSoundLastIndex { get; set; } = 1;

        [JsonProperty("record_audio_last_index")]
        public int RecordAudioLastIndex { get; set; } = 1;

        [JsonProperty("sticker_max_index")]
        public int StickerMaxIndex { get; set; } = 1;

        [JsonProperty("subtitle_keywords_config")]
        public object? SubtitleKeywordsConfig { get; set; }

        [JsonProperty("subtitle_recognition_id")]
        public string SubtitleRecognitionId { get; set; } = string.Empty;

        [JsonProperty("subtitle_sync")]
        public bool SubtitleSync { get; set; } = true;

        [JsonProperty("subtitle_taskinfo")]
        public List<object> SubtitleTaskinfo { get; set; } = new List<object>();

        [JsonProperty("system_font_list")]
        public List<object> SystemFontList { get; set; } = new List<object>();

        [JsonProperty("use_float_render")]
        public bool UseFloatRender { get; set; }

        [JsonProperty("video_mute")]
        public bool VideoMute { get; set; }

        [JsonProperty("zoom_info_params")]
        public object? ZoomInfoParams { get; set; }
    }

    public class FunctionAssistantInfo
    {
        [JsonProperty("audio_noise_segid_list")]
        public List<object> AudioNoiseSegidList { get; set; } = new List<object>();

        [JsonProperty("auto_adjust")]
        public bool AutoAdjust { get; set; }

        [JsonProperty("auto_adjust_fixed")]
        public bool AutoAdjustFixed { get; set; }

        [JsonProperty("auto_adjust_fixed_value")]
        public double AutoAdjustFixedValue { get; set; } = 50.0;

        [JsonProperty("auto_adjust_segid_list")]
        public List<object> AutoAdjustSegidList { get; set; } = new List<object>();

        [JsonProperty("auto_caption")]
        public bool AutoCaption { get; set; }

        [JsonProperty("auto_caption_segid_list")]
        public List<object> AutoCaptionSegidList { get; set; } = new List<object>();

        [JsonProperty("auto_caption_template_id")]
        public string AutoCaptionTemplateId { get; set; } = string.Empty;

        [JsonProperty("caption_opt")]
        public bool CaptionOpt { get; set; }

        [JsonProperty("caption_opt_segid_list")]
        public List<object> CaptionOptSegidList { get; set; } = new List<object>();

        [JsonProperty("color_correction")]
        public bool ColorCorrection { get; set; }

        [JsonProperty("color_correction_fixed")]
        public bool ColorCorrectionFixed { get; set; }

        [JsonProperty("color_correction_fixed_value")]
        public double ColorCorrectionFixedValue { get; set; } = 50.0;

        [JsonProperty("color_correction_segid_list")]
        public List<object> ColorCorrectionSegidList { get; set; } = new List<object>();

        [JsonProperty("deflicker_segid_list")]
        public List<object> DeflickerSegidList { get; set; } = new List<object>();

        [JsonProperty("enhance_quality")]
        public bool EnhanceQuality { get; set; }

        [JsonProperty("enhance_quality_fixed")]
        public bool EnhanceQualityFixed { get; set; }

        [JsonProperty("enhance_quality_segid_list")]
        public List<object> EnhanceQualitySegidList { get; set; } = new List<object>();

        [JsonProperty("enhance_voice_segid_list")]
        public List<object> EnhanceVoiceSegidList { get; set; } = new List<object>();

        [JsonProperty("enhande_voice")]
        public bool EnhandeVoice { get; set; }

        [JsonProperty("enhande_voice_fixed")]
        public bool EnhandeVoiceFixed { get; set; }

        [JsonProperty("eye_correction")]
        public bool EyeCorrection { get; set; }

        [JsonProperty("eye_correction_segid_list")]
        public List<object> EyeCorrectionSegidList { get; set; } = new List<object>();

        [JsonProperty("fixed_rec_applied")]
        public bool FixedRecApplied { get; set; }

        [JsonProperty("fps")]
        public FpsInfo Fps { get; set; } = new FpsInfo();

        [JsonProperty("normalize_loudness")]
        public bool NormalizeLoudness { get; set; }

        [JsonProperty("normalize_loudness_audio_denoise_segid_list")]
        public List<object> NormalizeLoudnessAudioDenoiseSegidList { get; set; } = new List<object>();

        [JsonProperty("normalize_loudness_fixed")]
        public bool NormalizeLoudnessFixed { get; set; }

        [JsonProperty("normalize_loudness_segid_list")]
        public List<object> NormalizeLoudnessSegidList { get; set; } = new List<object>();

        [JsonProperty("retouch")]
        public bool Retouch { get; set; }

        [JsonProperty("retouch_fixed")]
        public bool RetouchFixed { get; set; }

        [JsonProperty("retouch_segid_list")]
        public List<object> RetouchSegidList { get; set; } = new List<object>();

        [JsonProperty("smart_rec_applied")]
        public bool SmartRecApplied { get; set; }

        [JsonProperty("smart_segid_list")]
        public List<object> SmartSegidList { get; set; } = new List<object>();

        [JsonProperty("smooth_slow_motion")]
        public bool SmoothSlowMotion { get; set; }

        [JsonProperty("smooth_slow_motion_fixed")]
        public bool SmoothSlowMotionFixed { get; set; }

        [JsonProperty("video_noise_segid_list")]
        public List<object> VideoNoiseSegidList { get; set; } = new List<object>();
    }

    public class FpsInfo
    {
        [JsonProperty("den")]
        public int Den { get; set; } = 1;

        [JsonProperty("num")]
        public int Num { get; set; }
    }
}
