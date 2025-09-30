namespace Hesap_Makinesi
{
    public struct PointD
    {
        public double X { get; set; }
        public double Y { get; set; }
        public PointD(double x, double y) { X = x; Y = y; }
        public static implicit operator System.Windows.Point(PointD p) => new System.Windows.Point(p.X, p.Y);
        public static implicit operator PointD(System.Windows.Point p) => new PointD(p.X, p.Y);
        public override string ToString() => $"({X}, {Y})";
    }
}
