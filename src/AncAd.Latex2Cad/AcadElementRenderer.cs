using System;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using System.Windows.Media;
using WpfMath.Rendering;
using XamlMath.Rendering;
using Point = XamlMath.Rendering.Point;

namespace AncAd.Latex2Cad
{
    internal sealed class AcadElementRenderer : FormulaRenderer
    {
        private readonly Database database;
        private readonly Transaction transaction;
        private readonly BlockTableRecord block;
        private readonly ObjectId styleId;

        public AcadElementRenderer(Database database, Transaction transaction, BlockTableRecord block,
            ObjectId styleId, double baseHeight) : base(baseHeight)
        {
            this.database = database;
            this.transaction = transaction;
            this.block = block;
            this.styleId = styleId;
        }

        public int EntityCount { get; private set; }

        protected override void DrawText(string text, Point baseline, double rotation, double height, bool fitToBox,
            double boxWidth, double ascent, double descent, IBrush foreground)
        {
            using (var glyph = new DBText())
            {
                glyph.SetDatabaseDefaults(database);
                glyph.TextStyleId = styleId;
                glyph.HorizontalMode = TextHorizontalMode.TextLeft;
                glyph.VerticalMode = TextVerticalMode.TextBase;
                glyph.Height = height;
                glyph.TextString = text;
                Append(glyph, foreground);

                Vector3d offset = new Vector3d(0, 0, 0);
                if (fitToBox)
                    offset = FitToBox(glyph, boxWidth, ascent, descent);

                glyph.Position = ToPoint3d(baseline) + offset.RotateBy(rotation, Vector3d.ZAxis);
                glyph.Rotation = rotation;
            }
        }

        protected override void DrawLine(Point start, Point end, IBrush foreground)
        {
            using (var line = new Line(ToPoint3d(start), ToPoint3d(end)))
            {
                line.SetDatabaseDefaults(database);
                Append(line, foreground);
            }
        }

        private void Append(Entity entity, IBrush foreground)
        {
            // Entities on layer 0 inherit the layer of the block reference.
            entity.LayerId = database.LayerZero;
            if (foreground.ToWpf() is SolidColorBrush brush)
            {
                var color = brush.Color;
                entity.Color = Autodesk.AutoCAD.Colors.Color.FromRgb(color.R, color.G, color.B);
            }

            block.AppendEntity(entity);
            transaction.AddNewlyCreatedDBObject(entity, true);
            EntityCount++;
        }

        private static Vector3d FitToBox(DBText glyph, double width, double ascent, double descent)
        {
            // Extension fonts place most of the glyph below the TeX baseline. Measure the selected
            // AutoCAD font and put its visible bounds at the original TeX ascent and descent.
            var bounds = glyph.GeometricExtents;
            var measuredHeight = bounds.MaxPoint.Y - bounds.MinPoint.Y;
            if (measuredHeight > 0 && ascent + descent > 0)
            {
                glyph.Height *= (ascent + descent) / measuredHeight;
                bounds = glyph.GeometricExtents;
            }

            var measuredWidth = bounds.MaxPoint.X - bounds.MinPoint.X;
            if (measuredWidth > 0 && width > 0)
            {
                glyph.WidthFactor = Math.Max(0.01, Math.Min(100, glyph.WidthFactor * width / measuredWidth));
                bounds = glyph.GeometricExtents;
            }

            return new Vector3d(-bounds.MinPoint.X, -descent - bounds.MinPoint.Y, 0);
        }

        private static Point3d ToPoint3d(Point point) => new Point3d(point.X, point.Y, 0);
    }
}
