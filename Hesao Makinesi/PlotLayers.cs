using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows;

namespace Hesap_Makinesi
{
    public interface IPlotLayer
    {
        void Draw(MainWindow wnd);
    }

    // y = f(x) fonksiyon katmanı
    public class FunctionLayer : IPlotLayer
    {
        public System.Func<double, double?> Function { get; set; }
        public double XMin { get; set; }
        public double XMax { get; set; }
        public int Samples { get; set; }
        public Color Color { get; set; } = Colors.DeepSkyBlue;
        public double Thickness { get; set; } = 2.0;

        public void Draw(MainWindow wnd)
        {
            wnd.SampleAndMakePolyline(Function, XMin, XMax, Samples, Color, Thickness);
        }
    }

    // Optimize edilmiş noktalar: tek Path + StreamGeometry, Gold dolgu, stroke yok
    public class PointsLayer : IPlotLayer
    {
        public List<PointD> Points { get; set; } = new List<PointD>();
        public Color FillColor { get; set; } = Colors.Gold;
        public double Size { get; set; } = 4.0;     // px
        public double Thickness { get; set; } = 0.0; // stroke kapalı: siyaha dönmeyi engeller

        private SolidColorBrush _fillBrush;

        public PointsLayer()
        {
            _fillBrush = new SolidColorBrush(FillColor);
            _fillBrush.Freeze();
        }

        private void EnsureBrush()
        {
            if (_fillBrush.Color != FillColor)
            {
                _fillBrush = new SolidColorBrush(FillColor);
                _fillBrush.Freeze();
            }
        }

        public void Draw(MainWindow wnd)
        {
            if (Points == null || Points.Count == 0) return;

            EnsureBrush();

            double r = Size / 2.0;
            var geom = new StreamGeometry();
            using (var ctx = geom.Open())
            {
                for (int i = 0; i < Points.Count; i++)
                {
                    var s = wnd.ToScreen(Points[i].X, Points[i].Y);
                    // Küçük kare (ellipse yerine daha hızlı ve keskin)
                    ctx.BeginFigure(new Point(s.X - r, s.Y - r), true, true);
                    ctx.LineTo(new Point(s.X + r, s.Y - r), true, false);
                    ctx.LineTo(new Point(s.X + r, s.Y + r), true, false);
                    ctx.LineTo(new Point(s.X - r, s.Y + r), true, false);
                }
            }
            geom.Freeze();

            var path = new Path
            {
                Data = geom,
                Fill = _fillBrush,
                Stroke = null, // stroke yok: altın dolgu uzaklaşınca da altın görünür
                StrokeThickness = Thickness,
                SnapsToDevicePixels = true
            };

            RenderOptions.SetEdgeMode(path, EdgeMode.Aliased);
            wnd.PlotCanvas.Children.Add(path);
        }
    }

    // Sonsuz doğru katmanı: y = K + M(x - H)
    public class LineLayer : IPlotLayer
    {
        public double H { get; set; }
        public double K { get; set; }
        public double M { get; set; }
        public Color Color { get; set; } = Colors.Gray;
        public double Thickness { get; set; } = 1.0;
        public DoubleCollection Dash { get; set; }

        public void Draw(MainWindow wnd)
        {
            double left = wnd.ToWorld(new Point(0, 0)).X;
            double right = wnd.ToWorld(new Point(wnd.PlotCanvas.ActualWidth, 0)).X;

            double yLeft = K + M * (left - H);
            double yRight = K + M * (right - H);

            var p1 = wnd.ToScreen(left, yLeft);
            var p2 = wnd.ToScreen(right, yRight);

            var line = new Line
            {
                X1 = p1.X,
                Y1 = p1.Y,
                X2 = p2.X,
                Y2 = p2.Y,
                Stroke = new SolidColorBrush(Color),
                StrokeThickness = Thickness,
                StrokeDashArray = Dash
            };
            wnd.PlotCanvas.Children.Add(line);
        }
    }
}