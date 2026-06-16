using Microsoft.Maui.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HypoxiaMonitor.Views.Drawables;

public class GrafikGarisSmooth : IDrawable
{
    public List<int> DataGrafik { get; set; } = new List<int>();
    public Color LineColor { get; set; } = Colors.Blue;
    public int MaxValue { get; set; } = 100;
    public int MinValue { get; set; } = 0;
    public float Tension { get; set; } = 0.25f;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (DataGrafik == null || DataGrafik.Count < 2) return;

        float lebarKanvas = dirtyRect.Width;
        float tinggiKanvas = dirtyRect.Height;
        float jarakAntarTitik = lebarKanvas / (DataGrafik.Count - 1);

        var points = new List<PointF>();
        for (int i = 0; i < DataGrafik.Count; i++)
        {
            float titikX = i * jarakAntarTitik;
            float nilaiNormalisasi = (float)(DataGrafik[i] - MinValue) / (MaxValue - MinValue);
            float titikY = tinggiKanvas - (nilaiNormalisasi * tinggiKanvas);
            points.Add(new PointF(titikX, titikY));
        }

        PathF jalurKurva = new PathF();
        jalurKurva.MoveTo(points[0]);

        for (int i = 0; i < points.Count - 1; i++)
        {
            PointF p0 = (i == 0) ? points[i] : points[i - 1];
            PointF p1 = points[i];
            PointF p2 = points[i + 1];
            PointF p3 = (i + 2 >= points.Count) ? points[i + 1] : points[i + 2];

            float c1x = p1.X + (p2.X - p0.X) * Tension;
            float c1y = p1.Y + (p2.Y - p0.Y) * Tension;
            float c2x = p2.X - (p3.X - p1.X) * Tension;
            float c2y = p2.Y - (p3.Y - p1.X) * Tension;

            c1y = Math.Min(Math.Max(c1y, 0), tinggiKanvas);
            c2y = Math.Min(Math.Max(c2y, 0), tinggiKanvas);

            jalurKurva.CurveTo(c1x, c1y, c2x, c2y, p2.X, p2.Y);
        }

        using (var areaFill = new PathF(jalurKurva))
        {
            areaFill.LineTo(points.Last().X, tinggiKanvas);
            areaFill.LineTo(0, tinggiKanvas);
            areaFill.Close();

            canvas.SaveState();
            canvas.FillColor = LineColor.WithAlpha(0.15f);
            canvas.FillPath(areaFill);
            canvas.RestoreState();
        }

        canvas.StrokeColor = LineColor;
        canvas.StrokeSize = 2.5f;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.Antialias = true;

        canvas.DrawPath(jalurKurva);
    }
}
