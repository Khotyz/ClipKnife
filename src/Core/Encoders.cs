using System.Collections.Generic;

namespace ClipKnife.Core
{
    public enum Codec { H264, Hevc, Av1 }

    /// <summary>
    /// AMD AMF encoder settings. This is the single place to edit when adding other vendors
    /// (NVENC, Quick Sync) or a software encoder.
    /// </summary>
    public class Encoders
    {
        /// <summary>Used by the automated tests, which run on machines without an AMD GPU.</summary>
        public bool SoftwareForTests;

        public string Name(Codec c)
        {
            if (SoftwareForTests) return c == Codec.H264 ? "libx264" : c == Codec.Hevc ? "libx265" : "libaom-av1";
            return c == Codec.H264 ? "h264_amf" : c == Codec.Hevc ? "hevc_amf" : "av1_amf";
        }

        /// <summary>Target bitrate mode, used by the size compressor.</summary>
        public List<string> Bitrate(Codec c, int kbps)
        {
            var a = new List<string> { "-c:v", Name(c) };
            if (SoftwareForTests) a.AddRange(new[] { "-preset", "ultrafast" });
            else a.AddRange(new[] { "-quality", "quality", "-rc", "vbr_peak" });
            a.AddRange(new[] { "-b:v", kbps + "k", "-maxrate", (int)(kbps * 1.1) + "k", "-bufsize", (kbps * 2) + "k" });
            Tags(c, a);
            return a;
        }

        /// <summary>Constant quality mode (lower QP means better quality and bigger files).</summary>
        public List<string> Quality(Codec c, int qp)
        {
            var a = new List<string> { "-c:v", Name(c) };
            if (SoftwareForTests) a.AddRange(new[] { "-preset", "ultrafast", "-crf", qp.ToString() });
            else
            {
                a.AddRange(new[] { "-usage", "transcoding", "-quality", "quality", "-rc", "cqp",
                                   "-qp_i", qp.ToString(), "-qp_p", qp.ToString() });
                if (c == Codec.H264) a.AddRange(new[] { "-qp_b", (qp + 2).ToString() });
            }
            Tags(c, a);
            return a;
        }

        void Tags(Codec c, List<string> a)
        {
            if (c == Codec.Hevc) a.AddRange(new[] { "-tag:v", "hvc1" });
            if (c == Codec.H264 && !SoftwareForTests) a.AddRange(new[] { "-profile:v", "high" });
        }

        /// <summary>Encodes a few blank frames to find out whether the GPU and driver support a codec.</summary>
        public bool Works(string ffmpeg, Codec c)
        {
            var r = Proc.Run(ffmpeg, new[] { "-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "color=s=640x360:r=30:d=0.2",
                                             "-vf", "format=yuv420p", "-c:v", Name(c), "-f", "null", "-" }, 20000);
            return r.Code == 0;
        }
    }
}
