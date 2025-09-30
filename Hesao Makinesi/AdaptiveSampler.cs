using System;
using System.Collections.Generic;

namespace Hesap_Makinesi
{
    public static class AdaptiveSampler
    {
        public static int SamplesForScale(double scale, double canvasWidth)
        {
            double baseSamples = 800.0;
            double s = Math.Max(0.001, scale);
            int samples = (int)(baseSamples * s);
            if (samples < 150) samples = 150;
            if (samples > 6000) samples = 6000;
            return samples;
        }

        public static List<PointD> DownsamplePoints(IList<PointD> pts, double maxMarkers)
        {
            var outp = new List<PointD>();
            if (pts == null) return outp;
            if (pts.Count <= maxMarkers)
            {
                outp.AddRange(pts);
                return outp;
            }
            int step = Math.Max(1, (int)Math.Ceiling((double)pts.Count / maxMarkers));
            for (int i = 0; i < pts.Count; i += step) outp.Add(pts[i]);
            return outp;
        }
    }
}
