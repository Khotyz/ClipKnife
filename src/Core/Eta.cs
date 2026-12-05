using System;
using System.Collections.Generic;

namespace ClipKnife.Core
{
    public class EtaEstimator
    {
        const int Window = 10;
        const int Needed = 4;
        readonly Queue<double[]> samples = new Queue<double[]>();

        public void Add(double wallSeconds, double outSeconds)
        {
            samples.Enqueue(new[] { wallSeconds, outSeconds });
            while (samples.Count > Window) samples.Dequeue();
        }

        public double Remaining(double duration)
        {
            if (duration <= 0 || samples.Count < Needed) return -1;
            var list = samples.ToArray();
            double[] first = list[0], last = list[list.Length - 1];
            if (last[1] / duration < 0.03) return -1;
            double wall = last[0] - first[0], media = last[1] - first[1];
            if (wall <= 0 || media <= 0) return -1;
            double rate = media / wall;
            double spread = 0;
            for (int i = 1; i < list.Length; i++)
            {
                double dw = list[i][0] - list[i - 1][0];
                double d = (list[i][1] - list[i - 1][1]) - rate * dw;
                spread += Math.Abs(d);
            }
            if (spread / media > 0.6) return -1;
            return Math.Max(0, duration - last[1]) / rate;
        }

        public static string Short(double seconds)
        {
            int s = (int)Math.Ceiling(seconds);
            if (s < 60) return s + "s";
            if (s < 3600) return s / 60 + "m " + (s % 60).ToString("00") + "s";
            return s / 3600 + "h " + (s / 60 % 60).ToString("00") + "m";
        }
    }
}
