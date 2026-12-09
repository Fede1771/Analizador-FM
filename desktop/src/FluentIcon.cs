using System.Windows;

using System.Windows.Documents;
using System.Windows.Media;

namespace FmGraphicsStudio;

/// <summary>Decorative vector icon. Visible button labels carry the accessible name.</summary>
public sealed class FluentIcon : FrameworkElement
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(nameof(Kind), typeof(string), typeof(FluentIcon),
        new FrameworkPropertyMetadata("info", FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(FluentIcon),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty SymbolProperty = DependencyProperty.RegisterAttached("Symbol", typeof(string), typeof(FluentIcon), new PropertyMetadata("info"));
    public static string GetSymbol(DependencyObject target) => (string)target.GetValue(SymbolProperty);
    public static void SetSymbol(DependencyObject target, string value) => target.SetValue(SymbolProperty, value);
    public string Kind { get => (string)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
    private static readonly Lazy<ResourceDictionary> Fallback = new(() => new ResourceDictionary {
        Source = new Uri("/FMHub;component/Themes/FluentIcons.xaml", UriKind.Relative) });

    public FluentIcon()
    {
        Width = Height = 18; IsHitTestVisible = false; Focusable = false;

    }

    protected override void OnRender(DrawingContext context)
    {
        base.OnRender(context);
        var key = "Fluent." + Kind;
        var geometry = TryFindResource(key) as Geometry ?? Fallback.Value[key] as Geometry;
        if (geometry is null) return;
        var scale = Math.Min(ActualWidth, ActualHeight) / 24;
        if (scale <= 0) return;
        context.PushTransform(new TranslateTransform((ActualWidth - scale * 24) / 2, (ActualHeight - scale * 24) / 2));
        context.PushTransform(new ScaleTransform(scale, scale));
        context.DrawGeometry(Foreground, null, geometry);
        context.Pop(); context.Pop();
    }
}
