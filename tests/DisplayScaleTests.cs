using System;
using System.IO;
using LargeFolder;

public static class DisplayScaleTests
{
    private static int checks;
    private static string sandbox;

    public static int Main(string[] args)
    {
        try
        {
            if (args.Length != 1) throw new ArgumentException("Expected one unique scale sandbox.");
            sandbox = Path.GetFullPath(args[0]);
            if (!String.Equals(sandbox.TrimEnd('\\'), Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) ||
                !Path.GetFileName(sandbox).StartsWith("scale-sandbox-", StringComparison.Ordinal))
                throw new ArgumentException("All test files must remain in a unique scale sandbox under tests.");
            if (!Directory.Exists(sandbox)) throw new DirectoryNotFoundException(sandbox);

            TestNormalize();
            TestLegacyMetrics();
            TestProportionalMetrics();
            TestFontFloors();
            TestColumns();
            TestAutoHeight();
            TestMinimumSizes();
            TestPreviewLayout();
            TestPersistence();

            Console.WriteLine("All " + checks + " display-scale checks passed. Test files: " + sandbox);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new Exception("FAILED: " + description);
        checks++;
        Console.WriteLine("PASS " + description);
    }

    private static bool Equal(double a, double b)
    {
        return Math.Abs(a - b) < 0.000001;
    }

    private static void Metrics(CardMetrics m, bool expanded, double scale, double cellWidth, double cellHeight,
        double tileWidth, double tileHeight, double icon, double imageRow, double labelHeight,
        double font, double line, double margin, double padding, string description)
    {
        Check(m.Expanded == expanded && Equal(m.Scale, scale) &&
            Equal(m.CellWidth, cellWidth) && Equal(m.CellHeight, cellHeight) &&
            Equal(m.TileWidth, tileWidth) && Equal(m.TileHeight, tileHeight) &&
            Equal(m.IconSize, icon) && Equal(m.ImageRowHeight, imageRow) &&
            Equal(m.LabelHeight, labelHeight) && Equal(m.LabelFontSize, font) &&
            Equal(m.LabelLineHeight, line) && Equal(m.ItemMargin, margin) && Equal(m.ItemPadding, padding),
            description);
    }

    private static void TestNormalize()
    {
        Check(Equal(CardMetrics.Normalize(0), 1), "zero scale falls back to 100%");
        Check(Equal(CardMetrics.Normalize(-2), 1), "negative scale falls back to 100%");
        Check(Equal(CardMetrics.Normalize(Double.NaN), 1), "NaN scale falls back to 100%");
        Check(Equal(CardMetrics.Normalize(Double.PositiveInfinity), 1), "infinite scale falls back to 100%");
        Check(Equal(CardMetrics.Normalize(0.5), 0.8), "scale below the range clamps to 80%");
        Check(Equal(CardMetrics.Normalize(2.5), 2), "scale above the range clamps to 200%");
        Check(Equal(CardMetrics.Normalize(1.25), 1.25), "in-range scale is preserved");
        Check(CardMetrics.MinScale == 0.8 && CardMetrics.MaxScale == 2 && CardMetrics.DefaultScale == 1, "supported range is 80% to 200%");
    }

    private static void TestLegacyMetrics()
    {
        Metrics(CardMetrics.ForCompact(1), false, 1, 56, 56, 52, 56, 26, 30, 26, 10, 13, 2, 0,
            "compact metrics at 100% match the shipped layout");
        Metrics(CardMetrics.ForExpanded(1), true, 1, 80, 86, 66, 72, 34, 42, 30, 11, 15, 0, 7,
            "expanded metrics at 100% match the shipped layout");
    }

    private static void TestProportionalMetrics()
    {
        Metrics(CardMetrics.ForCompact(1.5), false, 1.5, 84, 84, 78, 84, 39, 45, 39, 15, 19.5, 3, 0,
            "compact metrics scale by 150%");
        Metrics(CardMetrics.ForExpanded(1.5), true, 1.5, 120, 129, 99, 108, 51, 63, 45, 16.5, 22.5, 0, 10.5,
            "expanded metrics scale by 150%");
        Metrics(CardMetrics.ForCompact(2), false, 2, 112, 112, 104, 112, 52, 60, 52, 20, 26, 4, 0,
            "compact metrics scale by 200%");
        Metrics(CardMetrics.ForExpanded(2), true, 2, 160, 172, 132, 144, 68, 84, 60, 22, 30, 0, 14,
            "expanded metrics scale by 200%");

        double[] scales = new double[] { 0.8, 1, 1.2, 1.5, 2 };
        foreach (double scale in scales)
        {
            CardMetrics compact = CardMetrics.ForCompact(scale);
            CardMetrics expanded = CardMetrics.ForExpanded(scale);
            Check(Equal(compact.CellWidth, compact.TileWidth + 2 * compact.ItemMargin),
                "compact tile plus margins fills the cell at " + scale);
            Check(Equal(compact.ImageRowHeight + compact.LabelHeight, compact.TileHeight),
                "compact image row plus label fills the tile at " + scale);
            Check(Equal(expanded.CellWidth, expanded.TileWidth + 2 * expanded.ItemPadding),
                "expanded tile width plus padding fills the cell at " + scale);
            Check(Equal(expanded.CellHeight, expanded.TileHeight + 2 * expanded.ItemPadding),
                "expanded tile height plus padding fills the cell at " + scale);
            Check(Equal(expanded.ImageRowHeight + expanded.LabelHeight, expanded.TileHeight),
                "expanded image row plus label fills the tile at " + scale);
        }
    }

    private static void TestFontFloors()
    {
        Check(Equal(CardMetrics.ForCompact(0.8).LabelFontSize, 9), "compact font never drops below 9px");
        Check(Equal(CardMetrics.ForExpanded(0.8).LabelFontSize, 9.5), "expanded font never drops below 9.5px");
        Check(CardMetrics.ForCompact(0.8).LabelLineHeight >= CardMetrics.ForCompact(0.8).LabelFontSize + 1,
            "compact line height stays above the font size");
        Check(CardMetrics.ForExpanded(0.8).LabelLineHeight >= CardMetrics.ForExpanded(0.8).LabelFontSize + 2,
            "expanded line height stays above the font size");

        double previous = 0;
        bool increasing = true;
        foreach (double scale in new double[] { 0.8, 1, 1.2, 1.5, 2 })
        {
            double icon = CardMetrics.ForCompact(scale).IconSize;
            if (icon <= previous) increasing = false;
            previous = icon;
        }
        Check(increasing, "compact icons grow with every supported scale");
    }

    private static void TestColumns()
    {
        Check(CardMetrics.CompactColumns(142, 1) == 2, "minimum compact width holds two columns");
        Check(CardMetrics.CompactColumns(142, 2) == 2, "two columns survive at 200% because of the minimum");
        Check(CardMetrics.CompactColumns(390, 1) == 6, "390 wide compact card holds six columns at 100%");
        Check(CardMetrics.CompactColumns(390, 2) == 3, "390 wide compact card holds three columns at 200%");
        Check(CardMetrics.CompactColumns(Double.NaN, 1) == 2, "non-finite width keeps the minimum columns");
        Check(CardMetrics.ExpandedColumns(390, 1) == 4, "390 wide expanded card holds four columns at 100%");
        Check(CardMetrics.ExpandedColumns(390, 2) == 2, "390 wide expanded card holds two columns at 200%");
        Check(CardMetrics.ExpandedColumns(120, 1) == 1, "narrow expanded card keeps one column");
        Check(CardMetrics.ExpandedColumns(390, 0) == 4, "zero scale behaves like 100%");
    }

    private static void TestAutoHeight()
    {
        Check(Equal(CardMetrics.CompactAutoHeight(1, 2, 1), 112), "one item in two columns takes one compact row");
        Check(Equal(CardMetrics.CompactAutoHeight(5, 2, 1), 192), "five items in two columns take two rows plus the more button");
        Check(Equal(CardMetrics.CompactAutoHeight(5, 2, 2), 304), "compact height doubles its rows at 200%");
        Check(Equal(CardMetrics.ExpandedAutoHeight(0, 4, 1), 192), "empty expanded card keeps the shipped placeholder height");
        Check(Equal(CardMetrics.ExpandedAutoHeight(9, 4, 1), 340), "nine items in four columns take three expanded rows");
        Check(Equal(CardMetrics.ExpandedAutoHeight(9, 2, 2), 942), "expanded height follows scaled rows");
    }

    private static void TestMinimumSizes()
    {
        Check(Equal(CardMetrics.MinCompactWidth(1), 142), "compact minimum width at 100%");
        Check(Equal(CardMetrics.MinCompactWidth(2), 254), "compact minimum width grows to fit two scaled columns");
        Check(Equal(CardMetrics.MinCompactWidth(0.8), 142), "small scales keep the shipped minimum width");
        Check(Equal(CardMetrics.MinCompactHeight(1), 112), "compact minimum height at 100%");
        Check(Equal(CardMetrics.MinCompactHeight(2), 168), "compact minimum height grows with the row");
        Check(Equal(CardMetrics.MinExpandedWidth(1), 350), "expanded minimum width at 100%");
        Check(Equal(CardMetrics.MinExpandedWidth(2), 350), "expanded minimum width keeps the shipped floor");
        Check(Equal(CardMetrics.MinExpandedHeight(1), 170), "expanded minimum height at 100%");
        Check(Equal(CardMetrics.MinExpandedHeight(2), 254), "expanded minimum height grows with the row");
    }

    private static void TestPreviewLayout()
    {
        CardPreviewLayout small = CardGeometry.Preview(142, 112, 10, 1);
        Check(small.Columns == 2 && small.Rows == 1 && small.Capacity == 2 && small.HasMore, "small compact preview overflows to the more button");
        CardPreviewLayout roomy = CardGeometry.Preview(390, 300, 10, 1);
        Check(roomy.Columns == 6 && roomy.Rows == 4 && roomy.Capacity == 24 && !roomy.HasMore, "roomy compact preview fits ten items");
        CardPreviewLayout scaled = CardGeometry.Preview(390, 300, 10, 2);
        Check(scaled.Columns == 3 && scaled.Capacity == 3 && scaled.HasMore, "scaled preview holds fewer, larger items");
        CardPreviewLayout legacy = CardGeometry.Preview(390, 300, 10);
        Check(legacy.Columns == roomy.Columns && legacy.Rows == roomy.Rows && legacy.Capacity == roomy.Capacity,
            "three-argument preview stays identical to 100% scale");
    }

    private static void TestPersistence()
    {
        string root = Path.Combine(sandbox, "store");
        var store = new DataStore(root);
        var data = new AppData();
        FolderGroup group = DataStore.NewGroup("测试", 0);
        group.DisplayScale = 1.35;
        data.Groups.Add(group);
        store.Save(data);

        AppData reloaded = new DataStore(root).Load();
        Check(reloaded.Groups.Count == 1 && Equal(reloaded.Groups[0].DisplayScale, 1.35),
            "custom display scale survives a save and load");

        group.DisplayScale = 0;
        store.Save(data);
        string json = File.ReadAllText(Path.Combine(root, "data", "config.json"));
        Check(json.IndexOf("DisplayScale", StringComparison.Ordinal) < 0,
            "default 100% stays out of config.json");

        group.DisplayScale = 5;
        store.Save(data);
        AppData clamped = new DataStore(root).Load();
        Check(Equal(clamped.Groups[0].DisplayScale, 2), "out-of-range saved scale is clamped to 200% on load");

        string legacyPath = Path.Combine(root, "data", "config.json");
        File.WriteAllText(legacyPath,
            "{\"Groups\":[{\"Id\":\"legacy1\",\"Name\":\"旧配置\",\"Color\":\"#EAF3EB\",\"Left\":10,\"Top\":20,\"Items\":[],\"CompactWidth\":142,\"CompactHeight\":112}]}");
        AppData legacy = new DataStore(root).Load();
        Check(legacy.Groups.Count == 1 && Equal(legacy.Groups[0].DisplayScale, 0),
            "configuration without the field keeps the default marker");
        Check(Equal(CardMetrics.Normalize(legacy.Groups[0].DisplayScale), 1),
            "legacy configuration renders at 100%");
        Check(Equal(legacy.Groups[0].CompactWidth, 142), "legacy card size is preserved next to the new field");
    }
}
