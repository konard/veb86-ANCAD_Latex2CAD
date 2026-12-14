using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using WpfMath.Rendering;
using XamlMath;
using XamlMath.Rendering;

namespace AncAd.Latex2Cad
{
    internal sealed class DrawingOption
    {
        public DrawingOption(ObjectId id, string name)
        {
            Id = id;
            Name = name;
        }

        public ObjectId Id { get; }
        public string Name { get; }
    }

    internal sealed class FormulaBuilderService
    {
        public (IReadOnlyList<DrawingOption> Styles, ObjectId CurrentStyle,
            IReadOnlyList<DrawingOption> Layers, ObjectId CurrentLayer) ReadOptions(Database database)
        {
            using (Transaction transaction = database.TransactionManager.StartTransaction())
            {
                var styles = new List<DrawingOption>();
                var textStyles = (TextStyleTable)transaction.GetObject(database.TextStyleTableId, OpenMode.ForRead);
                foreach (ObjectId id in textStyles)
                {
                    var style = (TextStyleTableRecord)transaction.GetObject(id, OpenMode.ForRead);
                    if (!style.IsDependent && !style.IsShapeFile)
                        styles.Add(new DrawingOption(id, style.Name));
                }

                var layers = new List<DrawingOption>();
                var layerTable = (LayerTable)transaction.GetObject(database.LayerTableId, OpenMode.ForRead);
                foreach (ObjectId id in layerTable)
                {
                    var layer = (LayerTableRecord)transaction.GetObject(id, OpenMode.ForRead);
                    if (!layer.IsDependent)
                        layers.Add(new DrawingOption(id, layer.Name));
                }

                return (styles.OrderBy(style => style.Name).ToList(), database.Textstyle,
                    layers.OrderBy(layer => layer.Name).ToList(), database.Clayer);
            }
        }

        public void Insert(Database database, TexFormula formula, double height, ObjectId styleId,
            ObjectId layerId, Point3d insertionPoint, Matrix3d ucs)
        {
            using (Transaction transaction = database.TransactionManager.StartTransaction())
            {
                var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
                var modelSpace = (BlockTableRecord)transaction.GetObject(blockTable[BlockTableRecord.ModelSpace],
                    OpenMode.ForWrite);
                blockTable.UpgradeOpen();

                using (var definition = new BlockTableRecord
                {
                    Name = "Formula_" + Guid.NewGuid().ToString("N"),
                    Origin = Point3d.Origin,
                    Units = database.Insunits
                })
                {
                    blockTable.Add(definition);
                    transaction.AddNewlyCreatedDBObject(definition, true);

                    var renderer = new AcadElementRenderer(database, transaction, definition, styleId, height);
                    formula.RenderTo(renderer, WpfTeXEnvironment.Create(), 0, 0);
                    if (renderer.EntityCount == 0)
                        throw new InvalidOperationException("В формуле нет видимых символов или линий.");

                    using (var reference = new BlockReference(insertionPoint, definition.ObjectId))
                    {
                        reference.SetDatabaseDefaults(database);
                        reference.LayerId = layerId;
                        reference.TransformBy(ucs);
                        modelSpace.AppendEntity(reference);
                        transaction.AddNewlyCreatedDBObject(reference, true);
                    }

                    transaction.Commit();
                }
            }
        }
    }
}
