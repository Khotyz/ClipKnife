using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using ClipKnife.Core;

namespace ClipKnife.App
{
    public partial class MainView
    {
        static readonly Regex[] TipFamilies =
        {
            new Regex(@"^(VtZ)\d+$"), new Regex(@"^(GfW)\d+$"), new Regex(@"^(GfF)\d+$"),
            new Regex(@"^(CvR)\d+$"), new Regex(@"^(CvF)\d+$"), new Regex(@"^(AdRot)"),
            new Regex(@"^[A-Z][a-z]{1,2}(QHigh|QMid|QLow)$"), new Regex(@"^[A-Z][a-z]{1,2}(H264|Hevc|Av1)$"), new Regex(@"^[A-Z][a-z]{1,2}(Mp4|Mkv|Mov)$")
        };

        static string TipKey(string name)
        {
            if (Strings.Has("tip_" + name)) return "tip_" + name;
            if (name.StartsWith("CrA")) return "tip_CrAspect";
            if (name == "TrBack1" || name == "TrBackF" || name == "TrFwdF" || name == "TrFwd1") return "tip_TrNudge";
            if (Regex.IsMatch(name, "^Au(M4a|Wav|Flac|Opus|Aac)$")) return "tip_AuFormat";
            foreach (var pattern in TipFamilies)
            {
                var m = pattern.Match(name);
                if (m.Success && Strings.Has("tip_" + m.Groups[1].Value)) return "tip_" + m.Groups[1].Value;
            }
            return null;
        }

        void ApplyTips(DependencyObject parent)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(parent))
            {
                var node = child as DependencyObject;
                if (node == null) continue;
                var element = node as FrameworkElement;
                string key = element != null && !string.IsNullOrEmpty(element.Name) ? TipKey(element.Name) : null;
                if (key != null)
                {
                    element.ToolTip = new TextBlock { Text = Strings.Get(key), TextWrapping = TextWrapping.Wrap, MaxWidth = 320 };
                    ToolTipService.SetInitialShowDelay(element, 400);
                    ToolTipService.SetShowDuration(element, 20000);
                    ToolTipService.SetShowOnDisabled(element, true);
                }
                ApplyTips(node);
            }
        }
    }
}
