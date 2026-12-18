// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Windowing;

using System.Numerics;

/// <summary>
/// A two-component vector of a numeric type, used for window sizes and positions.
/// </summary>
/// <typeparam name="T">The component type.</typeparam>
/// <param name="X">The horizontal component.</param>
/// <param name="Y">The vertical component.</param>
internal readonly record struct Vector2D<T>(T X, T Y)
	where T : INumber<T>
{
	/// <summary>Adds two vectors component by component.</summary>
	/// <param name="left">The first vector.</param>
	/// <param name="right">The second vector.</param>
	/// <returns>The sum.</returns>
	public static Vector2D<T> operator +(Vector2D<T> left, Vector2D<T> right) => new(left.X + right.X, left.Y + right.Y);

	/// <summary>Subtracts one vector from another component by component.</summary>
	/// <param name="left">The vector to subtract from.</param>
	/// <param name="right">The vector to subtract.</param>
	/// <returns>The difference.</returns>
	public static Vector2D<T> operator -(Vector2D<T> left, Vector2D<T> right) => new(left.X - right.X, left.Y - right.Y);

	/// <summary>Divides both components by a scalar.</summary>
	/// <param name="left">The vector.</param>
	/// <param name="right">The divisor.</param>
	/// <returns>The quotient.</returns>
	public static Vector2D<T> operator /(Vector2D<T> left, T right) => new(left.X / right, left.Y / right);

	/// <summary>Adds two vectors component by component.</summary>
	/// <param name="left">The first vector.</param>
	/// <param name="right">The second vector.</param>
	/// <returns>The sum.</returns>
	public static Vector2D<T> Add(Vector2D<T> left, Vector2D<T> right) => left + right;

	/// <summary>Subtracts one vector from another component by component.</summary>
	/// <param name="left">The vector to subtract from.</param>
	/// <param name="right">The vector to subtract.</param>
	/// <returns>The difference.</returns>
	public static Vector2D<T> Subtract(Vector2D<T> left, Vector2D<T> right) => left - right;

	/// <summary>Divides both components by a scalar.</summary>
	/// <param name="left">The vector.</param>
	/// <param name="right">The divisor.</param>
	/// <returns>The quotient.</returns>
	public static Vector2D<T> Divide(Vector2D<T> left, T right) => left / right;

	/// <inheritdoc/>
	public override string ToString() => $"<{X}, {Y}>";
}

/// <summary>
/// An axis-aligned rectangle given by its top-left corner and its size.
/// </summary>
/// <typeparam name="T">The component type.</typeparam>
/// <param name="Origin">The top-left corner.</param>
/// <param name="Size">The width and height.</param>
internal readonly record struct Rectangle<T>(Vector2D<T> Origin, Vector2D<T> Size)
	where T : INumber<T>
{
	/// <summary>Initializes a rectangle from its corner and size components.</summary>
	/// <param name="x">The left edge.</param>
	/// <param name="y">The top edge.</param>
	/// <param name="width">The width.</param>
	/// <param name="height">The height.</param>
	public Rectangle(T x, T y, T width, T height) : this(new Vector2D<T>(x, y), new Vector2D<T>(width, height))
	{
	}

	/// <summary>Gets the bottom-right corner.</summary>
	public Vector2D<T> Max => Origin + Size;

	/// <summary>Gets the point halfway across and halfway down.</summary>
	public Vector2D<T> Center => Origin + (Size / (T.One + T.One));

	/// <summary>Whether a point lies inside the rectangle, edges included.</summary>
	/// <param name="point">The point to test.</param>
	/// <returns><see langword="true"/> when the point is inside.</returns>
	public bool Contains(Vector2D<T> point) =>
		point.X >= Origin.X && point.Y >= Origin.Y && point.X <= Max.X && point.Y <= Max.Y;

	/// <inheritdoc/>
	public override string ToString() => $"{{Origin: {Origin}, Size: {Size}}}";
}

/// <summary>
/// An image in 8-bit RGBA, top row first, used for window icons.
/// </summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Pixels">The pixels, four bytes each.</param>
internal readonly record struct RawImage(int Width, int Height, Memory<byte> Pixels);
