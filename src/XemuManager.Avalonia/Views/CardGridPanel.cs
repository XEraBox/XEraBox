using Avalonia;
using Avalonia.Controls;

namespace XemuManager.Ui.Views;

/// <summary>
/// Game cards in rows. The number of columns follows the width, like the old library:
/// as many cards as fit; each column gets an equal share of the width.
/// </summary>
public class CardGridPanel : Panel
{
    public static readonly StyledProperty<double> CardWidthProperty =
        AvaloniaProperty.Register<CardGridPanel, double>(nameof(CardWidth), 146);

    static CardGridPanel() => AffectsMeasure<CardGridPanel>(CardWidthProperty);

    /// <summary>The width of one card; the zoom slider changes it.</summary>
    public double CardWidth
    {
        get => GetValue(CardWidthProperty);
        set => SetValue(CardWidthProperty, value);
    }

    private const double ColumnGap = 16;
    private const double RowGap = 20;
    private const double MinimumGap = 36;

    private int ColumnsFor(double width) =>
        Math.Max(1, (int)((width + MinimumGap) / (CardWidth + MinimumGap)));

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? CardWidth : availableSize.Width;
        var columns = ColumnsFor(width);
        var cell = (width - ColumnGap * (columns - 1)) / columns;

        double height = 0, rowHeight = 0;
        for (var i = 0; i < Children.Count; i++)
        {
            Children[i].Measure(new Size(Math.Max(cell, 0), double.PositiveInfinity));
            rowHeight = Math.Max(rowHeight, Children[i].DesiredSize.Height);

            if ((i + 1) % columns == 0 || i == Children.Count - 1)
            {
                height += rowHeight + RowGap;
                rowHeight = 0;
            }
        }

        return new Size(width, Math.Max(0, height - RowGap));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var columns = ColumnsFor(finalSize.Width);
        var cell = (finalSize.Width - ColumnGap * (columns - 1)) / columns;

        double y = 0, rowHeight = 0;
        for (var i = 0; i < Children.Count; i++)
        {
            var column = i % columns;
            var child = Children[i];
            child.Arrange(new Rect(column * (cell + ColumnGap), y, Math.Max(cell, 0), child.DesiredSize.Height));
            rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);

            if (column == columns - 1)
            {
                y += rowHeight + RowGap;
                rowHeight = 0;
            }
        }

        return finalSize;
    }
}
