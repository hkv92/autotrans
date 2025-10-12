using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using cutV.Models.CapCut;
using Newtonsoft.Json;
using Serilog;

namespace cutV.Services
{
    /// <summary>
    /// Service to create CapCut project files
    /// </summary>
    public class CapCutProjectService
    {
        private readonly ILogger _logger;

        public CapCutProjectService()
        {
            _logger = Log.ForContext<CapCutProjectService>();
        }

        /// <summary>
        /// Create CapCut project with video, audio, and SRT
        /// Returns (success, projectName, projectPath)
        /// </summary>
        public (bool success, string projectName, string projectPath) CreateProject(
            string videoPath,
            string audioPath,
            string srtPath,
            string outputDirectory,
            int projectFps = 24,
            int audioVolumeDb = 0,
            bool includeVideo = true,
            bool includeAudio = true,
            bool includeSrt = true)
        {
            try
            {
                _logger.Information("🎬 CAPCUT: Starting project creation");
                _logger.Information("   Video: {Video} (Include: {IncludeVideo})", videoPath, includeVideo);
                _logger.Information("   Audio: {Audio} (Include: {IncludeAudio})", audioPath, includeAudio);
                _logger.Information("   SRT: {Srt} (Include: {IncludeSrt})", srtPath, includeSrt);
                _logger.Information("   Output: {Output}", outputDirectory);
                _logger.Information("   Project FPS: {Fps}", projectFps);
                _logger.Information("   Audio Volume: {Volume} dB", audioVolumeDb);

                // Validate inputs - chỉ validate file khi checkbox tương ứng được bật
                if (includeVideo && !File.Exists(videoPath))
                {
                    _logger.Error("❌ CAPCUT: Video file not found: {Path}", videoPath);
                    return (false, "", "");
                }

                if (includeAudio && !File.Exists(audioPath))
                {
                    _logger.Error("❌ CAPCUT: Audio file not found: {Path}", audioPath);
                    return (false, "", "");
                }

                if (includeSrt && !File.Exists(srtPath))
                {
                    _logger.Error("❌ CAPCUT: SRT file not found: {Path}", srtPath);
                    return (false, "", "");
                }

                // Create project folder with format "day.month-b1h-audio_filename"
                var now = DateTime.Now;

                // Get audio filename (without extension) for folder name
                string audioFileName = "";
                if (!string.IsNullOrEmpty(audioPath) && File.Exists(audioPath))
                {
                    audioFileName = Path.GetFileNameWithoutExtension(audioPath);
                }
                else
                {
                    // Fallback to timestamp if no audio file
                    audioFileName = $"{now.Hour:D2}{now.Minute:D2}";
                }

                var folderName = $"{now.Day}.{now.Month}-b1h-{audioFileName}";
                var targetDir = Path.Combine(outputDirectory, folderName);

                // Check if folder already exists
                if (Directory.Exists(targetDir))
                {
                    _logger.Warning("⚠️ CAPCUT: Project folder already exists: {FolderName}", folderName);
                    return (false, folderName, targetDir); // Return false to indicate project already exists
                }

                _logger.Information("📁 CAPCUT: Creating project folder: {FolderName}", Path.GetFileName(targetDir));
                Directory.CreateDirectory(targetDir);

                // Load template dựa trên checkbox
                _logger.Debug("📄 CAPCUT: Loading template...");
                var templateJson = GetTemplateJson(includeVideo, includeAudio, includeSrt);

                if (string.IsNullOrEmpty(templateJson))
                {
                    _logger.Error("❌ CAPCUT: Failed to load template");
                    return (false, "", "");
                }

                var draft = Newtonsoft.Json.Linq.JObject.Parse(templateJson);

                // Modify draft with video/audio/srt
                ModifyDraftContent(draft, videoPath, audioPath, srtPath, projectFps, audioVolumeDb, includeVideo, includeAudio, includeSrt);

                var contentPath = Path.Combine(targetDir, "draft_content.json");
                File.WriteAllText(contentPath, draft.ToString(Formatting.None), Encoding.UTF8);

                // Log final duration value in JSON
                var finalDuration = draft["duration"]?.ToString();
                _logger.Information("✅ CAPCUT: Created draft_content.json with duration = {Duration}", finalDuration);

                // Create draft_meta_info.json
                var metaInfo = CreateDraftMetaInfo(videoPath, audioPath, srtPath, targetDir);
                var metaJson = JsonConvert.SerializeObject(metaInfo, Formatting.None);
                var metaPath = Path.Combine(targetDir, "draft_meta_info.json");
                File.WriteAllText(metaPath, metaJson, Encoding.UTF8);
                _logger.Information("✅ CAPCUT: Created draft_meta_info.json");

                var projectName = Path.GetFileName(targetDir);
                _logger.Information("🎉 CAPCUT: Project created successfully at: {Path}", targetDir);
                return (true, projectName, targetDir);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ CAPCUT: Error creating project");
                return (false, "", "");
            }
        }

        private void ModifyDraftContent(Newtonsoft.Json.Linq.JObject draft, string videoPath, string audioPath, string srtPath, int projectFps, int audioVolumeDb, bool includeVideo, bool includeAudio, bool includeSrt)
        {
            _logger.Information("🔧 CAPCUT: Modifying draft_content with video/audio/srt");

            // Tính volume từ dB: volume = 10^(dB/20)
            double volumeMultiplier = Math.Pow(10.0, audioVolumeDb / 20.0);
            _logger.Information("🔊 CAPCUT: Audio volume: {Db} dB → multiplier = {Multiplier:F4}", audioVolumeDb, volumeMultiplier);

            long videoDuration = 0;
            long audioDuration = 0;
            long projectDuration = 0;

            // Tính duration dựa trên checkbox
            if (includeVideo)
            {
                videoDuration = GetVideoDuration(videoPath, projectFps);
                projectDuration = videoDuration;
                _logger.Information("⏱️ CAPCUT: Video duration = {VideoMicroseconds} μs ({VideoSeconds} seconds)",
                    videoDuration, videoDuration / 1_000_000.0);
            }

            // Kiểm tra xem có audio riêng không (không phải video)
            bool hasSeparateAudio = includeAudio &&
                                     !string.IsNullOrEmpty(audioPath) &&
                                     File.Exists(audioPath) &&
                                     !audioPath.Equals(videoPath, StringComparison.OrdinalIgnoreCase);

            if (hasSeparateAudio)
            {
                audioDuration = GetAudioDuration(audioPath);
                projectDuration = Math.Max(projectDuration, audioDuration); // Duration = MAX(video, audio)
                _logger.Information("⏱️ CAPCUT: Audio duration = {AudioMicroseconds} μs ({AudioSeconds} seconds)",
                    audioDuration, audioDuration / 1_000_000.0);
                _logger.Information("⏱️ CAPCUT: Project duration = MAX(video, audio) = {ProjectMicroseconds} μs",
                    projectDuration);
            }

            // Parse SRT file (only if includeSrt is true)
            var srtEntries = new List<SrtEntry>();
            var textIds = new List<string>();
            var animationIds = new List<string>();

            if (includeSrt && !string.IsNullOrEmpty(srtPath) && File.Exists(srtPath))
            {
                srtEntries = ParseSrt(srtPath);
                _logger.Information("📝 CAPCUT: Parsed {Count} SRT entries", srtEntries.Count);

                // Tính duration từ SRT nếu chỉ có SRT (không có video/audio)
                if (!includeVideo && !includeAudio && srtEntries.Count > 0)
                {
                    var lastEntry = srtEntries[srtEntries.Count - 1];
                    projectDuration = (long)(lastEntry.EndTime.TotalSeconds * 1_000_000);
                    _logger.Information("⏱️ CAPCUT: SRT-only mode - Duration from last subtitle = {Duration} μs ({Seconds} seconds)",
                        projectDuration, projectDuration / 1_000_000.0);
                }

                // Ensure material_animations array exists
                if (draft["materials"]["material_animations"] == null)
                {
                    _logger.Warning("⚠️ CAPCUT: material_animations is null, creating new array");
                    draft["materials"]["material_animations"] = new Newtonsoft.Json.Linq.JArray();
                }

                // Create text materials and animations
                foreach (var entry in srtEntries)
                {
                    var textId = GenerateUuid();
                    var animationId = GenerateUuid();
                    textIds.Add(textId);
                    animationIds.Add(animationId);

                    // Add text material
                    var textMaterial = new Newtonsoft.Json.Linq.JObject
                    {
                        ["id"] = textId,
                        ["type"] = "subtitle",
                        ["add_type"] = 2,
                        ["alignment"] = 1,
                        ["content"] = CreateTextContent(entry.Text),
                        ["font_path"] = "C:/Users/hokha/AppData/Local/CapCut/Apps/7.1.0.2881/Resources/Font/SystemFont/en.ttf",
                        ["font_size"] = 5.0,
                        ["text_color"] = "#FFFFFF",
                        ["text_alpha"] = 1.0,
                        ["global_alpha"] = 1.0,
                        ["has_shadow"] = false,
                        ["line_spacing"] = 0.02,
                        ["letter_spacing"] = 0.0
                    };
                    ((Newtonsoft.Json.Linq.JArray)draft["materials"]["texts"]).Add(textMaterial);

                    // Add material animation
                    var animation = new Newtonsoft.Json.Linq.JObject
                    {
                        ["id"] = animationId,
                        ["type"] = "sticker_animation",
                        ["animations"] = new Newtonsoft.Json.Linq.JArray(),
                        ["multi_language_current"] = "none"
                    };
                    ((Newtonsoft.Json.Linq.JArray)draft["materials"]["material_animations"]).Add(animation);
                }

                _logger.Information("📝 CAPCUT: Created {Count} text materials and animations", srtEntries.Count);
            }
            else if (includeSrt)
            {
                _logger.Warning("⚠️ CAPCUT: SRT enabled but file not found or invalid: {Path}", srtPath);
            }
            else
            {
                _logger.Information("⏭️ CAPCUT: SRT disabled by checkbox");
            }

            // Update project ID and timestamps
            draft["id"] = GenerateUuid();
            var currentTimeMs = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            draft["create_time"] = currentTimeMs;
            draft["update_time"] = currentTimeMs;
            draft["duration"] = projectDuration; // Dùng projectDuration (từ video/audio/srt)

            _logger.Information("✅ CAPCUT: Set draft duration to {Duration} μs ({Seconds} seconds)",
                projectDuration, projectDuration / 1_000_000.0);

            // CHỈ TẠO VIDEO MATERIAL KHI CÓ VIDEO
            string videoId = null;
            if (includeVideo)
            {
                _logger.Information("🎬 CAPCUT: Creating video material");
                videoId = GenerateUuid();
                var videoMaterial = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""aigc_history_id"": """",
                    ""aigc_item_id"": """",
                    ""aigc_type"": ""none"",
                    ""audio_fade"": null,
                    ""beauty_body_preset_id"": """",
                    ""beauty_face_auto_preset"": {{
                        ""name"": """",
                        ""preset_id"": """",
                        ""rate_map"": """",
                        ""scene"": """"
                    }},
                    ""beauty_face_auto_preset_infos"": [],
                    ""beauty_face_preset_infos"": [],
                    ""cartoon_path"": """",
                    ""category_id"": """",
                    ""category_name"": ""local"",
                    ""check_flag"": 62978047,
                    ""content_feature_info"": null,
                    ""crop"": {{
                        ""lower_left_x"": 0.0,
                        ""lower_left_y"": 1.0,
                        ""lower_right_x"": 1.0,
                        ""lower_right_y"": 1.0,
                        ""upper_left_x"": 0.0,
                        ""upper_left_y"": 0.0,
                        ""upper_right_x"": 1.0,
                        ""upper_right_y"": 0.0
                    }},
                    ""crop_ratio"": ""free"",
                    ""crop_scale"": 1.0,
                    ""duration"": {videoDuration},
                    ""extra_type_option"": 0,
                    ""formula_id"": """",
                    ""freeze"": null,
                    ""has_audio"": true,
                    ""has_sound_separated"": false,
                    ""height"": 1080,
                    ""id"": ""{videoId}"",
                    ""intensifies_audio_path"": """",
                    ""intensifies_path"": """",
                    ""is_ai_generate_content"": false,
                    ""is_copyright"": false,
                    ""is_text_edit_overdub"": false,
                    ""is_unified_beauty_mode"": false,
                    ""live_photo_cover_path"": """",
                    ""live_photo_timestamp"": -1,
                    ""local_id"": """",
                    ""local_material_from"": """",
                    ""local_material_id"": ""{GenerateUuid()}"",
                    ""material_id"": """",
                    ""material_name"": ""{Path.GetFileName(videoPath).Replace("\"", "\\\"")}"",
                    ""material_url"": """",
                    ""matting"": {{
                        ""custom_matting_id"": """",
                        ""enable_matting_stroke"": false,
                        ""expansion"": 0,
                        ""feather"": 0,
                        ""flag"": 0,
                        ""has_use_quick_brush"": false,
                        ""has_use_quick_eraser"": false,
                        ""interactiveTime"": [],
                        ""path"": """",
                        ""reverse"": false,
                        ""strokes"": []
                    }},
                    ""media_path"": """",
                    ""multi_camera_info"": null,
                    ""object_locked"": null,
                    ""origin_material_id"": """",
                    ""path"": ""{videoPath.Replace("\\", "/").Replace("\"", "\\\"")}"",
                    ""picture_from"": ""none"",
                    ""picture_set_category_id"": """",
                    ""picture_set_category_name"": """",
                    ""request_id"": """",
                    ""reverse_intensifies_path"": """",
                    ""reverse_path"": """",
                    ""smart_motion_open_shrink"": false,
                    ""source_platform"": 0,
                    ""stable"": null,
                    ""team_id"": """",
                    ""type"": ""video"",
                    ""video_algorithm"": {{
                        ""algorithms"": [],
                        ""deflicker"": null,
                        ""motion_blur_config"": null,
                        ""noise_reduction"": null,
                        ""path"": """",
                        ""quality_enhance"": null,
                        ""time_range"": null
                    }},
                    ""width"": 1920
                }}");

                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["videos"]).Add(videoMaterial);
                _logger.Information("✅ CAPCUT: Added video material: {VideoName}", Path.GetFileName(videoPath));
            }
            else
            {
                _logger.Information("⏭️ CAPCUT: Skipping video material (no video checkbox)");
            }

            // CHỈ TẠO AUDIO MATERIAL KHI CÓ AUDIO RIÊNG
            string audioId = null;
            if (hasSeparateAudio)
            {
                _logger.Information("🎵 CAPCUT: Creating separate audio material");
                audioId = GenerateUuid();
            var audioMaterial = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                ""ai_music_generate_scene"": 0,
                ""ai_music_type"": 0,
                ""aigc_history_id"": """",
                ""aigc_item_id"": """",
                ""app_id"": 0,
                ""category_id"": """",
                ""category_name"": ""local"",
                ""check_flag"": 1,
                ""cloned_model_type"": """",
                ""copyright_limit_type"": ""none"",
                ""duration"": {audioDuration},
                ""effect_id"": """",
                ""formula_id"": """",
                ""id"": ""{audioId}"",
                ""intensifies_path"": """",
                ""is_ai_clone_tone"": false,
                ""is_ai_clone_tone_post"": false,
                ""is_text_edit_overdub"": false,
                ""is_ugc"": false,
                ""local_material_id"": ""{GenerateUuid()}"",
                ""lyric_type"": 0,
                ""mock_tone_speaker"": """",
                ""moyin_emotion"": """",
                ""music_id"": ""{GenerateUuid()}"",
                ""music_source"": """",
                ""name"": ""{Path.GetFileName(audioPath).Replace("\"", "\\\"")}"",
                ""path"": ""{audioPath.Replace("\\", "/").Replace("\"", "\\\"")}"",
                ""pgc_id"": """",
                ""pgc_name"": """",
                ""query"": """",
                ""request_id"": """",
                ""resource_id"": """",
                ""search_id"": """",
                ""similiar_music_info"": {{
                    ""original_song_id"": """",
                    ""original_song_name"": """"
                }},
                ""sound_separate_type"": """",
                ""source_from"": """",
                ""source_platform"": 0,
                ""team_id"": """",
                ""text_id"": """",
                ""third_resource_id"": """",
                ""tone_category_id"": """",
                ""tone_category_name"": """",
                ""tone_effect_id"": """",
                ""tone_effect_name"": """",
                ""tone_emotion_name_key"": """",
                ""tone_emotion_role"": """",
                ""tone_emotion_scale"": 0.0,
                ""tone_emotion_selection"": """",
                ""tone_emotion_style"": """",
                ""tone_platform"": """",
                ""tone_second_category_id"": """",
                ""tone_second_category_name"": """",
                ""tone_speaker"": """",
                ""tone_speaker_name"": """",
                ""tone_type"": """",
                ""type"": ""extract_music"",
                ""video_id"": """",
                ""wave_points"": []
            }}");

                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["audios"]).Add(audioMaterial);
                _logger.Information("✅ CAPCUT: Added audio material: {AudioName}", Path.GetFileName(audioPath));
            }
            else
            {
                _logger.Information("⏭️ CAPCUT: Skipping audio material (using embedded audio from video)");
            }

            // Create extra materials (phụ trợ) - CHỈ TẠO KHI CÓ VIDEO/AUDIO
            // Khi chỉ có SRT thì KHÔNG TẠO các materials này

            string speedVideoId = null;
            string speedAudioId = null;
            string placeholderVideoId = null;
            string placeholderAudioId = null;
            string soundMappingVideoId = null;
            string soundMappingAudioId = null;
            string vocalSepVideoId = null;
            string vocalSepAudioId = null;
            string beatsId = null;

            // CHỈ TẠO KHI CÓ VIDEO HOẶC AUDIO
            if (includeVideo || includeAudio)
            {
                _logger.Information("🔧 CAPCUT: Creating extra materials (speeds, placeholders, sound_channel_mappings, vocal_separations, beats)");

                // 1. Speeds (2 items: 1 cho video, 1 cho audio)
                speedVideoId = GenerateUuid();
                speedAudioId = GenerateUuid();

                var speedVideo = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""curve_speed"": null,
                    ""id"": ""{speedVideoId}"",
                    ""mode"": 0,
                    ""speed"": 1.0,
                    ""type"": ""speed""
                }}");

                var speedAudio = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""curve_speed"": null,
                    ""id"": ""{speedAudioId}"",
                    ""mode"": 0,
                    ""speed"": 1.0,
                    ""type"": ""speed""
                }}");

                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["speeds"]).Add(speedVideo);
                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["speeds"]).Add(speedAudio);
                _logger.Debug("Added 2 speed materials");

                // 2. Placeholder_infos (2 items: 1 cho video, 1 cho audio)
                placeholderVideoId = GenerateUuid();
                placeholderAudioId = GenerateUuid();

                var placeholderVideo = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""error_path"": """",
                    ""error_text"": """",
                    ""id"": ""{placeholderVideoId}"",
                    ""meta_type"": ""none"",
                    ""res_path"": """",
                    ""res_text"": """",
                    ""type"": ""placeholder_info""
                }}");

                var placeholderAudio = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""error_path"": """",
                    ""error_text"": """",
                    ""id"": ""{placeholderAudioId}"",
                    ""meta_type"": ""none"",
                    ""res_path"": """",
                    ""res_text"": """",
                    ""type"": ""placeholder_info""
                }}");

                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["placeholder_infos"]).Add(placeholderVideo);
                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["placeholder_infos"]).Add(placeholderAudio);
                _logger.Debug("Added 2 placeholder_info materials");

                // 3. Sound_channel_mappings (2 items: 1 cho video, 1 cho audio)
                soundMappingVideoId = GenerateUuid();
                soundMappingAudioId = GenerateUuid();

                var soundMappingVideo = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""audio_channel_mapping"": 0,
                    ""id"": ""{soundMappingVideoId}"",
                    ""is_config_open"": false,
                    ""type"": ""none""
                }}");

                var soundMappingAudio = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""audio_channel_mapping"": 0,
                    ""id"": ""{soundMappingAudioId}"",
                    ""is_config_open"": false,
                    ""type"": ""none""
                }}");

                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["sound_channel_mappings"]).Add(soundMappingVideo);
                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["sound_channel_mappings"]).Add(soundMappingAudio);
                _logger.Debug("Added 2 sound_channel_mapping materials");

                // 4. Vocal_separations (2 items: 1 cho video, 1 cho audio)
                vocalSepVideoId = GenerateUuid();
                vocalSepAudioId = GenerateUuid();

                var vocalSepVideo = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""choice"": 0,
                    ""enter_from"": """",
                    ""final_algorithm"": """",
                    ""id"": ""{vocalSepVideoId}"",
                    ""production_path"": """",
                    ""removed_sounds"": [],
                    ""time_range"": null,
                    ""type"": ""vocal_separation""
                }}");

                var vocalSepAudio = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""choice"": 0,
                    ""enter_from"": """",
                    ""final_algorithm"": """",
                    ""id"": ""{vocalSepAudioId}"",
                    ""production_path"": """",
                    ""removed_sounds"": [],
                    ""time_range"": null,
                    ""type"": ""vocal_separation""
                }}");

                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["vocal_separations"]).Add(vocalSepVideo);
                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["vocal_separations"]).Add(vocalSepAudio);
                _logger.Debug("Added 2 vocal_separation materials");

                // 5. Beats (1 item cho audio)
                beatsId = GenerateUuid();

                var beats = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""ai_beats"": {{
                        ""beat_speed_infos"": [],
                        ""beats_path"": """",
                        ""beats_url"": """",
                        ""melody_path"": """",
                        ""melody_percents"": [0.0],
                        ""melody_url"": """"
                    }},
                    ""enable_ai_beats"": false,
                    ""gear"": 404,
                    ""gear_count"": 0,
                    ""id"": ""{beatsId}"",
                    ""mode"": 404,
                    ""type"": ""beats"",
                    ""user_beats"": [],
                    ""user_delete_ai_beats"": null
                }}");

                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["beats"]).Add(beats);
                _logger.Debug("Added beats material");
            }
            else
            {
                _logger.Information("⏭️ CAPCUT: Skipping extra materials (only SRT, no video/audio)");
            }

            // 6. Canvases và Material_colors - CHỈ TẠO KHI CÓ VIDEO
            string canvasId = null;
            string materialColorId = null;

            if (includeVideo)
            {
                _logger.Information("🎨 CAPCUT: Creating canvas and material_color");

                // 6. Canvases (1 item cho video)
                canvasId = GenerateUuid();

                var canvas = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""album_image"": """",
                    ""blur"": 0.0,
                    ""color"": """",
                    ""id"": ""{canvasId}"",
                    ""image"": """",
                    ""image_id"": """",
                    ""image_name"": """",
                    ""source_platform"": 0,
                    ""team_id"": """",
                    ""type"": ""canvas_color""
                }}");

                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["canvases"]).Add(canvas);
                _logger.Debug("Added canvas material");

                // 7. Material_colors (1 item cho video)
                materialColorId = GenerateUuid();

                var materialColor = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""gradient_angle"": 90.0,
                    ""gradient_colors"": [],
                    ""gradient_percents"": [],
                    ""height"": 0.0,
                    ""id"": ""{materialColorId}"",
                    ""is_color_clip"": false,
                    ""is_gradient"": false,
                    ""solid_color"": """",
                    ""width"": 0.0
                }}");

                ((Newtonsoft.Json.Linq.JArray)draft["materials"]["material_colors"]).Add(materialColor);
                _logger.Debug("Added material_color material");
            }
            else
            {
                _logger.Information("⏭️ CAPCUT: Skipping canvas and material_color (no video)");
            }

            _logger.Information("✅ CAPCUT: Finished adding all materials");

            // 8. Add TRACKS (video track + audio track)

            // Video Track
            var videoTrackId = GenerateUuid();
            var videoSegmentId = GenerateUuid();

            var videoTrack = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                ""attribute"": 0,
                ""flag"": 0,
                ""id"": ""{videoTrackId}"",
                ""is_default_name"": true,
                ""name"": """",
                ""segments"": [
                    {{
                        ""caption_info"": null,
                        ""cartoon"": false,
                        ""clip"": {{
                            ""alpha"": 1.0,
                            ""flip"": {{
                                ""horizontal"": false,
                                ""vertical"": false
                            }},
                            ""rotation"": 0.0,
                            ""scale"": {{
                                ""x"": 1.0,
                                ""y"": 1.0
                            }},
                            ""transform"": {{
                                ""x"": 0.0,
                                ""y"": 0.0
                            }}
                        }},
                        ""color_correct_alg_result"": """",
                        ""common_keyframes"": [],
                        ""desc"": """",
                        ""digital_human_template_group_id"": """",
                        ""enable_adjust"": true,
                        ""enable_adjust_mask"": false,
                        ""enable_color_correct_adjust"": false,
                        ""enable_color_curves"": true,
                        ""enable_color_match_adjust"": false,
                        ""enable_color_wheels"": true,
                        ""enable_hsl"": false,
                        ""enable_hsl_curves"": true,
                        ""enable_lut"": true,
                        ""enable_smart_color_adjust"": false,
                        ""enable_video_mask"": true,
                        ""extra_material_refs"": [
                            ""{speedVideoId}"",
                            ""{placeholderVideoId}"",
                            ""{canvasId}"",
                            ""{soundMappingVideoId}"",
                            ""{materialColorId}"",
                            ""{vocalSepVideoId}""
                        ],
                        ""group_id"": """",
                        ""hdr_settings"": {{
                            ""intensity"": 1.0,
                            ""mode"": 1,
                            ""nits"": 1000
                        }},
                        ""id"": ""{videoSegmentId}"",
                        ""intensifies_audio"": false,
                        ""is_loop"": false,
                        ""is_placeholder"": false,
                        ""is_tone_modify"": false,
                        ""keyframe_refs"": [],
                        ""last_nonzero_volume"": 1.0,
                        ""lyric_keyframes"": null,
                        ""material_id"": ""{videoId}"",
                        ""raw_segment_id"": """",
                        ""render_index"": 0,
                        ""render_timerange"": {{
                            ""duration"": 0,
                            ""start"": 0
                        }},
                        ""responsive_layout"": {{
                            ""enable"": false,
                            ""horizontal_pos_layout"": 0,
                            ""size_layout"": 0,
                            ""target_follow"": """",
                            ""vertical_pos_layout"": 0
                        }},
                        ""reverse"": false,
                        ""source"": ""segmentsourcenormal"",
                        ""source_timerange"": {{
                            ""duration"": {videoDuration},
                            ""start"": 0
                        }},
                        ""speed"": 1.0,
                        ""state"": 0,
                        ""target_timerange"": {{
                            ""duration"": {videoDuration},
                            ""start"": 0
                        }},
                        ""template_id"": """",
                        ""template_scene"": ""default"",
                        ""track_attribute"": 0,
                        ""track_render_index"": 0,
                        ""uniform_scale"": {{
                            ""on"": true,
                            ""value"": 1.0
                        }},
                        ""visible"": true,
                        ""volume"": 1.0
                    }}
                ],
                ""type"": ""video""
            }}");

            ((Newtonsoft.Json.Linq.JArray)draft["tracks"]).Add(videoTrack);
            _logger.Debug("Added video track");

            // CHỈ TẠO AUDIO TRACK KHI CÓ AUDIO RIÊNG
            if (hasSeparateAudio)
            {
                _logger.Information("🎵 CAPCUT: Creating separate audio track");
                var audioTrackId = GenerateUuid();
                var audioSegmentId = GenerateUuid();

                var audioTrack = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                ""attribute"": 0,
                ""flag"": 0,
                ""id"": ""{audioTrackId}"",
                ""is_default_name"": true,
                ""name"": """",
                ""segments"": [
                    {{
                        ""caption_info"": null,
                        ""cartoon"": false,
                        ""clip"": null,
                        ""color_correct_alg_result"": """",
                        ""common_keyframes"": [],
                        ""desc"": """",
                        ""digital_human_template_group_id"": """",
                        ""enable_adjust"": false,
                        ""enable_adjust_mask"": false,
                        ""enable_color_correct_adjust"": false,
                        ""enable_color_curves"": true,
                        ""enable_color_match_adjust"": false,
                        ""enable_color_wheels"": true,
                        ""enable_hsl"": false,
                        ""enable_hsl_curves"": true,
                        ""enable_lut"": false,
                        ""enable_smart_color_adjust"": false,
                        ""enable_video_mask"": true,
                        ""extra_material_refs"": [
                            ""{speedAudioId}"",
                            ""{placeholderAudioId}"",
                            ""{beatsId}"",
                            ""{soundMappingAudioId}"",
                            ""{vocalSepAudioId}""
                        ],
                        ""group_id"": """",
                        ""hdr_settings"": null,
                        ""id"": ""{audioSegmentId}"",
                        ""intensifies_audio"": false,
                        ""is_loop"": false,
                        ""is_placeholder"": false,
                        ""is_tone_modify"": false,
                        ""keyframe_refs"": [],
                        ""last_nonzero_volume"": 1.0,
                        ""lyric_keyframes"": null,
                        ""material_id"": ""{audioId}"",
                        ""raw_segment_id"": """",
                        ""render_index"": 0,
                        ""render_timerange"": {{
                            ""duration"": 0,
                            ""start"": 0
                        }},
                        ""responsive_layout"": {{
                            ""enable"": false,
                            ""horizontal_pos_layout"": 0,
                            ""size_layout"": 0,
                            ""target_follow"": """",
                            ""vertical_pos_layout"": 0
                        }},
                        ""reverse"": false,
                        ""source"": ""segmentsourcenormal"",
                        ""source_timerange"": {{
                            ""duration"": {audioDuration},
                            ""start"": 0
                        }},
                        ""speed"": 1.0,
                        ""state"": 0,
                        ""target_timerange"": {{
                            ""duration"": {audioDuration},
                            ""start"": 0
                        }},
                        ""template_id"": """",
                        ""template_scene"": ""default"",
                        ""track_attribute"": 0,
                        ""track_render_index"": 1,
                        ""uniform_scale"": null,
                        ""visible"": true,
                        ""volume"": {volumeMultiplier.ToString("F10", System.Globalization.CultureInfo.InvariantCulture)}
                    }}
                ],
                ""type"": ""audio""
            }}");

                ((Newtonsoft.Json.Linq.JArray)draft["tracks"]).Add(audioTrack);
                _logger.Information("✅ CAPCUT: Added audio track with volume = {Volume} ({Db} dB)", volumeMultiplier, audioVolumeDb);
            }
            else
            {
                _logger.Information("⏭️ CAPCUT: Skipping audio track (using embedded audio from video)");
            }

            // 9. Add TEXT TRACK from SRT (materials already created above)

            // Create TEXT TRACK with segments
            var textTrackId = GenerateUuid();
            var textSegments = new Newtonsoft.Json.Linq.JArray();

            for (int i = 0; i < srtEntries.Count; i++)
            {
                var entry = srtEntries[i];
                var textSegmentId = GenerateUuid();
                var duration = (long)((entry.EndTime - entry.StartTime).TotalSeconds * 1_000_000);
                var start = (long)(entry.StartTime.TotalSeconds * 1_000_000);

                var textSegment = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                    ""caption_info"": null,
                    ""cartoon"": false,
                    ""clip"": {{
                        ""alpha"": 1.0,
                        ""flip"": {{
                            ""horizontal"": false,
                            ""vertical"": false
                        }},
                        ""rotation"": 0.0,
                        ""scale"": {{
                            ""x"": 1.0,
                            ""y"": 1.0
                        }},
                        ""transform"": {{
                            ""x"": 0.0,
                            ""y"": -0.8
                        }}
                    }},
                    ""color_correct_alg_result"": """",
                    ""common_keyframes"": [],
                    ""desc"": """",
                    ""digital_human_template_group_id"": """",
                    ""enable_adjust"": false,
                    ""enable_adjust_mask"": false,
                    ""enable_color_correct_adjust"": false,
                    ""enable_color_curves"": true,
                    ""enable_color_match_adjust"": false,
                    ""enable_color_wheels"": true,
                    ""enable_hsl"": false,
                    ""enable_hsl_curves"": true,
                    ""enable_lut"": false,
                    ""enable_smart_color_adjust"": false,
                    ""enable_video_mask"": true,
                    ""extra_material_refs"": [""{animationIds[i]}""],
                    ""group_id"": """",
                    ""hdr_settings"": null,
                    ""id"": ""{textSegmentId}"",
                    ""intensifies_audio"": false,
                    ""is_loop"": false,
                    ""is_placeholder"": false,
                    ""is_tone_modify"": false,
                    ""keyframe_refs"": [],
                    ""last_nonzero_volume"": 1.0,
                    ""lyric_keyframes"": null,
                    ""material_id"": ""{textIds[i]}"",
                    ""raw_segment_id"": """",
                    ""render_index"": 0,
                    ""render_timerange"": {{
                        ""duration"": 0,
                        ""start"": 0
                    }},
                    ""responsive_layout"": {{
                        ""enable"": false,
                        ""horizontal_pos_layout"": 0,
                        ""size_layout"": 0,
                        ""target_follow"": """",
                        ""vertical_pos_layout"": 0
                    }},
                    ""reverse"": false,
                    ""source"": ""segmentsourcenormal"",
                    ""source_timerange"": null,
                    ""speed"": 1.0,
                    ""state"": 0,
                    ""target_timerange"": {{
                        ""duration"": {duration},
                        ""start"": {start}
                    }},
                    ""template_id"": """",
                    ""template_scene"": ""default"",
                    ""track_attribute"": 0,
                    ""track_render_index"": 0,
                    ""uniform_scale"": null,
                    ""visible"": true,
                    ""volume"": 1.0
                }}");

                textSegments.Add(textSegment);
            }

            var textTrack = Newtonsoft.Json.Linq.JObject.Parse($@"{{
                ""attribute"": 0,
                ""flag"": 0,
                ""id"": ""{textTrackId}"",
                ""is_default_name"": true,
                ""name"": """",
                ""segments"": [],
                ""type"": ""text""
            }}");

            textTrack["segments"] = textSegments;

            ((Newtonsoft.Json.Linq.JArray)draft["tracks"]).Add(textTrack);
            _logger.Debug("Added text track with {Count} segments", srtEntries.Count);

            _logger.Information($"✅ Added 3 tracks (video + audio + text) with {srtEntries.Count} SRT subtitles");
            _logger.Information($"🎉 Modified draft complete!");
        }

        private DraftContent CreateDraftContent(string videoPath, string audioPath, string srtPath)
        {
            var draft = new DraftContent
            {
                Id = GenerateUuid()
            };

            // Get video duration from FFmpeg (using default 24 fps for this legacy method)
            long videoDuration = GetVideoDuration(videoPath, 24);
            long totalDuration = videoDuration;

            // Create video material (no audio - audio is separate)
            var videoId = GenerateUuid();
            draft.Materials.Videos.Add(new VideoMaterial
            {
                Id = videoId,
                Path = videoPath.Replace("\\", "/"),
                Type = "video",
                MaterialName = Path.GetFileName(videoPath),
                HasAudio = false,  // Audio is separate
                Duration = videoDuration,
                Width = 1920,
                Height = 1080,
                Crop = new CropInfo(),  // Default crop
                CropRatio = "free",
                CropScale = 1.0
            });

            // Create audio material
            var audioId = GenerateUuid();
            draft.Materials.Audios.Add(new AudioMaterial
            {
                Id = audioId,
                Path = audioPath.Replace("\\", "/"),
                Type = "extract_music",
                Name = Path.GetFileName(audioPath),
                Duration = videoDuration
            });

            // Parse SRT and create text materials
            var srtEntries = ParseSrt(srtPath);
            var textIds = new List<string>();
            foreach (var entry in srtEntries)
            {
                var textId = GenerateUuid();
                textIds.Add(textId);
                
                draft.Materials.Texts.Add(new TextMaterial
                {
                    Id = textId,
                    Content = CreateTextContent(entry.Text)
                });
            }

            // Create video track
            draft.Tracks.Add(new Track
            {
                Id = GenerateUuid(),
                Type = "video",
                Attribute = 0,
                Flag = 0,
                Segments = new List<Segment>
                {
                    new Segment
                    {
                        Id = GenerateUuid(),
                        MaterialId = videoId,
                        Clip = new ClipInfo
                        {
                            Alpha = 1.0,
                            Rotation = 0.0,
                            Scale = new ScaleInfo { X = 1.0, Y = 1.0 },
                            Transform = new TransformInfo { X = 0.0, Y = 0.0 },
                            Flip = new FlipInfo { Horizontal = false, Vertical = false }
                        },
                        SourceTimerange = new TimeRange { Duration = videoDuration, Start = 0 },
                        TargetTimerange = new TimeRange { Duration = videoDuration, Start = 0 },
                        UniformScale = new UniformScale { On = true, Value = 1.0 },
                        Volume = 1.0,
                        Visible = true
                    }
                }
            });

            // Create text track
            var textSegments = new List<Segment>();
            for (int i = 0; i < srtEntries.Count; i++)
            {
                var entry = srtEntries[i];
                textSegments.Add(new Segment
                {
                    Id = GenerateUuid(),
                    MaterialId = textIds[i],
                    Clip = new ClipInfo
                    {
                        Alpha = 1.0,
                        Rotation = 0.0,
                        Scale = new ScaleInfo { X = 1.0, Y = 1.0 },
                        Transform = new TransformInfo { X = 0.0, Y = -0.8 }, // Position subtitle at bottom
                        Flip = new FlipInfo { Horizontal = false, Vertical = false }
                    },
                    TargetTimerange = new TimeRange
                    {
                        Duration = (long)((entry.EndTime - entry.StartTime).TotalSeconds * 1_000_000),
                        Start = (long)(entry.StartTime.TotalSeconds * 1_000_000)
                    },
                    Visible = true,
                    Volume = 1.0
                });
            }

            draft.Tracks.Add(new Track
            {
                Id = GenerateUuid(),
                Type = "text",
                Segments = textSegments
            });

            // Create audio track
            draft.Tracks.Add(new Track
            {
                Id = GenerateUuid(),
                Type = "audio",
                Attribute = 0,
                Flag = 0,
                Segments = new List<Segment>
                {
                    new Segment
                    {
                        Id = GenerateUuid(),
                        MaterialId = audioId,
                        SourceTimerange = new TimeRange { Duration = videoDuration, Start = 0 },
                        TargetTimerange = new TimeRange { Duration = videoDuration, Start = 0 },
                        Volume = 1.0,
                        Visible = true
                    }
                }
            });

            draft.Duration = totalDuration;
            draft.CreateTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            draft.UpdateTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();

            return draft;
        }

        private Dictionary<string, object> CreateDraftMetaInfo(string videoPath, string audioPath, string srtPath, string outputDirectory)
        {
            var meta = new Dictionary<string, object>
            {
                ["cloud_draft_cover"] = true,
                ["cloud_draft_sync"] = true,
                ["cloud_package_completed_time"] = "",
                ["draft_cloud_capcut_purchase_info"] = "",
                ["draft_cloud_last_action_download"] = false,
                ["draft_cloud_package_type"] = "",
                ["draft_cloud_purchase_info"] = "",
                ["draft_cloud_template_id"] = "",
                ["draft_cloud_tutorial_info"] = "",
                ["draft_cloud_videocut_purchase_info"] = "",
                ["draft_cover"] = "draft_cover.jpg",
                ["draft_deeplink_url"] = "",
                ["draft_enterprise_info"] = new Dictionary<string, object>
                {
                    ["draft_enterprise_extra"] = "",
                    ["draft_enterprise_id"] = "",
                    ["draft_enterprise_name"] = "",
                    ["enterprise_material"] = new List<object>()
                },
                ["draft_fold_path"] = outputDirectory.Replace("\\", "/"),
                ["draft_id"] = GenerateUuid(),
                ["draft_is_ae_produce"] = false,
                ["draft_is_ai_packaging_used"] = false,
                ["draft_is_ai_shorts"] = false,
                ["draft_is_ai_translate"] = false,
                ["draft_is_article_video_draft"] = false,
                ["draft_is_cloud_temp_draft"] = false,
                ["draft_is_from_deeplink"] = "false",
                ["draft_is_invisible"] = false,
                ["draft_is_web_article_video"] = false,
                ["draft_materials"] = new List<object>
                {
                    new Dictionary<string, object>
                    {
                        ["type"] = 0,
                        ["value"] = new List<object>()
                    },
                    new Dictionary<string, object>
                    {
                        ["type"] = 1,
                        ["value"] = new List<object>()
                    },
                    new Dictionary<string, object>
                    {
                        ["type"] = 2,
                        ["value"] = new List<object>()
                    }
                },
                ["draft_materials_copied_info"] = new List<object>(),
                ["draft_name"] = Path.GetFileName(outputDirectory),
                ["draft_need_rename_folder"] = false,
                ["draft_new_version"] = "",
                ["draft_removable_storage_device"] = Path.GetPathRoot(outputDirectory)?.TrimEnd('\\') ?? "C:",
                ["draft_root_path"] = Path.GetDirectoryName(outputDirectory)?.Replace("\\", "/") ?? "",
                ["draft_segment_extra_info"] = new List<object>(),
                ["draft_timeline_materials_size_"] = GetTotalFileSize(videoPath, audioPath, srtPath),
                ["draft_type"] = "",
                ["draft_web_article_video_enter_from"] = "",
                ["tm_draft_cloud_completed"] = "",
                ["tm_draft_cloud_entry_id"] = -1,
                ["tm_draft_cloud_modified"] = 0,
                ["tm_draft_cloud_parent_entry_id"] = -1,
                ["tm_draft_cloud_space_id"] = -1,
                ["tm_draft_cloud_user_id"] = -1,
                ["tm_draft_create"] = DateTimeOffset.Now.ToUnixTimeMilliseconds() * 1000,
                ["tm_draft_modified"] = DateTimeOffset.Now.ToUnixTimeMilliseconds() * 1000,
                ["tm_draft_removed"] = 0,
                ["tm_duration"] = GetVideoDuration(videoPath, 24) // Using default 24 fps for legacy method
            };

            return meta;
        }

        private long GetVideoDuration(string videoPath, int projectFps)
        {
            try
            {
                _logger.Information("🔍 CAPCUT: Analyzing video: {Path}", Path.GetFileName(videoPath));
                _logger.Information("🔍 CAPCUT: Project FPS: {Fps}", projectFps);

                // Use FFprobe to get video info (JSON format)
                var startInfo = new ProcessStartInfo
                {
                    FileName = "ffprobe",
                    Arguments = $"-v error -print_format json -show_format -show_streams \"{videoPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        _logger.Warning("❌ CAPCUT: Failed to start ffprobe process");
                        return 30_000_000; // Default 30 seconds
                    }

                    var output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();

                    var json = Newtonsoft.Json.Linq.JObject.Parse(output);

                    // Get video stream
                    var videoStream = json["streams"]?
                        .FirstOrDefault(s => s["codec_type"]?.ToString() == "video");

                    if (videoStream != null)
                    {
                        // STRATEGY 1: Use duration from stream (MOST RELIABLE for all formats including .ts)
                        var streamDurationStr = videoStream["duration"]?.ToString();
                        if (!string.IsNullOrEmpty(streamDurationStr) && double.TryParse(streamDurationStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double streamDuration) && streamDuration > 0)
                        {
                            long durationMicroseconds = (long)(streamDuration * 1_000_000);
                            _logger.Information("✅ CAPCUT: Using stream duration: {Duration}s ({Microseconds}μs)",
                                streamDuration, durationMicroseconds);
                            return durationMicroseconds;
                        }

                        // STRATEGY 2: Use format duration (fallback for containers like .ts)
                        var formatDurationStr = json["format"]?["duration"]?.ToString();
                        if (!string.IsNullOrEmpty(formatDurationStr) && double.TryParse(formatDurationStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double formatDuration) && formatDuration > 0)
                        {
                            long durationMicroseconds = (long)(formatDuration * 1_000_000);
                            _logger.Information("✅ CAPCUT: Using format duration: {Duration}s ({Microseconds}μs)",
                                formatDuration, durationMicroseconds);
                            return durationMicroseconds;
                        }

                        // STRATEGY 3: Calculate from nb_frames (only if reliable)
                        // For .ts files, nb_frames is often WRONG or missing
                        var nbFramesStr = videoStream["nb_frames"]?.ToString();
                        long? nbFrames = null;
                        if (!string.IsNullOrEmpty(nbFramesStr) && long.TryParse(nbFramesStr, out long frames))
                        {
                            nbFrames = frames;
                        }

                        // Get video FPS to validate nb_frames
                        double videoFps = GetVideoFps(videoStream);

                        if (nbFrames.HasValue && nbFrames.Value > 0 && videoFps > 0)
                        {
                            // Calculate expected duration from nb_frames
                            double calculatedDuration = (double)nbFrames.Value / videoFps;

                            // VALIDATION: Check if nb_frames is reasonable
                            // If calculated duration > 24 hours (86400s), nb_frames is likely WRONG
                            if (calculatedDuration > 86400)
                            {
                                _logger.Warning("⚠️ CAPCUT: nb_frames ({Frames}) seems INVALID (would be {Hours} hours). Skipping.",
                                    nbFrames.Value, calculatedDuration / 3600);
                            }
                            else
                            {
                                // Use PROJECT FPS (not video FPS) for final calculation
                                double durationSeconds = (double)nbFrames.Value / projectFps;
                                long durationMicroseconds = (long)(durationSeconds * 1_000_000);

                                _logger.Information("✅ CAPCUT: Using nb_frames: {Frames} frames / {ProjectFps} fps = {Duration}s ({Microseconds}μs)",
                                    nbFrames.Value, projectFps, durationSeconds, durationMicroseconds);

                                return durationMicroseconds;
                            }
                        }
                    }

                    // STRATEGY 4: Last resort - format duration (already tried above, but double-check)
                    var formatDurationStr2 = json["format"]?["duration"]?.ToString();
                    if (!string.IsNullOrEmpty(formatDurationStr2) && double.TryParse(formatDurationStr2, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double formatDuration2) && formatDuration2 > 0)
                    {
                        long durationMicroseconds = (long)(formatDuration2 * 1_000_000);
                        _logger.Information("✅ CAPCUT: Using format duration (last resort): {Duration}s ({Microseconds}μs)",
                            formatDuration2, durationMicroseconds);
                        return durationMicroseconds;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ CAPCUT: Failed to get video duration using ffprobe");
            }

            // Fallback: default 30 seconds
            _logger.Warning("⚠️ CAPCUT: Using default duration: 30 seconds");
            return 30_000_000;
        }

        /// <summary>
        /// Get video FPS from stream info
        /// </summary>
        private double GetVideoFps(Newtonsoft.Json.Linq.JToken videoStream)
        {
            try
            {
                // Try r_frame_rate first (most accurate)
                var rFrameRateStr = videoStream["r_frame_rate"]?.ToString();
                if (!string.IsNullOrEmpty(rFrameRateStr))
                {
                    var parts = rFrameRateStr.Split('/');
                    if (parts.Length == 2 &&
                        double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double numerator) &&
                        double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double denominator) &&
                        denominator > 0)
                    {
                        double fps = numerator / denominator;
                        _logger.Debug("📊 CAPCUT: Video FPS (r_frame_rate): {Fps}", fps);
                        return fps;
                    }
                }

                // Fallback: avg_frame_rate
                var avgFrameRateStr = videoStream["avg_frame_rate"]?.ToString();
                if (!string.IsNullOrEmpty(avgFrameRateStr))
                {
                    var parts = avgFrameRateStr.Split('/');
                    if (parts.Length == 2 &&
                        double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double numerator) &&
                        double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double denominator) &&
                        denominator > 0)
                    {
                        double fps = numerator / denominator;
                        _logger.Debug("📊 CAPCUT: Video FPS (avg_frame_rate): {Fps}", fps);
                        return fps;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "⚠️ CAPCUT: Failed to parse video FPS");
            }

            return 0; // Unknown FPS
        }

        /// <summary>
        /// Get audio duration in microseconds using ffprobe
        /// </summary>
        private long GetAudioDuration(string audioPath)
        {
            try
            {
                _logger.Information("🔍 CAPCUT: Analyzing audio: {FileName}", Path.GetFileName(audioPath));

                var process = new System.Diagnostics.Process
                {
                    StartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "ffprobe",
                        Arguments = $"-v quiet -print_format json -show_format -show_streams \"{audioPath}\"",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                var json = Newtonsoft.Json.Linq.JObject.Parse(output);

                // STRATEGY 1: Use duration from audio stream (MOST RELIABLE)
                var audioStream = json["streams"]?
                    .FirstOrDefault(s => s["codec_type"]?.ToString() == "audio");

                if (audioStream != null)
                {
                    var streamDurationStr = audioStream["duration"]?.ToString();
                    if (!string.IsNullOrEmpty(streamDurationStr) && double.TryParse(streamDurationStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double streamDuration) && streamDuration > 0)
                    {
                        long durationMicroseconds = (long)(streamDuration * 1_000_000);
                        _logger.Information("✅ CAPCUT: Using audio stream duration: {Duration}s ({Microseconds}μs)",
                            streamDuration, durationMicroseconds);
                        return durationMicroseconds;
                    }
                }

                // STRATEGY 2: Use format duration (fallback)
                var formatDurationStr = json["format"]?["duration"]?.ToString();
                if (!string.IsNullOrEmpty(formatDurationStr) && double.TryParse(formatDurationStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double formatDuration) && formatDuration > 0)
                {
                    long durationMicroseconds = (long)(formatDuration * 1_000_000);
                    _logger.Information("✅ CAPCUT: Using audio format duration: {Duration}s ({Microseconds}μs)",
                        formatDuration, durationMicroseconds);
                    return durationMicroseconds;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ CAPCUT: Failed to get audio duration using ffprobe");
            }

            // Fallback: default 30 seconds
            _logger.Warning("⚠️ CAPCUT: Using default audio duration: 30 seconds");
            return 30_000_000;
        }

        private List<SrtEntry> ParseSrt(string srtPath)
        {
            var entries = new List<SrtEntry>();

            try
            {
                var lines = File.ReadAllLines(srtPath, Encoding.UTF8);
                SrtEntry? currentEntry = null;
                var textLines = new List<string>();

                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i].Trim();

                    // Skip empty lines between entries
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        if (currentEntry != null && textLines.Count > 0)
                        {
                            currentEntry.Text = string.Join("\n", textLines);
                            entries.Add(currentEntry);
                            currentEntry = null;
                            textLines.Clear();
                        }
                        continue;
                    }

                    // Check if line is a number (entry index)
                    if (int.TryParse(line, out _))
                    {
                        if (currentEntry != null && textLines.Count > 0)
                        {
                            currentEntry.Text = string.Join("\n", textLines);
                            entries.Add(currentEntry);
                            textLines.Clear();
                        }
                        currentEntry = new SrtEntry();
                        continue;
                    }

                    // Check if line is a timestamp
                    if (line.Contains("-->"))
                    {
                        var parts = line.Split(new[] { "-->" }, StringSplitOptions.None);
                        if (parts.Length == 2 && currentEntry != null)
                        {
                            currentEntry.StartTime = ParseSrtTimestamp(parts[0].Trim());
                            currentEntry.EndTime = ParseSrtTimestamp(parts[1].Trim());
                        }
                        continue;
                    }

                    // Otherwise, it's text content
                    if (currentEntry != null)
                    {
                        textLines.Add(line);
                    }
                }

                // Add last entry if exists
                if (currentEntry != null && textLines.Count > 0)
                {
                    currentEntry.Text = string.Join("\n", textLines);
                    entries.Add(currentEntry);
                }

                _logger.Information("📝 Parsed {Count} SRT entries", entries.Count);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to parse SRT file");
            }

            return entries;
        }

        private TimeSpan ParseSrtTimestamp(string timestamp)
        {
            // Format: 00:00:00,000 or 00:00:00.000
            timestamp = timestamp.Replace(',', '.');

            var parts = timestamp.Split(':');
            if (parts.Length != 3)
                return TimeSpan.Zero;

            var secondsParts = parts[2].Split('.');

            int hours = int.Parse(parts[0]);
            int minutes = int.Parse(parts[1]);
            int seconds = int.Parse(secondsParts[0]);
            int milliseconds = secondsParts.Length > 1 ? int.Parse(secondsParts[1]) : 0;

            return new TimeSpan(0, hours, minutes, seconds, milliseconds);
        }

        private string CreateTextContent(string text)
        {
            // Create CapCut text style JSON matching the template format
            var content = new
            {
                styles = new[]
                {
                    new
                    {
                        fill = new
                        {
                            alpha = 1.0,
                            content = new
                            {
                                render_type = "solid",
                                solid = new
                                {
                                    alpha = 1.0,
                                    color = new[] { 1.0, 1.0, 1.0 }
                                }
                            }
                        },
                        font = new
                        {
                            id = "",
                            path = "C:/Users/hokha/AppData/Local/CapCut/Apps/7.1.0.2881/Resources/Font/SystemFont/en.ttf"
                        },
                        range = new[] { 0, text.Length },
                        size = 5.0
                    }
                },
                text = text
            };

            return JsonConvert.SerializeObject(content);
        }

        private long GetTotalFileSize(params string[] paths)
        {
            long total = 0;
            foreach (var path in paths)
            {
                if (File.Exists(path))
                {
                    total += new FileInfo(path).Length;
                }
            }
            return total;
        }

        private string GenerateUuid()
        {
            // CapCut uses UUID format with dashes: "3B7201A0-089E-4a3c-8F49-29D78E3A7C77"
            return Guid.NewGuid().ToString("D").ToUpper();
        }

        /// <summary>
        /// Get template JSON dựa trên checkbox
        /// </summary>
        private string GetTemplateJson(bool includeVideo, bool includeAudio, bool includeSrt)
        {
            try
            {
                // Chọn template folder dựa trên checkbox
                string templateFolder = "none";

                if (includeVideo && includeAudio && includeSrt)
                {
                    templateFolder = "1 video 1 audio 1 srt";
                }
                else if (includeVideo && includeAudio)
                {
                    templateFolder = "1 video 1 audio";
                }
                else if (includeVideo)
                {
                    templateFolder = "1 video";
                }
                else if (includeAudio && includeSrt)
                {
                    templateFolder = "1 audio 1srt";
                }
                else if (includeAudio)
                {
                    templateFolder = "1 audio";
                }
                else if (includeSrt)
                {
                    templateFolder = "1 srt";
                }

                _logger.Information("📂 CAPCUT: Selected template: {Template}", templateFolder);

                // Try to load from file first (for development/debugging)
                var templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "template", templateFolder, "draft_content.json");
                templatePath = Path.GetFullPath(templatePath);

                if (File.Exists(templatePath))
                {
                    _logger.Debug("📄 CAPCUT: Loading template from file: {Path}", templatePath);
                    return File.ReadAllText(templatePath, Encoding.UTF8);
                }

                // Fallback to hardcoded template (minimal CapCut project structure)
                _logger.Debug("📄 CAPCUT: Using hardcoded template");
                return GetHardcodedTemplate();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ CAPCUT: Error loading template");
                return GetHardcodedTemplate();
            }
        }

        /// <summary>
        /// Hardcoded minimal CapCut template (no external file dependency)
        /// </summary>
        private string GetHardcodedTemplate()
        {
            // Minimal CapCut project structure - will be populated with actual content
            return @"{
                ""canvas_config"": {
                    ""background"": null,
                    ""height"": 1080,
                    ""ratio"": ""original"",
                    ""width"": 1920
                },
                ""color_space"": -1,
                ""config"": {
                    ""adjust_max_index"": 1,
                    ""attachment_info"": [],
                    ""combination_max_index"": 1,
                    ""export_range"": null,
                    ""extract_audio_last_index"": 1,
                    ""lyrics_recognition_id"": """",
                    ""lyrics_sync"": true,
                    ""lyrics_taskinfo"": [],
                    ""maintrack_adsorb"": true,
                    ""material_save_mode"": 0,
                    ""multi_language_current"": ""none"",
                    ""multi_language_list"": [],
                    ""multi_language_main"": ""none"",
                    ""multi_language_mode"": ""none"",
                    ""original_sound_last_index"": 1,
                    ""record_audio_last_index"": 1,
                    ""sticker_max_index"": 1,
                    ""subtitle_keywords_config"": null,
                    ""subtitle_recognition_id"": """",
                    ""subtitle_sync"": true,
                    ""subtitle_taskinfo"": [],
                    ""system_font_list"": [],
                    ""use_float_render"": false,
                    ""video_mute"": false,
                    ""zoom_info_params"": null
                },
                ""cover"": null,
                ""create_time"": 0,
                ""draft_type"": ""video"",
                ""duration"": 0,
                ""extra_info"": null,
                ""fps"": 24.0,
                ""free_render_index_mode_on"": false,
                ""function_assistant_info"": {
                    ""audio_noise_segid_list"": [],
                    ""auto_adjust"": false,
                    ""auto_adjust_fixed"": false,
                    ""auto_adjust_fixed_value"": 50.0,
                    ""auto_adjust_segid_list"": [],
                    ""auto_caption"": false,
                    ""auto_caption_segid_list"": [],
                    ""auto_caption_template_id"": """",
                    ""caption_opt"": false,
                    ""caption_opt_segid_list"": [],
                    ""color_correction"": false,
                    ""color_correction_fixed"": false,
                    ""color_correction_fixed_value"": 50.0,
                    ""color_correction_segid_list"": [],
                    ""deflicker_segid_list"": [],
                    ""enhance_quality"": false,
                    ""enhance_quality_fixed"": false,
                    ""enhance_quality_segid_list"": [],
                    ""enhance_voice_segid_list"": [],
                    ""enhande_voice"": false,
                    ""enhande_voice_fixed"": false,
                    ""eye_correction"": false,
                    ""eye_correction_segid_list"": [],
                    ""fixed_rec_applied"": false,
                    ""fps"": {""den"": 1, ""num"": 0},
                    ""normalize_loudness"": false,
                    ""normalize_loudness_audio_denoise_segid_list"": [],
                    ""normalize_loudness_fixed"": false,
                    ""normalize_loudness_segid_list"": [],
                    ""retouch"": false,
                    ""retouch_fixed"": false,
                    ""retouch_segid_list"": [],
                    ""smart_rec_applied"": false,
                    ""smart_segid_list"": [],
                    ""smooth_slow_motion"": false,
                    ""smooth_slow_motion_fixed"": false,
                    ""video_noise_segid_list"": []
                },
                ""group_container"": null,
                ""id"": ""00000000-0000-0000-0000-000000000000"",
                ""is_drop_frame_timecode"": false,
                ""keyframe_graph_list"": [],
                ""keyframes"": {
                    ""adjusts"": [],
                    ""audios"": [],
                    ""effects"": [],
                    ""filters"": [],
                    ""handwrites"": [],
                    ""stickers"": [],
                    ""texts"": [],
                    ""videos"": []
                },
                ""last_modified_platform"": {
                    ""app_id"": 359289,
                    ""app_source"": ""cc"",
                    ""app_version"": ""7.1.0"",
                    ""device_id"": ""cd948eacabff45194ad4747ff927f57d"",
                    ""hard_disk_id"": ""eb4c649b14ef4dfb1fa8c754d066a924"",
                    ""mac_address"": ""1f85af5ade9f28781d0d99369bfdefda"",
                    ""os"": ""windows"",
                    ""os_version"": ""10.0.26100""
                },
                ""lyrics_effects"": [],
                ""materials"": {
                    ""audios"": [],
                    ""videos"": [],
                    ""texts"": [],
                    ""beats"": [],
                    ""canvases"": [],
                    ""material_colors"": [],
                    ""placeholder_infos"": [],
                    ""sound_channel_mappings"": [],
                    ""speeds"": [],
                    ""vocal_separations"": []
                },
                ""mutable_config"": null,
                ""name"": """",
                ""new_version"": ""144.0.0"",
                ""path"": """",
                ""platform"": {
                    ""app_id"": 359289,
                    ""app_source"": ""cc"",
                    ""app_version"": ""7.1.0"",
                    ""device_id"": ""cd948eacabff45194ad4747ff927f57d"",
                    ""hard_disk_id"": ""eb4c649b14ef4dfb1fa8c754d066a924"",
                    ""mac_address"": ""1f85af5ade9f28781d0d99369bfdefda"",
                    ""os"": ""windows"",
                    ""os_version"": ""10.0.26100""
                },
                ""relationships"": [],
                ""render_index_track_mode_on"": true,
                ""retouch_cover"": null,
                ""smart_ads_info"": {
                    ""draft_url"": """",
                    ""page_from"": """",
                    ""routine"": """"
                },
                ""source"": ""default"",
                ""static_cover_image_path"": """",
                ""time_marks"": null,
                ""tracks"": [],
                ""uneven_animation_template_info"": {
                    ""composition"": """",
                    ""content"": """",
                    ""order"": """",
                    ""sub_template_info_list"": []
                },
                ""update_time"": 0,
                ""version"": 360000
            }";
        }

        /// <summary>
        /// Find latest video, audio, and SRT files from configured directories
        /// </summary>
        /// <param name="downloadDir">Download directory for video/audio</param>
        /// <param name="mcpDir">MCP directory for SRT files</param>
        /// <returns>Tuple of (videoPath, audioPath, srtPath) or null if any file not found</returns>
        public (string videoPath, string audioPath, string srtPath)? FindLatestFiles(string downloadDir, string mcpDir)
        {
            try
            {
                _logger.Information("🔍 CAPCUT: Finding latest files...");
                _logger.Information("   Download dir: {DownloadDir}", downloadDir);
                _logger.Information("   MCP dir: {McpDir}", mcpDir);

                // Validate directories
                if (!Directory.Exists(downloadDir))
                {
                    _logger.Error("❌ CAPCUT: Download directory not found: {Path}", downloadDir);
                    return null;
                }

                if (!Directory.Exists(mcpDir))
                {
                    _logger.Error("❌ CAPCUT: MCP directory not found: {Path}", mcpDir);
                    return null;
                }

                // Find latest video (multiple formats) - Sắp xếp theo thời gian sửa đổi
                var videoExtensions = new[] { "*.mp4", "*.mkv", "*.avi", "*.mov", "*.ts", "*.flv", "*.wmv", "*.webm" };
                var videoFiles = videoExtensions
                    .SelectMany(ext => Directory.GetFiles(downloadDir, ext, SearchOption.TopDirectoryOnly))
                    .OrderByDescending(f => File.GetLastWriteTime(f))
                    .ToList();

                if (videoFiles.Count == 0)
                {
                    _logger.Error("❌ CAPCUT: No video files found in {Path}", downloadDir);
                    return null;
                }

                var latestVideo = videoFiles[0];
                _logger.Information("   ✅ Latest video: {File} (modified: {Time})", Path.GetFileName(latestVideo), File.GetLastWriteTime(latestVideo));

                // Find latest audio (multiple formats) - Sắp xếp theo thời gian sửa đổi
                var audioExtensions = new[] { "*.mp3", "*.wav", "*.m4a", "*.aac", "*.flac", "*.ogg", "*.wma" };
                var audioFiles = audioExtensions
                    .SelectMany(ext => Directory.GetFiles(downloadDir, ext, SearchOption.TopDirectoryOnly))
                    .OrderByDescending(f => File.GetLastWriteTime(f))
                    .ToList();

                if (audioFiles.Count == 0)
                {
                    _logger.Error("❌ CAPCUT: No audio files found in {Path}", downloadDir);
                    return null;
                }

                var latestAudio = audioFiles[0];
                _logger.Information("   ✅ Latest audio: {File} (modified: {Time})", Path.GetFileName(latestAudio), File.GetLastWriteTime(latestAudio));

                // Find latest SRT (.srt) - Sắp xếp theo thời gian sửa đổi
                var srtFiles = Directory.GetFiles(mcpDir, "*.srt", SearchOption.TopDirectoryOnly)
                    .OrderByDescending(f => File.GetLastWriteTime(f))
                    .ToList();

                if (srtFiles.Count == 0)
                {
                    _logger.Error("❌ CAPCUT: No SRT files found in {Path}", mcpDir);
                    return null;
                }

                var latestSrt = srtFiles[0];
                _logger.Information("   ✅ Latest SRT: {File} (modified: {Time})", Path.GetFileName(latestSrt), File.GetLastWriteTime(latestSrt));

                _logger.Information("✅ CAPCUT: Found all latest files");
                return (latestVideo, latestAudio, latestSrt);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ CAPCUT: Error finding latest files");
                return null;
            }
        }

        private class SrtEntry
        {
            public TimeSpan StartTime { get; set; }
            public TimeSpan EndTime { get; set; }
            public string Text { get; set; } = string.Empty;
        }

        /// <summary>
        /// Detect CapCut executable path (học từ 1old)
        /// </summary>
        public string? DetectCapCutPath()
        {
            try
            {
                _logger.Debug("🔍 CAPCUT: Detecting CapCut path on Windows");

                // Method 1: Try "where" command (fastest)
                try
                {
                    _logger.Debug("🔍 CAPCUT: Trying 'where CapCut.exe' command");
                    var startInfo = new ProcessStartInfo
                    {
                        FileName = "where",
                        Arguments = "CapCut.exe",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using (var process = Process.Start(startInfo))
                    {
                        if (process != null)
                        {
                            var output = process.StandardOutput.ReadToEnd();
                            process.WaitForExit();

                            if (process.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                            {
                                var path = output.Trim().Split('\n')[0].Trim();
                                if (File.Exists(path))
                                {
                                    _logger.Information("✅ CAPCUT: Found CapCut.exe via 'where' command: {Path}", path);
                                    return path;
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "⚠️ CAPCUT: 'where' command failed");
                }

                // Method 2: Search in Start Menu shortcuts
                _logger.Debug("🔍 CAPCUT: Searching in Start Menu shortcuts");
                var startMenuPaths = new[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs")
                };

                foreach (var startMenuPath in startMenuPaths)
                {
                    if (!Directory.Exists(startMenuPath))
                        continue;

                    _logger.Debug("🔍 CAPCUT: Searching in: {Path}", startMenuPath);

                    foreach (var file in Directory.GetFiles(startMenuPath, "*.lnk", SearchOption.AllDirectories))
                    {
                        if (file.ToLower().Contains("capcut"))
                        {
                            _logger.Debug("🔍 CAPCUT: Found shortcut: {File}", file);

                            // Parse shortcut using PowerShell
                            try
                            {
                                var psCommand = $"(New-Object -ComObject WScript.Shell).CreateShortcut('{file}').TargetPath";
                                var psStartInfo = new ProcessStartInfo
                                {
                                    FileName = "powershell",
                                    Arguments = $"-Command \"{psCommand}\"",
                                    RedirectStandardOutput = true,
                                    RedirectStandardError = true,
                                    UseShellExecute = false,
                                    CreateNoWindow = true
                                };

                                using (var psProcess = Process.Start(psStartInfo))
                                {
                                    if (psProcess != null)
                                    {
                                        var targetPath = psProcess.StandardOutput.ReadToEnd().Trim();
                                        psProcess.WaitForExit();

                                        if (psProcess.ExitCode == 0 && File.Exists(targetPath))
                                        {
                                            _logger.Information("✅ CAPCUT: Found CapCut.exe via shortcut: {Path}", targetPath);
                                            return targetPath;
                                        }
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.Debug(ex, "⚠️ CAPCUT: Failed to parse shortcut: {File}", file);
                            }
                        }
                    }
                }

                // Method 3: Common installation paths
                _logger.Debug("🔍 CAPCUT: Searching in common installation paths");
                var commonPaths = new[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CapCut", "CapCut.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "CapCut", "CapCut.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "CapCut", "CapCut.exe")
                };

                foreach (var path in commonPaths)
                {
                    if (File.Exists(path))
                    {
                        _logger.Information("✅ CAPCUT: Found CapCut.exe in common path: {Path}", path);
                        return path;
                    }
                }

                _logger.Warning("⚠️ CAPCUT: CapCut.exe not found");
                return null;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ CAPCUT: Error detecting CapCut path");
                return null;
            }
        }

        /// <summary>
        /// Launch CapCut application (học từ 1old)
        /// </summary>
        public bool LaunchCapCut()
        {
            try
            {
                var capCutPath = DetectCapCutPath();

                if (string.IsNullOrEmpty(capCutPath))
                {
                    _logger.Warning("⚠️ CAPCUT: Cannot launch - CapCut.exe not found");
                    return false;
                }

                _logger.Information("🚀 CAPCUT: Launching CapCut from: {Path}", capCutPath);

                // Launch CapCut (KHÔNG ĐÓNG trước - học từ 1old)
                var startInfo = new ProcessStartInfo
                {
                    FileName = capCutPath,
                    UseShellExecute = true,
                    CreateNoWindow = false
                };

                Process.Start(startInfo);

                _logger.Information("✅ CAPCUT: CapCut launched successfully");
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ CAPCUT: Error launching CapCut");
                return false;
            }
        }
    }
}

