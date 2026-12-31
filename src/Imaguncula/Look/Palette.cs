// Licensed under the Apache License 2.0.
using System.Windows;
using Roda.Common;

namespace Imaguncula.Look;

/// <summary>Imaguncula's two looks: Metal Light and Dark.</summary>
internal static class Palette
{
    public static bool Dark { get; private set; }

    public static void Apply(ResourceDictionary into)
    {
        Dark = RodaSettings.IsDark;
        into.MergedDictionaries.Add(RodaSettings.Colours(Dark));
        into.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/Imaguncula;component/Look/Controls.xaml", UriKind.Relative) });
    }
}
