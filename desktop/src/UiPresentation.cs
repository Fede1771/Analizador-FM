using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FmGraphicsStudio;

public partial class MainWindow
{
    private bool _savedMerge = true;
    private bool? _compactLayout;

    private Brush ThemeBrush(string key) => (Brush)FindResource(key);

    private void UpdatePresentation()
    {
        if (!_initialized) return;
        var working = _busy || _saving;
        if (working) GenerateButton.IsEnabled = false;
        ApplyAllButton.IsEnabled = _root is not null && _rows.Count > 0 && !working && !_updating;
        ApplyAllButton.ToolTip = $"Aplicar {_currentPreset.Name} a las {_rows.Count:N0} imágenes del pack, incluidas las excluidas. No guarda el XML.";
        RuleScopeText.Text = $"Regla elegida: {_currentPreset.Name}. " + (_root is null
            ? "Se usará para las imágenes nuevas al cargar."
            : "Aplicar cambia todo el pack; generar guarda el XML.");

        var optionsChanged = _root is not null && (MergeCheck.IsChecked == true) != _savedMerge;
        var pending = _validation.PendingCount;
        SaveStateText.Foreground = ThemeBrush(working ? "TextBrush" : pending > 0 || optionsChanged ? "WarningBrush" : "AccentTextBrush");
        SaveStateIcon.Kind = working ? "arrowSync" : pending > 0 || optionsChanged ? "warning" : _root is null ? "folderOpen" : "checkmarkCircle";
        SaveStateText.Text = working ? "Operación en curso"
            : _root is null ? "Elegí una carpeta para empezar"
            : _rows.Count == 0 ? "Carpeta sin imágenes compatibles"
            : pending > 0 ? $"{pending:N0} {(pending == 1 ? "imagen" : "imágenes")} con cambios sin guardar"
            : optionsChanged ? "Opciones de generación sin guardar"
            : "Sin cambios pendientes";

        var reason = working ? "Podés cancelar la operación con el botón Cancelar o con Esc."
            : _updating ? "Actualizando la validación del pack…"
            : _root is null ? "Las imágenes originales se conservan."
            : _rows.Count == 0 ? "Elegí una carpeta con PNG, JPG, JPEG o WebP."
            : MergeCheck.IsChecked == true && _configError is not null ? "El XML anterior no se pudo leer. Revisalo o desactivá Conservar otros mapeos."
            : _invalid > 0 ? $"Corregí o excluí las {_invalid:N0} imágenes con problemas para generar."
            : _rows.Count == _excluded ? "Incluí al menos una imagen para generar."
            : "Generar guarda todas las imágenes incluidas, también las de otras páginas y filtros. (Ctrl+S)";
        GenerationHintText.Text = reason;
        GenerateButton.ToolTip = reason;
        AutomationProperties.SetHelpText(GenerateButton, reason);
        UpdateEmptyState();
    }

    private void UpdateEmptyState()
    {
        EmptyState.Visibility = _matches.Count == 0 && !_busy ? Visibility.Visible : Visibility.Collapsed;
        if (_root is null)
        {
            EmptyStateTitle.Text = "Tu próximo pack empieza acá";
            EmptyStateDescription.Text = "Arrastrá una carpeta de imágenes o usá Elegir carpeta.";
            EmptyStateAction.Content = "Elegir carpeta…";
        }
        else if (_rows.Count == 0)
        {
            EmptyStateTitle.Text = "No encontramos imágenes compatibles";
            EmptyStateDescription.Text = "Elegí otra carpeta o activá Incluir subcarpetas en Opciones de generación. Se omiten iconfaces y archivos disponibles solo en la nube.";
            EmptyStateAction.Content = "Elegir otra carpeta…";
        }
        else
        {
            EmptyStateTitle.Text = "No hay coincidencias";
            EmptyStateDescription.Text = "Probá con otro nombre o ID, o quitá la búsqueda y los filtros para volver al pack completo.";
            EmptyStateAction.Content = "Mostrar todas las imágenes";
        }
    }

    private void EmptyStateAction_Click(object sender, RoutedEventArgs e)
    {
        if (_root is null || _rows.Count == 0) Browse_Click(sender, e);
        else
        {
            _filterMode = FilterMode.All;
            SearchBox.Text = "";
            _page = 0;
            UpdateFilterBadgeVisuals();
            RefreshSummary();
            SearchBox.Focus();
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (AnalyzerActive) return;
        if (e.Key == Key.Escape && (_busy || _saving))
        {
            CancelOperation_Click(sender, e);
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers != ModifierKeys.Control || !MainSurface.IsEnabled || _busy) return;
        if (e.Key == Key.F) { SearchBox.Focus(); SearchBox.SelectAll(); e.Handled = true; }
        else if (e.Key == Key.O) { Browse_Click(sender, e); e.Handled = true; }
        else if (e.Key == Key.S && GenerateButton.IsEnabled) { Generate_Click(sender, e); e.Handled = true; }
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateResponsiveLayout();

    private void MainViewport_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateSurfaceHeight();
    private void GenerationOptions_Changed(object sender, RoutedEventArgs e) => UpdateSurfaceHeight();

    private void UpdateSurfaceHeight()
    {
        if (!_initialized || MainViewport.ActualHeight == 0) return;
        // Bound the star-sized DataGrid inside the outer scroll viewport. The
        // footer stays fixed while extra controls scroll on small Windows desks.
        var minimum = 480 + (_compactLayout == true && CompactPreviewExpander.IsExpanded ? 200 : 0)
            + (GenerationOptionsExpander.IsExpanded ? 160 : 0);
        MainSurface.Height = Math.Max(minimum, MainViewport.ActualHeight - MainSurface.Margin.Top - MainSurface.Margin.Bottom);
    }

    private void CompactPreview_Changed(object sender, RoutedEventArgs e)
    {
        if (_compactLayout == true)
            PreviewPanel.Visibility = CompactPreviewExpander.IsExpanded ? Visibility.Visible : Visibility.Collapsed;
        UpdateSurfaceHeight();
    }

    private void UpdateResponsiveLayout()
    {
        if (!_initialized || ActualWidth == 0) return;
        var compact = ActualWidth < 1080 || ActualHeight < 720;
        if (_compactLayout == compact) return;
        _compactLayout = compact;
        PreviewGapColumn.Width = new GridLength(compact ? 0 : 16);
        PreviewColumn.Width = new GridLength(compact ? 0 : 242);
        PreviewHeading.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        CompactPreviewExpander.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
        PreviewContentGrid.ColumnDefinitions.Clear();
        Grid.SetRow(PreviewPanel, compact ? 2 : 0);
        Grid.SetColumn(PreviewPanel, compact ? 0 : 2);
        Grid.SetColumnSpan(PreviewPanel, compact ? 3 : 1);
        PreviewPanel.Margin = compact ? new Thickness(0, 8, 0, 0) : new Thickness(0);
        PreviewPanel.Visibility = !compact || CompactPreviewExpander.IsExpanded ? Visibility.Visible : Visibility.Collapsed;
        if (compact)
        {
            PreviewContentGrid.ColumnDefinitions.Add(new() { Width = new GridLength(130) });
            PreviewContentGrid.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        }
        Grid.SetRow(PreviewImageArea, compact ? 0 : 1);
        Grid.SetRowSpan(PreviewImageArea, compact ? 6 : 1);
        PreviewImageArea.Height = compact ? 120 : double.NaN;
        PreviewImageArea.Margin = compact ? new Thickness(0, 0, 16, 0) : new Thickness(0, 0, 0, 18);
        var details = new FrameworkElement[] { SelectedName, SelectedDimensionsText, SelectedRuleName, TechnicalTargetExpander };
        for (var i = 0; i < details.Length; i++)
        {
            Grid.SetColumn(details[i], compact ? 1 : 0);
            Grid.SetRow(details[i], compact ? i : i + 2);
        }
        for (var i = 0; i < PreviewContentGrid.RowDefinitions.Count; i++)
            PreviewContentGrid.RowDefinitions[i].Height = !compact && i == 1 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
        TechnicalTargetExpander.Margin = new Thickness(0, compact ? 8 : 24, 0, 0);
        UpdateSurfaceHeight();
    }
}
