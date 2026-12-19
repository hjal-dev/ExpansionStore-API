namespace ExpansionStore.App.Data;

public class CardShape
{
    public CardShape(string ratio, string name, int columns, int rows, int pixelWidth, int pixelHeight)
    {
        Ratio = ratio;
        Name = name;
        Columns = columns;
        Rows = rows;
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
    }

    public string Ratio { get; }
    public string Name { get; }
    public int Columns { get; }
    public int Rows { get; }
    public int PixelWidth { get; }
    public int PixelHeight { get; }

    public const int WideWidth = 1420;
    public const int WideHeight = 700;
    public const int IconSize = 40;
    public const int GridColumns = 4;

    public static readonly List<CardShape> All = new List<CardShape>
    {
        new CardShape("1:1", "Square (1 x 1)", 1, 1, 700, 700),
        new CardShape("1:2", "Wide (2 x 1)", 2, 1, WideWidth, WideHeight),
        new CardShape("2:1", "Tall (1 x 2)", 1, 2, 510, 1050),
        new CardShape("2:2", "Big square (2 x 2)", 2, 2, 1050, 1050),
        new CardShape("2:4", "Full width, tall (4 x 2)", 4, 2, 2130, 1050),
        new CardShape("1:4", "Banner (4 x 1)", 4, 1, 2100, 510),
    };

    public static CardShape Find(string ratio)
    {
        foreach (CardShape shape in All)
        {
            if (shape.Ratio == ratio)
            {
                return shape;
            }
        }

        string[] parts = ratio.Split(':');
        if (parts.Length == 2 && int.TryParse(parts[0], out int rows) && int.TryParse(parts[1], out int columns))
        {
            rows = Math.Max(1, rows);
            columns = Math.Max(1, columns);
            return new CardShape(ratio, columns + " x " + rows, columns, rows, columns * 525, rows * 525);
        }

        return All[0];
    }
}
