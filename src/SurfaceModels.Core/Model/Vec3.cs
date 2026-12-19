namespace SurfaceModels.Core.Model;

/// <summary>Double-precision vector (System.Numerics.Vector3 is float only).</summary>
public readonly record struct Vec3(double X, double Y, double Z)
{
    public static Vec3 operator +(Vec3 a, Vec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vec3 operator -(Vec3 a, Vec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vec3 operator *(Vec3 v, double factor) => new(v.X * factor, v.Y * factor, v.Z * factor);
    public static Vec3 operator *(double factor, Vec3 v) => v * factor;
}
