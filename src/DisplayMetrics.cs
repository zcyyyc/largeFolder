using System;

namespace LargeFolder
{
    /// <summary>
    /// Item grid metrics for one display scale. Pure values only: no WPF or Win32 types,
    /// so every number used by the window is also reachable from the test harness.
    /// </summary>
    public sealed class CardMetrics
    {
        public const double MinScale = 0.8;
        public const double MaxScale = 2.0;
        public const double DefaultScale = 1.0;

        // Design values at 100%. Kept here so the renderer never repeats a magic number.
        public const double CompactCell = 56;
        public const double CompactTileWidth = 52;
        public const double CompactTileHeight = 56;
        public const double CompactIcon = 26;
        public const double CompactImageRow = 30;
        public const double CompactLabelHeight = 26;
        public const double CompactLabelFont = 10;
        public const double CompactLabelLine = 13;
        public const double CompactItemMargin = 2;
        public const double CompactWidthInset = 30;
        public const double CompactHeaderOffset = 56;
        public const double CompactMoreOffset = 24;

        public const double ExpandedCellWidth = 80;
        public const double ExpandedCellHeight = 86;
        public const double ExpandedTileWidth = 66;
        public const double ExpandedTileHeight = 72;
        public const double ExpandedIcon = 34;
        public const double ExpandedImageRow = 42;
        public const double ExpandedLabelHeight = 30;
        public const double ExpandedLabelFont = 11;
        public const double ExpandedLabelLine = 15;
        public const double ExpandedPadding = 7;
        public const double ExpandedWidthInset = 59;
        public const double ExpandedHeaderOffset = 82;

        public readonly bool Expanded;
        public readonly double Scale;
        public readonly double CellWidth;
        public readonly double CellHeight;
        public readonly double TileWidth;
        public readonly double TileHeight;
        public readonly double IconSize;
        public readonly double ImageRowHeight;
        public readonly double LabelHeight;
        public readonly double LabelFontSize;
        public readonly double LabelLineHeight;
        public readonly double ItemMargin;
        public readonly double ItemPadding;

        private CardMetrics(bool expanded, double scale)
        {
            Expanded = expanded;
            Scale = scale;
            if (expanded)
            {
                CellWidth = ExpandedCellWidth * scale;
                CellHeight = ExpandedCellHeight * scale;
                TileWidth = ExpandedTileWidth * scale;
                TileHeight = ExpandedTileHeight * scale;
                IconSize = ExpandedIcon * scale;
                ImageRowHeight = ExpandedImageRow * scale;
                LabelHeight = ExpandedLabelHeight * scale;
                // A 0.8 scale would render 8.8px text; keep the floor readable instead.
                LabelFontSize = Math.Max(9.5, ExpandedLabelFont * scale);
                LabelLineHeight = Math.Max(LabelFontSize + 2, ExpandedLabelLine * scale);
                ItemMargin = 0;
                ItemPadding = ExpandedPadding * scale;
            }
            else
            {
                CellWidth = CompactCell * scale;
                CellHeight = CompactCell * scale;
                TileWidth = CompactTileWidth * scale;
                TileHeight = CompactTileHeight * scale;
                IconSize = CompactIcon * scale;
                ImageRowHeight = CompactImageRow * scale;
                LabelHeight = CompactLabelHeight * scale;
                LabelFontSize = Math.Max(9, CompactLabelFont * scale);
                LabelLineHeight = Math.Max(LabelFontSize + 1, CompactLabelLine * scale);
                ItemMargin = CompactItemMargin * scale;
                ItemPadding = 0;
            }
        }

        public static CardMetrics ForCompact(double scale) { return new CardMetrics(false, Normalize(scale)); }

        public static CardMetrics ForExpanded(double scale) { return new CardMetrics(true, Normalize(scale)); }

        /// <summary>Zero, negative and non-finite values fall back to 100%; everything else is clamped.</summary>
        public static double Normalize(double scale)
        {
            if (Double.IsNaN(scale) || Double.IsInfinity(scale) || scale <= 0) return DefaultScale;
            return Math.Max(MinScale, Math.Min(MaxScale, scale));
        }

        public static int CompactColumns(double width, double scale)
        {
            return CellCount(width - CompactWidthInset, 2, CompactCell * Normalize(scale));
        }

        public static int CompactRows(double height, double scale, bool reserveMore)
        {
            double offset = reserveMore ? CompactHeaderOffset + CompactMoreOffset : CompactHeaderOffset;
            return CellCount(height - offset, 1, CompactCell * Normalize(scale));
        }

        public static int ExpandedColumns(double width, double scale)
        {
            return CellCount(width - ExpandedWidthInset, 1, ExpandedCellWidth * Normalize(scale));
        }

        public static double CompactAutoHeight(int count, int columns, double scale)
        {
            count = Math.Max(0, count);
            columns = Math.Max(1, columns);
            CardMetrics metrics = ForCompact(scale);
            int rows = Math.Max(1, (Math.Min(4, count) + columns - 1) / columns);
            bool hasMore = count > columns * rows;
            return CompactHeaderOffset + rows * metrics.CellHeight + (hasMore ? CompactMoreOffset : 0);
        }

        public static double ExpandedAutoHeight(int count, int columns, double scale)
        {
            count = Math.Max(0, count);
            columns = Math.Max(1, columns);
            if (count == 0) return ExpandedHeaderOffset + 110;
            CardMetrics metrics = ForExpanded(scale);
            int rows = Math.Max(1, (count + columns - 1) / columns);
            return ExpandedHeaderOffset + rows * metrics.CellHeight;
        }

        public static double MinCompactWidth(double scale)
        {
            return Math.Max(CardGeometry.MinCompactWidth, CompactWidthInset + 2 * CompactCell * Normalize(scale));
        }

        public static double MinCompactHeight(double scale)
        {
            return Math.Max(CardGeometry.MinCompactHeight, CompactHeaderOffset + CompactCell * Normalize(scale));
        }

        public static double MinExpandedWidth(double scale)
        {
            return Math.Max(CardGeometry.MinExpandedWidth, ExpandedWidthInset + ExpandedCellWidth * Normalize(scale));
        }

        public static double MinExpandedHeight(double scale)
        {
            return Math.Max(CardGeometry.MinExpandedHeight, ExpandedHeaderOffset + ExpandedCellHeight * Normalize(scale));
        }

        private static int CellCount(double available, int minimum, double cell)
        {
            if (Double.IsNaN(available) || Double.IsInfinity(available)) return minimum;
            double cells = Math.Floor(available / cell);
            if (cells >= Int32.MaxValue) return Int32.MaxValue;
            return cells <= minimum ? minimum : (int)cells;
        }
    }
}
