using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace NetworkMonitor;

public static class WifiGraphHelper
{
    public const double CanvasWidth = 760.0;
    public const double CanvasHeight = 200.0;
    public const double PlotLeft = 45.0;
    public const double PlotRight = 745.0;
    public const double PlotWidth = PlotRight - PlotLeft; // 700.0
    public const double BaselineY = 170.0;
    public const double MinTopY = 25.0;
    public const double MaxHeight = BaselineY - MinTopY; // 145.0

    public static void UpdateGraphProperties(WifiNetworkInfo net)
    {
        double centerX;
        double curveWidth;

        if (net.Band == 2)
        {
            // 2.4 GHz: canais 1 a 14
            double minCh = 0.5;
            double maxCh = 14.5;
            double channelStep = PlotWidth / 14.0; // 50.0
            double ch = Math.Clamp(net.Channel, 1, 14);
            centerX = PlotLeft + (ch - minCh) / (maxCh - minCh) * PlotWidth;
            curveWidth = 4.0 * channelStep; // 200.0 (20 MHz cobre 4 canais)
        }
        else if (net.Band == 5)
        {
            // 5 GHz: canais 32 a 168
            double minCh = 32.0;
            double maxCh = 168.0;
            double ch = Math.Clamp(net.Channel, 32, 168);
            centerX = PlotLeft + (ch - minCh) / (maxCh - minCh) * PlotWidth;
            curveWidth = 45.0;
        }
        else
        {
            // 6 GHz: canais 1 a 233
            double minCh = 1.0;
            double maxCh = 233.0;
            double ch = Math.Clamp(net.Channel, 1, 233);
            centerX = PlotLeft + (ch - minCh) / (maxCh - minCh) * PlotWidth;
            curveWidth = 45.0;
        }

        // Calcula qualidade do sinal (0% a 100%)
        double quality;
        if (net.SignalQuality > 0)
        {
            quality = Math.Clamp(net.SignalQuality, 0, 100);
        }
        else if (net.Rssi < 0)
        {
            // Mapeia -100 dBm (0%) até -25 dBm (100%)
            quality = Math.Clamp((net.Rssi + 100) / 75.0 * 100.0, 0, 100);
        }
        else
        {
            quality = 50;
        }

        double height = Math.Max(12.0, (quality / 100.0) * MaxHeight);
        double peakY = BaselineY - height;

        net.PeakX = centerX;
        net.PeakY = peakY;

        // Desenha curva parabólica/gaussiana suave (arco)
        double left = centerX - curveWidth / 2.0;
        double right = centerX + curveWidth / 2.0;

        var figure = new PathFigure
        {
            StartPoint = new Point(left, BaselineY),
            IsClosed = true,
            IsFilled = true
        };

        // Subida suave até o topo
        var cp1 = new Point(centerX - curveWidth * 0.28, BaselineY);
        var cp2 = new Point(centerX - curveWidth * 0.15, peakY);
        var seg1 = new BezierSegment(cp1, cp2, new Point(centerX, peakY), true);

        // Descida suave até a base
        var cp3 = new Point(centerX + curveWidth * 0.15, peakY);
        var cp4 = new Point(centerX + curveWidth * 0.28, BaselineY);
        var seg2 = new BezierSegment(cp3, cp4, new Point(right, BaselineY), true);

        // Fecha na linha de base
        var seg3 = new LineSegment(new Point(left, BaselineY), false);

        figure.Segments.Add(seg1);
        figure.Segments.Add(seg2);
        figure.Segments.Add(seg3);

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        net.CurveGeometry = geometry;

        // Posição da etiqueta no topo da curva
        double labelWidth = 84.0;
        double labelHeight = 26.0;
        net.LabelLeft = Math.Clamp(centerX - labelWidth / 2.0, PlotLeft - 5.0, PlotRight - labelWidth + 5.0);
        net.LabelTop = Math.Max(4.0, peakY - labelHeight - 3.0);

        // Cores baseadas na qualidade do sinal
        Color color;
        if (quality >= 75 || net.Rssi >= -55)
            color = Color.FromRgb(0x4C, 0xAF, 0x50); // Verde (Excelente)
        else if (quality >= 50 || net.Rssi >= -70)
            color = Color.FromRgb(0xFF, 0xEB, 0x3B); // Amarelo (Bom)
        else if (quality >= 30 || net.Rssi >= -80)
            color = Color.FromRgb(0xFF, 0x98, 0x00); // Laranja (Regular)
        else
            color = Color.FromRgb(0xF4, 0x43, 0x36); // Vermelho (Ruim)

        var stroke = new SolidColorBrush(color);
        stroke.Freeze();
        net.StrokeBrush = stroke;

        var fill = new SolidColorBrush(Color.FromArgb(45, color.R, color.G, color.B));
        fill.Freeze();
        net.FillBrush = fill;
    }
}

public class WifiToPathConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not WifiNetworkInfo net) return new PointCollection();

        if (net.CurveGeometry == null)
        {
            WifiGraphHelper.UpdateGraphProperties(net);
        }

        if (targetType == typeof(Geometry) && net.CurveGeometry != null)
            return net.CurveGeometry;

        double centerX = net.PeakX;
        double peakY = net.PeakY;
        double width = net.Band == 2 ? 200.0 : 45.0;
        double baselineY = WifiGraphHelper.BaselineY;

        return new PointCollection
        {
            new Point(centerX - width / 2.0, baselineY),
            new Point(centerX - width * 0.25, (baselineY + peakY) / 2.0),
            new Point(centerX, peakY),
            new Point(centerX + width * 0.25, (baselineY + peakY) / 2.0),
            new Point(centerX + width / 2.0, baselineY)
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class BandFilterConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not IEnumerable<WifiNetworkInfo> networks)
            return Enumerable.Empty<WifiNetworkInfo>();

        int band = int.Parse(parameter?.ToString() ?? "2");
        return networks.Where(n => n.Band == band).ToList();
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class SignalToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not WifiNetworkInfo net) return Brushes.Gray;
        if (net.StrokeBrush != null) return net.StrokeBrush;

        double quality;
        if (net.SignalQuality > 0)
            quality = Math.Clamp(net.SignalQuality, 0, 100);
        else if (net.Rssi < 0)
            quality = Math.Clamp((net.Rssi + 100) / 75.0 * 100.0, 0, 100);
        else
            quality = 50;

        if (quality >= 75 || net.Rssi >= -55) return Brushes.LimeGreen;
        if (quality >= 50 || net.Rssi >= -70) return Brushes.Yellow;
        if (quality >= 30 || net.Rssi >= -80) return Brushes.Orange;
        return Brushes.Red;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

