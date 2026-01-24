using System.Collections.Generic;
using System.Linq;
using LocationTracker.Models;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;
using Microsoft.Maui.Graphics;

namespace LocationTracker.Services;

public static class HeatMapHelper
{
    private const double RadiusMeters = 60;
    private const double DensityRadiusMeters = 80;

    public static IEnumerable<MapElement> BuildHeatLayer(IReadOnlyList<LocationPoint> points)
    {
        if (points.Count == 0)
            yield break;

        // Pre-compute density for each point based on neighbors.
        var densities = new double[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            double density = 0;
            for (int j = 0; j < points.Count; j++)
            {
                if (i == j)
                    continue;
                var distance = HaversineDistanceMeters(points[i], points[j]);
                if (distance <= DensityRadiusMeters)
                    density += 1 - (distance / DensityRadiusMeters);
            }
            densities[i] = density;
        }

        var maxDensity = densities.Max();
        for (int i = 0; i < points.Count; i++)
        {
            var point = points[i];
            var normalized = maxDensity == 0 ? 0 : densities[i] / maxDensity;
            var color = InterpolateColor(normalized);
            yield return new Circle
            {
                Center = new Location(point.Latitude, point.Longitude),
                Radius = Microsoft.Maui.Maps.Distance.FromMeters(RadiusMeters),
                StrokeColor = Colors.Transparent,
                StrokeWidth = 0,
                FillColor = color
            };
        }
    }

    private static Color InterpolateColor(double normalized)
    {
        // 0 => cool blue, 0.5 => yellow, 1 => red
        normalized = Math.Clamp(normalized, 0, 1);
        var start = new Color(0f, 0.4f, 1f, 0.35f);
        var mid = new Color(1f, 1f, 0f, 0.45f);
        var end = new Color(1f, 0f, 0f, 0.55f);

        if (normalized < 0.5)
        {
            var t = normalized / 0.5;
            return Lerp(start, mid, t);
        }
        else
        {
            var t = (normalized - 0.5) / 0.5;
            return Lerp(mid, end, t);
        }
    }

    private static Color Lerp(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return new Color(
            (float)(a.Red + (b.Red - a.Red) * t),
            (float)(a.Green + (b.Green - a.Green) * t),
            (float)(a.Blue + (b.Blue - a.Blue) * t),
            (float)(a.Alpha + (b.Alpha - a.Alpha) * t));
    }

    private static double HaversineDistanceMeters(LocationPoint a, LocationPoint b)
    {
        const double R = 6371000;
        double dLat = DegreesToRadians(b.Latitude - a.Latitude);
        double dLon = DegreesToRadians(b.Longitude - a.Longitude);
        double lat1 = DegreesToRadians(a.Latitude);
        double lat2 = DegreesToRadians(b.Latitude);

        double h = Math.Pow(Math.Sin(dLat / 2), 2) +
                   Math.Pow(Math.Sin(dLon / 2), 2) * Math.Cos(lat1) * Math.Cos(lat2);
        double c = 2 * Math.Asin(Math.Min(1, Math.Sqrt(h)));
        return R * c;
    }

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180);
}
