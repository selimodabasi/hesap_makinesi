using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Hesap_Makinesi
{
    public partial class MainWindow : Window
    {
        // Transforms for pan/zoom
        private TranslateTransform pan = new TranslateTransform(0, 0);
        private ScaleTransform scale = new ScaleTransform(1.0, 1.0);
        private TransformGroup viewTransform = new TransformGroup();

        // Data
        private readonly List<PointD> currentPoints = new List<PointD>();
        private readonly List<Func<double, double>> functions = new List<Func<double, double>>();

        // Parser & ANS
        private readonly ExpressionParser parser = new ExpressionParser();
        private double ANS = 0.0;

        // Zoom limits
        private const double MIN_SCALE = 0.01;
        private const double MAX_SCALE = 5000.0;

        // Panning state
        private bool isPanning = false;
        private Point lastMousePos;

        public MainWindow()
        {
            InitializeComponent();

            viewTransform.Children.Add(scale);
            viewTransform.Children.Add(pan);
            PlotCanvas.RenderTransform = viewTransform;

            // Example function (comment out if not wanted)
            //functions.Add(x => Math.Sin(x));

            // When size changes, redraw
            PlotCanvas.SizeChanged += (s, e) => RedrawAll();
        }

        #region UI handlers (buttons)

        private void ThemeToggleBtn_Click(object sender, RoutedEventArgs e)
        {
            bool isDark = (ThemeToggleBtn.Content?.ToString() ?? "").Contains("Koyu");
            ThemeToggleBtn.Content = isDark ? "Tema: Açık" : "Tema: Koyu";
            ThemeManager.ApplyTheme(Application.Current, isDark ? ThemeManager.Theme.Light : ThemeManager.Theme.Dark);
            RedrawAll();
        }

        private void Digit_Click(object sender, RoutedEventArgs e) => ExpressionBox.Text += (sender as Button)?.Content.ToString();
        private void Op_Click(object sender, RoutedEventArgs e) => ExpressionBox.Text += (sender as Button)?.Content.ToString();
        private void InsertChar_Click(object sender, RoutedEventArgs e) => ExpressionBox.Text += (sender as Button)?.Content.ToString();
        private void InsertFunction(object sender, RoutedEventArgs e) => ExpressionBox.Text += (sender as Button)?.Content.ToString();
        private void InsertText(object sender, RoutedEventArgs e) => ExpressionBox.Text += (sender as Button)?.Content.ToString();
        private void Ans_Click(object sender, RoutedEventArgs e) => ExpressionBox.Text += "ANS";

        private void Evaluate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string expr = ExpressionBox.Text;
                ANS = parser.Evaluate(expr, ANS);
                AnsText.Text = $"ANS: {ANS}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message);
            }
        }

        private void DrawPoints_Click(object sender, RoutedEventArgs e)
        {
            // Basit parser: her satır "x,y" veya "x..y" aralığı (y=0) kabul eder
            currentPoints.Clear();
            var lines = PointsBox.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var raw in lines)
            {
                var s = raw.Trim();
                if (s.Contains(".."))
                {
                    var parts = s.Split(new[] { ".." }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 2 && double.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out double a)
                        && double.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out double b))
                    {
                        int steps = 100;
                        for (int i = 0; i <= steps; i++)
                        {
                            double x = a + (b - a) * i / steps;
                            currentPoints.Add(new PointD(x, 0));
                        }
                    }
                }
                else if (s.Contains(","))
                {
                    var pr = s.Split(',');
                    if (pr.Length == 2 && double.TryParse(pr[0], NumberStyles.Any, CultureInfo.InvariantCulture, out double x)
                        && double.TryParse(pr[1], NumberStyles.Any, CultureInfo.InvariantCulture, out double y))
                    {
                        currentPoints.Add(new PointD(x, y));
                    }
                }
            }

            RedrawAll();
        }

        private void ResetView_Click(object sender, RoutedEventArgs e)
        {
            scale.ScaleX = 1.0;
            scale.ScaleY = 1.0;
            pan.X = 0;
            pan.Y = 0;
            UpdateZoomText();
            RedrawAll();
        }

        private void FitToData_Click(object sender, RoutedEventArgs e) => FitToData();

        #endregion

        #region Pan/Zoom & mouse

        private void PlotCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            var pos = e.GetPosition(PlotCanvas);
            double zoomFactor = e.Delta > 0 ? 1.12 : 0.88;
            double newScale = scale.ScaleX * zoomFactor;
            if (newScale < MIN_SCALE) newScale = MIN_SCALE;
            if (newScale > MAX_SCALE) newScale = MAX_SCALE;

            double oldScale = scale.ScaleX;
            scale.ScaleX = newScale;
            scale.ScaleY = newScale;

            // keep mouse point stable
            pan.X = pos.X - (pos.X - pan.X) * (newScale / oldScale);
            pan.Y = pos.Y - (pos.Y - pan.Y) * (newScale / oldScale);

            UpdateZoomText();
            RedrawAll();
        }

        private void PlotCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                isPanning = true;
                lastMousePos = e.GetPosition(this);
                PlotCanvas.CaptureMouse();
            }
        }

        private void PlotCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            var posCanvas = e.GetPosition(PlotCanvas);
            var world = ToWorld(posCanvas);
            CoordsText.Text = $"X: {world.X:0.###}, Y: {world.Y:0.###}";

            if (isPanning && e.LeftButton == MouseButtonState.Pressed)
            {
                var cur = e.GetPosition(this);
                var delta = cur - lastMousePos;
                lastMousePos = cur;
                pan.X += delta.X;
                pan.Y += delta.Y;
                RedrawAll();
            }
        }

        private void PlotCanvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (isPanning && e.ChangedButton == MouseButton.Left)
            {
                isPanning = false;
                PlotCanvas.ReleaseMouseCapture();
            }
        }

        #endregion

        #region Coordinate conversions (ToWorld / ToScreen)

        // Screen (Canvas) -> World (cartesian, origin=center, y positive up)
        public PointD ToWorld(Point screen)
        {
            double sx = (screen.X - pan.X) / scale.ScaleX;
            double sy = (screen.Y - pan.Y) / scale.ScaleY;

            double cx = PlotCanvas.ActualWidth / 2.0;
            double cy = PlotCanvas.ActualHeight / 2.0;

            double wx = sx - (cx / scale.ScaleX);
            double wy = -(sy - (cy / scale.ScaleY));
            return new PointD(wx, wy);
        }

        // World -> Screen
        public Point ToScreen(PointD world)
        {
            double cx = PlotCanvas.ActualWidth / 2.0;
            double cy = PlotCanvas.ActualHeight / 2.0;

            double sx = (world.X + (cx / scale.ScaleX)) * scale.ScaleX + pan.X;
            double sy = (-(world.Y) + (cy / scale.ScaleY)) * scale.ScaleY + pan.Y;
            return new Point(sx, sy);
        }

        #endregion

        #region Drawing: grid, functions, points

        private void RedrawAll()
        {
            if (PlotCanvas.ActualWidth <= 0 || PlotCanvas.ActualHeight <= 0) return;

            PlotCanvas.Children.Clear();
            DrawGrid();
            DrawFunctions();
            DrawPoints();
        }

        private void DrawGrid()
        {
            double w = PlotCanvas.ActualWidth;
            double h = PlotCanvas.ActualHeight;

            // Simple grid at fixed pixel step but visually transformed by pan/scale
            // We'll draw lines in screen coords for simplicity
            double stepPx = 50; // pixels between grid lines
            var gridBrush = new SolidColorBrush(Color.FromArgb(40, 200, 200, 200));

            // vertical lines
            for (double x = -2000; x <= 2000; x += stepPx)
            {
                var line = new Line
                {
                    X1 = x + w / 2.0,
                    X2 = x + w / 2.0,
                    Y1 = 0,
                    Y2 = h,
                    Stroke = gridBrush,
                    StrokeThickness = 1
                };
                line.RenderTransform = null;
                PlotCanvas.Children.Add(line);
            }

            // horizontal lines
            for (double y = -2000; y <= 2000; y += stepPx)
            {
                var line = new Line
                {
                    X1 = 0,
                    X2 = w,
                    Y1 = y + h / 2.0,
                    Y2 = y + h / 2.0,
                    Stroke = gridBrush,
                    StrokeThickness = 1
                };
                PlotCanvas.Children.Add(line);
            }
        }

        private void DrawFunctions()
        {
            if (functions == null || functions.Count == 0) return;

            foreach (var f in functions)
            {
                var geometry = SampleAndMakeStreamGeometry(f);
                if (geometry != null)
                {
                    var path = new Path
                    {
                        Data = geometry,
                        Stroke = (Brush)Application.Current.Resources["AccentBrush"] ?? Brushes.Gold,
                        StrokeThickness = 1.5
                    };
                    PlotCanvas.Children.Add(path);
                }
            }
        }

        private void DrawPoints()
        {
            if (currentPoints == null || currentPoints.Count == 0) return;

            double maxMarkers = Math.Max(100, PlotCanvas.ActualWidth * 1.5);
            var pts = AdaptiveSampler.DownsamplePoints(currentPoints, maxMarkers);

            foreach (var p in pts)
            {
                var sc = ToScreen(p);
                var r = new Ellipse { Width = 4, Height = 4, Fill = Brushes.White };
                Canvas.SetLeft(r, sc.X - 2);
                Canvas.SetTop(r, sc.Y - 2);
                PlotCanvas.Children.Add(r);
            }
        }

        #endregion

        #region Sampling helper (SampleAndMakePolyline/StreamGeometry)

        // Samples function across visible world x-range and returns StreamGeometry in screen coords
        public StreamGeometry SampleAndMakeStreamGeometry(Func<double, double> f)
        {
            if (f == null) return null;
            double worldWidth = PlotCanvas.ActualWidth / Math.Max(1e-6, scale.ScaleX);
            double start = -worldWidth / 2.0;
            double end = worldWidth / 2.0;
            int samples = AdaptiveSampler.SamplesForScale(scale.ScaleX, PlotCanvas.ActualWidth);

            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                bool began = false;
                Point prevScreen = new Point();
                for (int i = 0; i <= samples; i++)
                {
                    double x = start + (end - start) * i / Math.Max(1, samples);
                    double y;
                    try { y = f(x); }
                    catch { continue; }

                    if (double.IsNaN(y) || double.IsInfinity(y)) continue;

                    var screenPt = ToScreen(new PointD(x, y));
                    if (!began)
                    {
                        ctx.BeginFigure(screenPt, false, false);
                        prevScreen = screenPt;
                        began = true;
                    }
                    else
                    {
                        // skip duplicated points
                        if (Math.Abs(screenPt.X - prevScreen.X) < 0.1 && Math.Abs(screenPt.Y - prevScreen.Y) < 0.1) continue;
                        ctx.LineTo(screenPt, true, false);
                        prevScreen = screenPt;
                    }
                }
            }
            geo.Freeze();
            return geo;
        }

        // Older code may expect a Polyline; provide helper that returns Polyline in screen coords
        public Polyline SampleAndMakePolyline(Func<double, double> f, int samples = -1)
        {
            if (f == null) return null;

            double worldWidth = PlotCanvas.ActualWidth / Math.Max(1e-6, scale.ScaleX);
            double start = -worldWidth / 2.0;
            double end = worldWidth / 2.0;
            if (samples <= 0) samples = AdaptiveSampler.SamplesForScale(scale.ScaleX, PlotCanvas.ActualWidth);

            var pl = new Polyline { Stroke = (Brush)Application.Current.Resources["AccentBrush"] ?? Brushes.Gold, StrokeThickness = 1.2 };
            var pts = new PointCollection();

            for (int i = 0; i <= samples; i++)
            {
                double x = start + (end - start) * i / Math.Max(1, samples);
                double y;
                try { y = f(x); }
                catch { continue; }
                if (double.IsNaN(y) || double.IsInfinity(y)) continue;
                pts.Add(ToScreen(new PointD(x, y)));
            }

            pl.Points = pts;
            return pl;
        }

        #endregion

        #region FitToData / utilities

        private void FitToData()
        {
            // Compute bounding box from points and sampled functions
            double minx = double.MaxValue, maxx = double.MinValue;
            double miny = double.MaxValue, maxy = double.MinValue;

            foreach (var p in currentPoints)
            {
                minx = Math.Min(minx, p.X);
                maxx = Math.Max(maxx, p.X);
                miny = Math.Min(miny, p.Y);
                maxy = Math.Max(maxy, p.Y);
            }

            foreach (var f in functions)
            {
                // sample small number of points to get approx bounds
                int samples = 200;
                double width = PlotCanvas.ActualWidth / Math.Max(1e-6, scale.ScaleX);
                double s = -width / 2.0, e = width / 2.0;
                for (int i = 0; i < samples; i++)
                {
                    double x = s + (e - s) * i / Math.Max(1, samples - 1);
                    double y;
                    try { y = f(x); } catch { continue; }
                    minx = Math.Min(minx, x);
                    maxx = Math.Max(maxx, x);
                    miny = Math.Min(miny, y);
                    maxy = Math.Max(maxy, y);
                }
            }

            if (minx == double.MaxValue) return; // nothing to fit

            double worldW = Math.Max(1e-6, maxx - minx);
            double worldH = Math.Max(1e-6, maxy - miny);

            double targetScaleX = PlotCanvas.ActualWidth / (worldW * 1.2);
            double targetScaleY = PlotCanvas.ActualHeight / (worldH * 1.2);
            double targetScale = Math.Min(targetScaleX, targetScaleY);

            if (targetScale < MIN_SCALE) targetScale = MIN_SCALE;
            if (targetScale > MAX_SCALE) targetScale = MAX_SCALE;

            scale.ScaleX = targetScale;
            scale.ScaleY = targetScale;

            double centerX = (minx + maxx) / 2.0;
            double centerY = (miny + maxy) / 2.0;

            var screenCenter = new Point(PlotCanvas.ActualWidth / 2.0, PlotCanvas.ActualHeight / 2.0);
            var worldCenterScreen = ToScreen(new PointD(centerX, centerY));

            pan.X += screenCenter.X - worldCenterScreen.X;
            pan.Y += screenCenter.Y - worldCenterScreen.Y;

            UpdateZoomText();
            RedrawAll();
        }

        private void UpdateZoomText()
        {
            ZoomText.Text = $"Zoom: {scale.ScaleX:0.###}x";
        }

        #endregion

        #region Public API to add functions/points programmatically

        // If you want to add a function at runtime (lambda), call this and RedrawAll()
        public void AddFunction(Func<double, double> f)
        {
            if (f == null) return;
            functions.Add(f);
            RedrawAll();
        }

        public void ClearFunctions()
        {
            functions.Clear();
            RedrawAll();
        }

        public void AddPoint(double x, double y)
        {
            currentPoints.Add(new PointD(x, y));
            RedrawAll();
        }

        public void ClearPoints()
        {
            currentPoints.Clear();
            RedrawAll();
        }

        #endregion
    }
}
