using System;
using System.Collections.Generic;
using XamlMath;
using XamlMath.Boxes;
using XamlMath.Rendering;
using XamlMath.Rendering.Transformations;

namespace AncAd.Latex2Cad
{
    internal abstract class FormulaRenderer : IElementRenderer
    {
        // Computer Modern's reference capital height as a fraction of its em.
        private const double CapitalHeight = 0.683332;
        private readonly double baseHeight;
        private readonly double unitsPerEm;
        private Point origin;
        private double angle;

        protected FormulaRenderer(double baseHeight)
        {
            this.baseHeight = baseHeight;
            unitsPerEm = baseHeight / CapitalHeight;
        }

        public void RenderElement(Box box, double x, double y) => box.RenderTo(this, x, y);

        public void RenderCharacter(CharInfo info, double x, double y, IBrush foreground)
        {
            var text = TexGlyphs.ToUnicode(info);
            if (string.IsNullOrWhiteSpace(text))
                return;

            var metrics = info.Metrics;
            var fitToBox = info.FontId == TexGlyphs.ExtensionFontId ||
                (info.FontId == 3 && info.Character == 'p'); // \surd also has a top-relative baseline.
            if (info.FontId == TexGlyphs.ExtensionFontId && (info.Character == 'u' || info.Character == 'v'))
            {
                // A tall radical uses separately laid-out vertical stem pieces.
                var right = x + metrics.Width;
                RenderLine(new Point(right, y - metrics.Height), new Point(right, y + metrics.Depth), foreground);
                return;
            }

            DrawText(text, ToDrawingPoint(x, y), angle, info.Size * baseHeight, fitToBox,
                metrics.Width * unitsPerEm, metrics.Height * unitsPerEm, metrics.Depth * unitsPerEm, foreground);
        }

        public void RenderLine(Point point0, Point point1, IBrush foreground)
        {
            if (point0 != point1)
                DrawLine(ToDrawingPoint(point0.X, point0.Y), ToDrawingPoint(point1.X, point1.Y), foreground);
        }

        public void RenderRectangle(Rectangle rectangle, IBrush foreground)
        {
            if (rectangle.Width <= 0 || rectangle.Height <= 0)
                return;

            var centerY = rectangle.Y + rectangle.Height / 2;
            RenderLine(new Point(rectangle.X, centerY), new Point(rectangle.X + rectangle.Width, centerY), foreground);
        }

        public void RenderTransformed(Box box, IEnumerable<Transformation> transforms, double x, double y)
        {
            var savedOrigin = origin;
            var savedAngle = angle;
            try
            {
                foreach (var transform in transforms)
                {
                    if (transform is Transformation.Translate translation)
                        origin = ToDrawingPoint(translation.X, translation.Y);
                    else if (transform is Transformation.Rotate rotation)
                        angle -= rotation.RotationDegrees * Math.PI / 180;
                    else
                        throw new NotSupportedException(transform.GetType().Name);
                }

                RenderElement(box, x, y);
            }
            finally
            {
                origin = savedOrigin;
                angle = savedAngle;
            }
        }

        public void FinishRendering()
        {
        }

        protected abstract void DrawText(string text, Point baseline, double rotation, double height, bool fitToBox,
            double boxWidth, double ascent, double descent, IBrush foreground);

        protected abstract void DrawLine(Point start, Point end, IBrush foreground);

        private Point ToDrawingPoint(double x, double y)
        {
            var cos = Math.Cos(angle);
            var sin = Math.Sin(angle);
            return new Point(origin.X + (x * cos + y * sin) * unitsPerEm,
                             origin.Y + (x * sin - y * cos) * unitsPerEm);
        }
    }
}
