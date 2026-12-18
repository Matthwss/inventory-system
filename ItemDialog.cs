using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Almox
{
    internal sealed class ItemDialog : Window
    {
        private readonly StockStore store;
        private readonly Item item;

        private TextBox name;
        private TextBox code;
        private TextBox category;
        private TextBox quantity;
        private TextBox minimum;
        private TextBlock error;

        internal string ResultId;
        internal string ResultMessage;

        private bool IsNewItem
        {
            get { return item == null; }
        }

        internal ItemDialog(StockStore store, Item item)
        {
            this.store = store;
            this.item = item;

            ConfigureWindow();
            Content = BuildForm();
            Loaded += delegate { name.Focus(); };
        }

        private void ConfigureWindow()
        {
            Title = IsNewItem ? "Novo item" : "Editar item";
            Width = Math.Min(460, SystemParameters.WorkArea.Width);
            MaxHeight = SystemParameters.WorkArea.Height;
            SizeToContent = SizeToContent.Height;

            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;

            Background = V.B(V.Page);
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 13;
        }

        private ScrollViewer BuildForm()
        {
            var form = V.Stack();
            form.Margin = new Thickness(24);
            form.Children.Add(V.T(Title, 24, V.Ink, true));
            V.Gap(form, 16);

            AddIdentificationFields(form);
            AddStockFields(form);

            error = V.T("", 12, "#A1463E");
            error.TextWrapping = TextWrapping.Wrap;
            error.Margin = new Thickness(0, 8, 0, 0);
            error.Visibility = Visibility.Collapsed;
            form.Children.Add(error);

            V.Gap(form, 20);
            form.Children.Add(BuildActionButtons());

            return new ScrollViewer
            {
                Content = form,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
        }

        private void AddIdentificationFields(StackPanel form)
        {
            name = AddField(form, "Nome do item", IsNewItem ? "" : item.Name, 80);

            var row = V.Cols("1*", "12", "1.3*");
            var codeColumn = V.Stack();
            var categoryColumn = V.Stack();
            V.Add(row, codeColumn, 0);
            V.Add(row, categoryColumn, 2);
            form.Children.Add(row);

            code = AddField(codeColumn, "Código (opcional)", IsNewItem ? "" : item.Code, 30);
            category = AddField(categoryColumn, "Categoria", IsNewItem ? "" : item.Category, 45);

            if (IsNewItem)
            {
                var hint = V.T("Um código será gerado se o campo ficar vazio.", 11, V.Muted);
                form.Children.Add(hint);
                V.Gap(form, 10);
            }
        }

        private void AddStockFields(StackPanel form)
        {
            var row = V.Cols("*", "12", "*");
            var quantityColumn = V.Stack();
            var minimumColumn = V.Stack();
            V.Add(row, quantityColumn, 0);
            V.Add(row, minimumColumn, 2);
            form.Children.Add(row);

            string quantityLabel = IsNewItem ? "Quantidade inicial" : "Saldo atual";
            string quantityValue = IsNewItem ? "0" : item.Quantity.ToString();
            string minimumValue = IsNewItem ? "5" : item.Minimum.ToString();

            quantity = AddField(quantityColumn, quantityLabel, quantityValue, 10);
            quantity.IsReadOnly = !IsNewItem;
            minimum = AddField(minimumColumn, "Estoque mínimo", minimumValue, 10);

            var hint = V.T(
                "O alerta de estoque baixo aparece quando o saldo chega ao mínimo definido.",
                11, V.Muted);
            hint.TextWrapping = TextWrapping.Wrap;
            form.Children.Add(hint);
        }

        private static TextBox AddField(StackPanel parent, string label, string value, int maxLength)
        {
            parent.Children.Add(V.T(label, 12, V.Muted, true));
            V.Gap(parent, 4);

            var input = V.Field(label, value);
            input.MaxLength = maxLength;
            parent.Children.Add(input);
            V.Gap(parent, 10);

            return input;
        }

        private Grid BuildActionButtons()
        {
            var actions = V.Cols("*", "Auto", "8", "Auto");

            if (!IsNewItem)
            {
                var archiveButton = V.Button("Arquivar", null, Archive);
                archiveButton.HorizontalAlignment = HorizontalAlignment.Left;
                archiveButton.ToolTip = "Arquivar item com saldo zero";
                V.Add(actions, archiveButton, 0);
            }

            var cancelButton = V.Button("Cancelar", null, () => DialogResult = false);
            cancelButton.IsCancel = true;
            V.Add(actions, cancelButton, 1);

            string saveLabel = IsNewItem ? "Cadastrar item" : "Salvar";
            var saveButton = V.Button(saveLabel, null, Save, true);
            saveButton.IsDefault = true;
            V.Add(actions, saveButton, 3);

            return actions;
        }

        private void Save()
        {
            try
            {
                string itemId = IsNewItem ? null : item.Id;
                int minimumStock = V.Number(minimum, "Estoque mínimo");
                int units = V.Number(quantity, "Quantidade");

                ResultId = store.Put(itemId, name.Text, code.Text, category.Text, minimumStock, units);

                string message = IsNewItem ? "Item cadastrado: " : "Item atualizado: ";
                ResultMessage = message + name.Text.Trim();
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void Archive()
        {
            if (item.Quantity != 0)
            {
                ShowError("Registre a saída do saldo antes de arquivar o item.");
                return;
            }

            string question = "Arquivar “" + item.Name + "”? O histórico de movimentações será preservado.";
            var answer = MessageBox.Show(
                this, question, "Arquivar item",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                store.Archive(item.Id);
                ResultMessage = "Item arquivado: " + item.Name;
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void ShowError(string message)
        {
            error.Text = message;
            error.Visibility = Visibility.Visible;
        }
    }
}
