using System;

namespace EasyLadders.Core.Climb
{
	/// <summary>A minimal 3D vector for the pure logic (Core may not use UnityEngine.Vector3). Y is up.</summary>
	public struct Vec3
	{
		public float X;
		public float Y;
		public float Z;

		public Vec3(float x, float y, float z)
		{
			X = x;
			Y = y;
			Z = z;
		}

		public static Vec3 operator +(Vec3 a, Vec3 b)
		{
			return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
		}

		public static Vec3 operator -(Vec3 a, Vec3 b)
		{
			return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
		}

		public static Vec3 operator *(Vec3 a, float k)
		{
			return new Vec3(a.X * k, a.Y * k, a.Z * k);
		}

		public float Length
		{
			get { return (float)Math.Sqrt(X * X + Y * Y + Z * Z); }
		}

		public float HorizontalLength
		{
			get { return (float)Math.Sqrt(X * X + Z * Z); }
		}

		public static float Dot(Vec3 a, Vec3 b)
		{
			return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
		}

		/// <summary>Unit vector, or zero for a (near) zero vector.</summary>
		public Vec3 Normalized
		{
			get
			{
				float len = Length;
				return len > 1e-6f ? this * (1f / len) : new Vec3(0f, 0f, 0f);
			}
		}

		/// <summary>The horizontal part (Y = 0), normalized; zero if the vector is vertical.</summary>
		public Vec3 HorizontalNormalized
		{
			get { return new Vec3(X, 0f, Z).Normalized; }
		}

		/// <summary>Degrees above (+) or below (-) the horizontal.</summary>
		public float PitchDegrees
		{
			get
			{
				float len = Length;
				if (len <= 1e-6f)
					return 0f;
				double s = Y / len;
				if (s > 1)
					s = 1;
				else if (s < -1)
					s = -1;
				return (float)(Math.Asin(s) * 180.0 / Math.PI);
			}
		}

		/// <summary>Angle in degrees (0..180) between two directions; 180 if either is zero.</summary>
		public static float AngleDegrees(Vec3 a, Vec3 b)
		{
			float la = a.Length;
			float lb = b.Length;
			if (la <= 1e-6f || lb <= 1e-6f)
				return 180f;
			double c = Dot(a, b) / (la * lb);
			if (c > 1)
				c = 1;
			else if (c < -1)
				c = -1;
			return (float)(Math.Acos(c) * 180.0 / Math.PI);
		}

		public override string ToString()
		{
			return "(" + X.ToString("0.00") + ", " + Y.ToString("0.00") + ", " + Z.ToString("0.00") + ")";
		}
	}
}
