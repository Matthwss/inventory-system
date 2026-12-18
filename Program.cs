using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Markup;

[assembly:AssemblyTitle("Almox")]
[assembly:AssemblyProduct("Almox · Controle de estoque")]
[assembly:AssemblyDescription("Controle de estoque local")]
[assembly:AssemblyVersion("2.2.0.0")]
namespace Almox
{
    internal static class Program
    {
        internal static Application App()
        {
            var culture=CultureInfo.GetCultureInfo("pt-BR");
            Thread.CurrentThread.CurrentCulture=culture;Thread.CurrentThread.CurrentUICulture=culture;
            var app=new Application();
            using(var stream=typeof(Program).Assembly.GetManifestResourceStream("Almox.Theme.xaml"))
                app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));
            return app;
        }
        [STAThread] private static void Main()
        {
            string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Almox");
            try
            {
                Directory.CreateDirectory(folder);
                FileStream exclusive;
                try{exclusive=new FileStream(Path.Combine(folder,"sessao.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
                catch(IOException ex){MessageBox.Show("Não foi possível iniciar a sessão. Verifique se o Almox já está aberto.\n\n"+ex.Message,"Almox");return;}
                using(exclusive){var app=App();app.Run(new MainWindow(folder));}
            }
            catch(Exception ex){MessageBox.Show("Não foi possível abrir o Almox.\n\n"+ex.GetBaseException().Message+"\n\nPasta dos dados: "+folder,"Almox",MessageBoxButton.OK,MessageBoxImage.Error);}
        }
    }
}
