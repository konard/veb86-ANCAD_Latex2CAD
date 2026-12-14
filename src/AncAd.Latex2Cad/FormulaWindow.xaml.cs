using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using Autodesk.AutoCAD.DatabaseServices;
using WpfMath.Parsers;
using XamlMath;
using XamlMath.Exceptions;

namespace AncAd.Latex2Cad
{
    public partial class FormulaWindow : Window
    {
        private const string Example = @"\sigma = \frac{M_x}{W_x} + \sqrt{\alpha^2 + \beta^2}";
        private bool formulaIsValid;

        internal FormulaWindow(IReadOnlyList<DrawingOption> styles, ObjectId styleId,
            IReadOnlyList<DrawingOption> layers, ObjectId layerId)
        {
            InitializeComponent();
            TextStyles.ItemsSource = styles;
            TextStyles.SelectedValue = styleId;
            Layers.ItemsSource = layers;
            Layers.SelectedValue = layerId;
            HeightText.Text = 3.5.ToString(CultureInfo.CurrentCulture);
            LatexText.Text = Example;

            LatexText.TextChanged += (sender, args) => UpdatePreview();
            HeightText.TextChanged += (sender, args) => UpdateInsertButton();
            TextStyles.SelectionChanged += (sender, args) => UpdateInsertButton();
            Layers.SelectionChanged += (sender, args) => UpdateInsertButton();
            UpdatePreview();
        }

        internal TexFormula Formula { get; private set; }
        internal double BaseHeight { get; private set; }
        internal ObjectId StyleId => (ObjectId)TextStyles.SelectedValue;
        internal ObjectId LayerId => (ObjectId)Layers.SelectedValue;

        private void UpdatePreview()
        {
            var source = LatexText.Text;
            var message = string.Empty;
            try
            {
                FormulaInput.CheckSize(source);
                Preview.Formula = source;
                if (Preview.HasError)
                    message = "Ошибка LaTeX: " + Preview.Errors[0].Message;
            }
            catch (FormatException exception)
            {
                message = exception.Message;
            }
            catch (Exception exception)
            {
                // The preview also performs layout, which can fail after a successful parse.
                message = "Ошибка предпросмотра: " + exception.Message;
            }

            SetFormulaError(message);
            formulaIsValid = message.Length == 0 && !string.IsNullOrWhiteSpace(source);
            Preview.Visibility = formulaIsValid ? System.Windows.Visibility.Visible : System.Windows.Visibility.Hidden;
            UpdateInsertButton();
        }

        private void SetFormulaError(string message)
        {
            FormulaError.Text = message;
            FormulaError.Visibility = message.Length > 0 ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        }

        private void UpdateInsertButton()
        {
            var heightIsValid = FormulaInput.TryParseHeight(HeightText.Text, out _);
            HeightError.Text = heightIsValid ? string.Empty : "Введите положительную высоту текста.";
            InsertButton.IsEnabled = formulaIsValid && heightIsValid &&
                TextStyles.SelectedItem != null && Layers.SelectedItem != null;
        }

        private void Insert(object sender, RoutedEventArgs args)
        {
            if (!InsertButton.IsEnabled || !FormulaInput.TryParseHeight(HeightText.Text, out var height))
                return;

            try
            {
                Formula = WpfTeXFormulaParser.Instance.Parse(LatexText.Text);
                BaseHeight = height;
                DialogResult = true;
            }
            catch (TexException exception)
            {
                SetFormulaError("Ошибка LaTeX: " + exception.Message);
                formulaIsValid = false;
                UpdateInsertButton();
            }
        }
    }
}
