using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using Servis.Business;
using Servis.Entities;

namespace Servis.UI
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("tr-TR");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            DevExpress.LookAndFeel.UserLookAndFeel.Default.SetSkinStyle("Office 2016 Colorful");
            if (args.Length == 2 && args[0] == "--self-test") return SmokeTest.Run(args[1]);

            try
            {
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OgrenciServis");
                Directory.CreateDirectory(path);
                if (args.Length == 1 && args[0] == "--demo")
                {
                    var demoFile = Path.Combine(path, "sanliurfa-63.sqlite");
                    var demoUser = DemoData.OpenDemo(demoFile);
                    Application.Run(new MainForm(new Operations(demoFile), demoUser, true));
                    return 0;
                }
                var operations = new Operations(Path.Combine(path, "servis.sqlite"));
                operations.Initialize();

                User user = null;
                bool setup = !operations.HasUser();
                using (var login = new EditorForm(setup ? "İlk yönetici hesabı" : "Harran Servis • Yönetici girişi", dialog =>
                {
                    string name = dialog.TextValue("name");
                    string password = Convert.ToString(dialog.Value("password")) ?? "";
                    if (setup)
                    {
                        if (password != Convert.ToString(dialog.Value("again")))
                            throw new System.ComponentModel.DataAnnotations.ValidationException("Parolalar eşleşmiyor.");
                        operations.CreateAdmin(name, password);
                        setup = false;
                    }
                    user = operations.SignIn(name, password);
                    if (user == null)
                        throw new System.ComponentModel.DataAnnotations.ValidationException("Kullanıcı adı veya parola hatalı.");
                }))
                {
                    login.Add("name", "Kullanıcı adı", new TextEdit());
                    login.Add("password", setup ? "Parola (en az 10 karakter)" : "Parola", PasswordInput());
                    if (setup) login.Add("again", "Parolayı doğrula", PasswordInput());
                    login.AddDemoButton();
                    if (login.ShowDialog() != DialogResult.OK) return 0;
                }
                Application.Run(new MainForm(operations, user));
                return 0;
            }
            catch (Exception error)
            {
                XtraMessageBox.Show("Uygulama başlatılamadı. " + error.GetBaseException().Message, "Başlatma hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static TextEdit PasswordInput() => new TextEdit { Properties = { UseSystemPasswordChar = true } };
    }
}
