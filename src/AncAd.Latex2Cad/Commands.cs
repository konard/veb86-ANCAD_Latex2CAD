using System;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using AcadApplication = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: CommandClass(typeof(AncAd.Latex2Cad.Commands))]

namespace AncAd.Latex2Cad
{
    public sealed class Commands
    {
        [CommandMethod("LATEX2CAD")]
        public void InsertLatex()
        {
            var document = AcadApplication.DocumentManager.MdiActiveDocument;
            if (document == null)
                return;

            var editor = document.Editor;
            if (Convert.ToInt32(AcadApplication.GetSystemVariable("CVPORT")) == 1)
            {
                editor.WriteMessage("\nПерейдите в пространство модели и повторите команду LATEX2CAD.");
                return;
            }

            try
            {
                var builder = new FormulaBuilderService();
                var options = builder.ReadOptions(document.Database);
                var window = new FormulaWindow(options.Styles, options.CurrentStyle, options.Layers, options.CurrentLayer);
                if (AcadApplication.ShowModalWindow(window) != true)
                    return;

                var result = editor.GetPoint("\nУкажите точку вставки формулы: ");
                if (result.Status != PromptStatus.OK)
                    return;

                builder.Insert(document.Database, window.Formula, window.BaseHeight, window.StyleId,
                    window.LayerId, result.Value, editor.CurrentUserCoordinateSystem);
            }
            catch (System.Exception exception)
            {
                editor.WriteMessage("\nLATEX2CAD: " + exception.Message);
            }
        }
    }
}
