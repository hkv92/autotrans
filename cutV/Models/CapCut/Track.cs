using System.Collections.Generic;
using Newtonsoft.Json;

namespace cutV.Models.CapCut
{
    public class Track
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("segments")]
        public List<Segment> Segments { get; set; } = new List<Segment>();

        [JsonProperty("type")]
        public string Type { get; set; } = string.Empty; // "video", "audio", "text"

        [JsonProperty("attribute")]
        public int Attribute { get; set; }

        [JsonProperty("flag")]
        public int Flag { get; set; }

        [JsonProperty("is_default_name")]
        public bool IsDefaultName { get; set; } = true;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;
    }

    public class Segment
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("material_id")]
        public string MaterialId { get; set; } = string.Empty;

        [JsonProperty("clip")]
        public ClipInfo? Clip { get; set; }

        [JsonProperty("extra_material_refs")]
        public List<string>? ExtraMaterialRefs { get; set; }

        [JsonProperty("source_timerange")]
        public TimeRange? SourceTimerange { get; set; }

        [JsonProperty("target_timerange")]
        public TimeRange TargetTimerange { get; set; } = new TimeRange();

        [JsonProperty("uniform_scale")]
        public UniformScale? UniformScale { get; set; }

        [JsonProperty("volume")]
        public double? Volume { get; set; }

        [JsonProperty("visible")]
        public bool? Visible { get; set; }
    }

    public class ClipInfo
    {
        [JsonProperty("alpha")]
        public double Alpha { get; set; } = 1.0;

        [JsonProperty("flip")]
        public FlipInfo Flip { get; set; } = new FlipInfo();

        [JsonProperty("rotation")]
        public double Rotation { get; set; } = 0.0;

        [JsonProperty("scale")]
        public ScaleInfo Scale { get; set; } = new ScaleInfo();

        [JsonProperty("transform")]
        public TransformInfo Transform { get; set; } = new TransformInfo();
    }

    public class FlipInfo
    {
        [JsonProperty("horizontal")]
        public bool Horizontal { get; set; }

        [JsonProperty("vertical")]
        public bool Vertical { get; set; }
    }

    public class ScaleInfo
    {
        [JsonProperty("x")]
        public double X { get; set; } = 1.0;

        [JsonProperty("y")]
        public double Y { get; set; } = 1.0;
    }

    public class TransformInfo
    {
        [JsonProperty("x")]
        public double X { get; set; } = 0.0;

        [JsonProperty("y")]
        public double Y { get; set; } = 0.0;
    }

    public class TimeRange
    {
        [JsonProperty("duration")]
        public long Duration { get; set; }

        [JsonProperty("start")]
        public long Start { get; set; }
    }

    public class UniformScale
    {
        [JsonProperty("on")]
        public bool On { get; set; } = true;

        [JsonProperty("value")]
        public double Value { get; set; } = 1.0;
    }
}

