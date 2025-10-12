using System.Collections.Generic;
using Newtonsoft.Json;

namespace cutV.Models.CapCut
{
    public class Keyframes
    {
        [JsonProperty("adjusts")]
        public List<object> Adjusts { get; set; } = new List<object>();

        [JsonProperty("audios")]
        public List<object> Audios { get; set; } = new List<object>();

        [JsonProperty("effects")]
        public List<object> Effects { get; set; } = new List<object>();

        [JsonProperty("filters")]
        public List<object> Filters { get; set; } = new List<object>();

        [JsonProperty("handwrites")]
        public List<object> Handwrites { get; set; } = new List<object>();

        [JsonProperty("stickers")]
        public List<object> Stickers { get; set; } = new List<object>();

        [JsonProperty("texts")]
        public List<object> Texts { get; set; } = new List<object>();

        [JsonProperty("videos")]
        public List<object> Videos { get; set; } = new List<object>();
    }

    public class Platform
    {
        [JsonProperty("app_id")]
        public int AppId { get; set; } = 359289;

        [JsonProperty("app_source")]
        public string AppSource { get; set; } = "cc";

        [JsonProperty("app_version")]
        public string AppVersion { get; set; } = "7.1.0";

        [JsonProperty("device_id")]
        public string DeviceId { get; set; } = "cd948eacabff45194ad4747ff927f57d";

        [JsonProperty("hard_disk_id")]
        public string HardDiskId { get; set; } = "eb4c649b14ef4dfb1fa8c754d066a924";

        [JsonProperty("mac_address")]
        public string MacAddress { get; set; } = "1f85af5ade9f28781d0d99369bfdefda,ee91d658f917de38704c89ffe454377e,bc512905f212587224e4e6d3ff3d8801";

        [JsonProperty("os")]
        public string Os { get; set; } = "windows";

        [JsonProperty("os_version")]
        public string OsVersion { get; set; } = "10.0.26100";
    }

    public class Materials
    {
        [JsonProperty("ai_translates")]
        public List<object> AiTranslates { get; set; } = new List<object>();

        [JsonProperty("audio_balances")]
        public List<object> AudioBalances { get; set; } = new List<object>();

        [JsonProperty("audio_effects")]
        public List<object> AudioEffects { get; set; } = new List<object>();

        [JsonProperty("audio_fades")]
        public List<object> AudioFades { get; set; } = new List<object>();

        [JsonProperty("audio_pannings")]
        public List<object> AudioPannings { get; set; } = new List<object>();

        [JsonProperty("audio_track_indexes")]
        public List<object> AudioTrackIndexes { get; set; } = new List<object>();

        [JsonProperty("audios")]
        public List<AudioMaterial> Audios { get; set; } = new List<AudioMaterial>();

        [JsonProperty("beats")]
        public List<object> Beats { get; set; } = new List<object>();

        [JsonProperty("canvases")]
        public List<object> Canvases { get; set; } = new List<object>();

        [JsonProperty("chromas")]
        public List<object> Chromas { get; set; } = new List<object>();

        [JsonProperty("color_curves")]
        public List<object> ColorCurves { get; set; } = new List<object>();

        [JsonProperty("common_mask")]
        public List<object> CommonMask { get; set; } = new List<object>();

        [JsonProperty("digital_human_model_dressing")]
        public List<object> DigitalHumanModelDressing { get; set; } = new List<object>();

        [JsonProperty("digital_humans")]
        public List<object> DigitalHumans { get; set; } = new List<object>();

        [JsonProperty("drafts")]
        public List<object> Drafts { get; set; } = new List<object>();

        [JsonProperty("effects")]
        public List<object> Effects { get; set; } = new List<object>();

        [JsonProperty("flowers")]
        public List<object> Flowers { get; set; } = new List<object>();

        [JsonProperty("green_screens")]
        public List<object> GreenScreens { get; set; } = new List<object>();

        [JsonProperty("handwrites")]
        public List<object> Handwrites { get; set; } = new List<object>();

        [JsonProperty("hsl")]
        public List<object> Hsl { get; set; } = new List<object>();

        [JsonProperty("hsl_curves")]
        public List<object> HslCurves { get; set; } = new List<object>();

        [JsonProperty("images")]
        public List<object> Images { get; set; } = new List<object>();

        [JsonProperty("log_color_wheels")]
        public List<object> LogColorWheels { get; set; } = new List<object>();

        [JsonProperty("loudnesses")]
        public List<object> Loudnesses { get; set; } = new List<object>();

        [JsonProperty("manual_beautys")]
        public List<object> ManualBeautys { get; set; } = new List<object>();

        [JsonProperty("manual_deformations")]
        public List<object> ManualDeformations { get; set; } = new List<object>();

        [JsonProperty("material_animations")]
        public List<object> MaterialAnimations { get; set; } = new List<object>();

        [JsonProperty("material_colors")]
        public List<object> MaterialColors { get; set; } = new List<object>();

        [JsonProperty("multi_language_refs")]
        public List<object> MultiLanguageRefs { get; set; } = new List<object>();

        [JsonProperty("placeholder_infos")]
        public List<object> PlaceholderInfos { get; set; } = new List<object>();

        [JsonProperty("placeholders")]
        public List<object> Placeholders { get; set; } = new List<object>();

        [JsonProperty("plugin_effects")]
        public List<object> PluginEffects { get; set; } = new List<object>();

        [JsonProperty("primary_color_wheels")]
        public List<object> PrimaryColorWheels { get; set; } = new List<object>();

        [JsonProperty("realtime_denoises")]
        public List<object> RealtimeDenoises { get; set; } = new List<object>();

        [JsonProperty("shapes")]
        public List<object> Shapes { get; set; } = new List<object>();

        [JsonProperty("smart_crops")]
        public List<object> SmartCrops { get; set; } = new List<object>();

        [JsonProperty("smart_relights")]
        public List<object> SmartRelights { get; set; } = new List<object>();

        [JsonProperty("sound_channel_mappings")]
        public List<object> SoundChannelMappings { get; set; } = new List<object>();

        [JsonProperty("speeds")]
        public List<object> Speeds { get; set; } = new List<object>();

        [JsonProperty("stickers")]
        public List<object> Stickers { get; set; } = new List<object>();

        [JsonProperty("tail_leaders")]
        public List<object> TailLeaders { get; set; } = new List<object>();

        [JsonProperty("text_templates")]
        public List<object> TextTemplates { get; set; } = new List<object>();

        [JsonProperty("texts")]
        public List<TextMaterial> Texts { get; set; } = new List<TextMaterial>();

        [JsonProperty("time_marks")]
        public List<object> TimeMarks { get; set; } = new List<object>();

        [JsonProperty("transitions")]
        public List<object> Transitions { get; set; } = new List<object>();

        [JsonProperty("video_effects")]
        public List<object> VideoEffects { get; set; } = new List<object>();

        [JsonProperty("video_trackings")]
        public List<object> VideoTrackings { get; set; } = new List<object>();

        [JsonProperty("videos")]
        public List<VideoMaterial> Videos { get; set; } = new List<VideoMaterial>();

        [JsonProperty("vocal_beautifys")]
        public List<object> VocalBeautifys { get; set; } = new List<object>();

        [JsonProperty("vocal_separations")]
        public List<object> VocalSeparations { get; set; } = new List<object>();
    }

    public class VideoMaterial
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("path")]
        public string Path { get; set; } = string.Empty;

        [JsonProperty("type")]
        public string Type { get; set; } = "video";

        [JsonProperty("material_name")]
        public string MaterialName { get; set; } = string.Empty;

        [JsonProperty("has_audio")]
        public bool HasAudio { get; set; } = true;

        [JsonProperty("duration")]
        public long Duration { get; set; }

        [JsonProperty("width")]
        public int Width { get; set; } = 1920;

        [JsonProperty("height")]
        public int Height { get; set; } = 1080;

        [JsonProperty("crop")]
        public CropInfo Crop { get; set; } = new CropInfo();

        [JsonProperty("crop_ratio")]
        public string CropRatio { get; set; } = "free";

        [JsonProperty("crop_scale")]
        public double CropScale { get; set; } = 1.0;
    }

    public class AudioMaterial
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("path")]
        public string Path { get; set; } = string.Empty;

        [JsonProperty("type")]
        public string Type { get; set; } = "extract_music";

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("duration")]
        public long Duration { get; set; }
    }

    public class TextMaterial
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("content")]
        public string Content { get; set; } = string.Empty;

        [JsonProperty("type")]
        public string Type { get; set; } = "subtitle";

        [JsonProperty("add_type")]
        public int AddType { get; set; } = 2;

        [JsonProperty("alignment")]
        public int Alignment { get; set; } = 1;

        [JsonProperty("font_path")]
        public string FontPath { get; set; } = "C:/Users/hokha/AppData/Local/CapCut/Apps/7.1.0.2881/Resources/Font/SystemFont/en.ttf";

        [JsonProperty("font_size")]
        public double FontSize { get; set; } = 5.0;

        [JsonProperty("text_color")]
        public string TextColor { get; set; } = "#FFFFFF";

        [JsonProperty("text_alpha")]
        public double TextAlpha { get; set; } = 1.0;

        [JsonProperty("global_alpha")]
        public double GlobalAlpha { get; set; } = 1.0;

        [JsonProperty("has_shadow")]
        public bool HasShadow { get; set; } = false;

        [JsonProperty("line_spacing")]
        public double LineSpacing { get; set; } = 0.02;

        [JsonProperty("letter_spacing")]
        public double LetterSpacing { get; set; } = 0.0;

        [JsonProperty("line_max_width")]
        public double LineMaxWidth { get; set; } = 0.82;
    }

    public class CropInfo
    {
        [JsonProperty("lower_left_x")]
        public double LowerLeftX { get; set; } = 0.0;

        [JsonProperty("lower_left_y")]
        public double LowerLeftY { get; set; } = 1.0;

        [JsonProperty("lower_right_x")]
        public double LowerRightX { get; set; } = 1.0;

        [JsonProperty("lower_right_y")]
        public double LowerRightY { get; set; } = 1.0;

        [JsonProperty("upper_left_x")]
        public double UpperLeftX { get; set; } = 0.0;

        [JsonProperty("upper_left_y")]
        public double UpperLeftY { get; set; } = 0.0;

        [JsonProperty("upper_right_x")]
        public double UpperRightX { get; set; } = 1.0;

        [JsonProperty("upper_right_y")]
        public double UpperRightY { get; set; } = 0.0;
    }

    public class SmartAdsInfo
    {
        [JsonProperty("draft_url")]
        public string DraftUrl { get; set; } = string.Empty;

        [JsonProperty("page_from")]
        public string PageFrom { get; set; } = string.Empty;

        [JsonProperty("routine")]
        public string Routine { get; set; } = string.Empty;
    }

    public class UnevenAnimationTemplateInfo
    {
        [JsonProperty("composition")]
        public string Composition { get; set; } = string.Empty;

        [JsonProperty("content")]
        public string Content { get; set; } = string.Empty;

        [JsonProperty("order")]
        public string Order { get; set; } = string.Empty;

        [JsonProperty("sub_template_info_list")]
        public List<object> SubTemplateInfoList { get; set; } = new List<object>();
    }
}

