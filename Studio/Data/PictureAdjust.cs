namespace ExpansionStore.App.Data;

public class PictureAdjust
{
    public double Zoom { get; set; } = 1;
    public double X { get; set; }
    public double Y { get; set; }

    public bool IsPlain
    {
        get { return Math.Abs(Zoom - 1) < 0.001 && Math.Abs(X) < 0.001 && Math.Abs(Y) < 0.001; }
    }
}
