using DotAndGame.Shared;

namespace DotAndGame.Graphics;

public sealed class GameFieldDrawable : IDrawable
{
    public List<GamePoint> Points { get; } = [];

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(dirtyRect);
        canvas.FillColor = Color.FromArgb("#DCE4EA");
        for (int x = 12; x < dirtyRect.Width; x += 24)
            for (int y = 12; y < dirtyRect.Height; y += 24)
                canvas.FillCircle(x, y, 1.2f);

        foreach (var point in Points)
        {
            float x = point.X * dirtyRect.Width, y = point.Y * dirtyRect.Height;
            canvas.FillColor = Colors.White;
            canvas.FillCircle(x, y, 10);
            canvas.FillColor = Color.FromArgb(point.Color);
            canvas.FillCircle(x, y, 8);
        }
    }
}
